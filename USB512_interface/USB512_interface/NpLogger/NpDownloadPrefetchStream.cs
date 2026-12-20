using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.ExceptionServices;
using System.Threading.Tasks;

namespace CE32_console
{
    // Prefer the existing transport's own read-ahead for closed V1 USB.
    // The original two-buffer worker remains the fallback for other exports.
    internal sealed class NpDownloadPrefetchStream : Stream
    {
        readonly Stream source;
        readonly NpDownloadStream download;
        readonly Func<bool> cancelled;
        readonly long first,last,length;
        readonly byte[] metadataPrefix,finalWindow;
        byte[] current,next;
        long position,currentStart,nextStart;
        int currentCount;
        Task<int> pending;
        bool disposed;
        ExceptionDispatchInfo failure;
        internal long SourceBytes,SourceReadTicks,ConsumerWaitTicks;

        internal NpDownloadPrefetchStream(Stream source,long first,long last,Func<bool> cancelled,int bufferBytes=1024*1024,bool cacheClosedV1Prefix=false)
        {
            if(source==null||!source.CanRead||!source.CanSeek)throw new ArgumentException("A readable seekable download is required.");
            if(first<0||last<first||last>source.Length)throw new ArgumentOutOfRangeException("last");
            if(bufferBytes<512||bufferBytes>4*1024*1024)throw new ArgumentOutOfRangeException("bufferBytes");
            this.source=source;this.first=first;this.last=last;this.cancelled=cancelled;length=source.Length;position=first;
            download=source as NpDownloadStream;
            // A finalized V1 recording's parameters, headers and timing
            // sectors are immutable. Read them before arming payload burst.
            if(cacheClosedV1Prefix&&first%512==0&&last-first>=8*512){
                Check();
                if(download!=null)finalWindow=download.TryPinClosedV1Tail(first,last);
                metadataPrefix=new byte[8*512];
                // After the verified tail retires, use the established small
                // V1 read for metadata before arming the body burst.
                if(finalWindow!=null)NpDownloadStream.WithCatalogReads(download,()=>ReadAt(first,metadataPrefix,metadataPrefix.Length));
                else ReadAt(first,metadataPrefix,metadataPrefix.Length);
            }
            if(finalWindow==null){current=new byte[bufferBytes];next=new byte[bufferBytes];}
            // The last two replies are in memory. Even a legacy single READ
            // and its one speculative reply must stay inside this extent.
            if(download!=null&&!download.BeginSequentialRange(first,last-(finalWindow==null?0:finalWindow.Length))&&finalWindow!=null)
                throw new IOException("SD burst support changed after the bounded V1 final read.");
        }
        void Check()
        {
            if(disposed)throw new ObjectDisposedException(GetType().Name);
            if(failure!=null)failure.Throw();
            if(cancelled!=null&&cancelled())throw new OperationCanceledException();
        }
        int ReadAt(long at,byte[] buffer,int count,int offset=0)
        {
            long started=Stopwatch.GetTimestamp();
            try{
                Check();source.Position=at;int done=0;
                while(done<count){Check();int n=source.Read(buffer,offset+done,count-done);if(n==0)throw new EndOfStreamException("Truncated SD download.");done+=n;SourceBytes+=n;}
                return done;
            }finally{SourceReadTicks+=Stopwatch.GetTimestamp()-started;}
        }
        void Start(long at)
        {
            nextStart=at;int count=(int)Math.Min(next.Length,last-at);byte[] buffer=next;
            pending=Task.Run(()=>ReadAt(at,buffer,count));
        }
        int Finish()
        {
            long started=Stopwatch.GetTimestamp();
            try{return pending.GetAwaiter().GetResult();}
            catch(Exception ex){failure=ExceptionDispatchInfo.Capture(ex);throw;}
            finally{pending=null;ConsumerWaitTicks+=Stopwatch.GetTimestamp()-started;}
        }
        void Fill()
        {
            if(pending!=null&&(position<nextStart||position>=nextStart+next.Length)){Finish();}
            if(pending==null)Start(position);
            long at=nextStart;int count=Finish();
            byte[] spare=current;current=next;next=spare;currentStart=at;currentCount=count;
            if(currentStart+currentCount<last)Start(currentStart+currentCount);
        }
        public override int Read(byte[] buffer,int offset,int count)
        {
            Check();if(buffer==null)throw new ArgumentNullException("buffer");
            if(offset<0||count<0||offset>buffer.Length-count)throw new ArgumentOutOfRangeException();
            int copied=0;
            while(count>0&&position<last){
                Check();
                int take;
                if(metadataPrefix!=null&&position-first<metadataPrefix.Length){
                    int at=(int)(position-first);take=Math.Min(count,metadataPrefix.Length-at);
                    Buffer.BlockCopy(metadataPrefix,at,buffer,offset,take);
                }else if(finalWindow!=null){
                    long bodyEnd=last-finalWindow.Length;
                    if(position>=bodyEnd){
                        take=(int)Math.Min(count,last-position);
                        Buffer.BlockCopy(finalWindow,(int)(position-bodyEnd),buffer,offset,take);
                    }else{
                        take=(int)Math.Min(count,bodyEnd-position);
                        try{ReadAt(position,buffer,take,offset);}
                        catch(Exception ex){failure=ExceptionDispatchInfo.Capture(ex);throw;}
                    }
                }else{
                    if(currentCount==0||position<currentStart||position>=currentStart+currentCount)Fill();
                    int at=(int)(position-currentStart);take=Math.Min(count,currentCount-at);
                    Buffer.BlockCopy(current,at,buffer,offset,take);
                }
                position+=take;offset+=take;count-=take;copied+=take;
            }
            return copied;
        }
        public override long Position{get{Check();return position;}set{Check();if(value<first||value>last)throw new ArgumentOutOfRangeException("value");position=value;}}
        public override long Length{get{Check();return length;}}
        public override long Seek(long offset,SeekOrigin origin)
        {
            if(origin!=SeekOrigin.Begin&&origin!=SeekOrigin.Current&&origin!=SeekOrigin.End)throw new ArgumentOutOfRangeException("origin");
            Position=checked(offset+(origin==SeekOrigin.Begin?0:origin==SeekOrigin.Current?position:length));return position;
        }
        public override bool CanRead{get{return !disposed;}}
        public override bool CanSeek{get{return !disposed;}}
        public override bool CanWrite{get{return false;}}
        public override void Flush(){}
        public override void Write(byte[] b,int o,int n){throw new NotSupportedException();}
        public override void SetLength(long value){throw new NotSupportedException();}
        protected override void Dispose(bool disposing)
        {
            if(disposed)return;
            try{if(pending!=null)Finish();}
            finally{try{if(download!=null)download.EndSequentialRange();}finally{disposed=true;current=next=null;base.Dispose(disposing);}}
            // The caller keeps ownership of source, and can safely inspect or
            // reuse its USB handle only after the worker has joined here.
        }
    }
}
