using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace CE32_console {
    // Read-only browsing only. Neither a recovered record nor the stopping
    // boundary is an allocation cursor or permission to reclaim a reservation.
    internal static class NpCatalogRecovery {
        const int MaxRecords=1024*63;
        const string Notice="Read-only reconstructed catalog candidate; current catalog membership unproven; card unchanged; allocation unproven. Payload has not been validated.";

        internal static List<NpDownloadRecord> Read(Stream card,Func<bool> cancelled=null,Action<int> progress=null,bool forceHeaders=false) {
            // MetadataSource hides the underlying WinUSB stream, so select
            // the read size before wrapping it. Export never enters this scope.
            return NpDownloadStream.WithCatalogReads(card,()=>ReadCore(card,cancelled,progress,forceHeaders));
        }
        // Ordinary catalog APIs and maintenance operations stay metadata-only.
        // Only Data Download estimates the readable extent of an interrupted V1.
        internal static List<NpDownloadRecord> ReadForDownload(Stream card,Func<bool> cancelled,Action<int> progress,bool forceHeaders){
            return NpDownloadStream.WithCatalogReads(card,()=>{
                var records=ReadCore(card,cancelled,progress,forceHeaders);
                foreach(var r in records){
                    if(!r.PowerInterruptedRecovery || r.FormatVersion!=6 || r.CommittedEnd<=r.Start)continue;
                    Cancel(cancelled);
                    try{
                        var h=NpDownloadCatalog.Sector(card,r.Start+3);Header(h,"NPSDLOG1");
                        if(U(h,508)!=r.HeaderCrc)throw new InvalidDataException("Recording changed while listing.");
                        long bound=CheckOpening(card,r,h);
                        uint n=checked((uint)((bound-r.CommittedEnd)/128));
                        if(n==0 || !Witness(card,h,r.CommittedEnd,0,cancelled)){
                            r.ValidationError="No matching first neural chunk; no recoverable prefix detected.";
                            continue;
                        }
                        // Every successful probe identifies this exact sequence, LBA, session,
                        // epoch/index and (when present) opening tag. A hole can overestimate
                        // this hint, never authorize a splice: export rechecks every chunk.
                        uint first=1,last=n;
                        while(first<last){
                            uint mid=first+(last-first)/2;
                            if(Witness(card,h,r.CommittedEnd,mid,cancelled))first=mid+1;
                            else last=mid;
                        }
                        r.PrefixChunks=first;
                    }catch(Exception e) when(e is IOException || e is InvalidDataException || e is OverflowException){
                        r.ValidationError="Interrupted V1 session "+r.Session+": "+e.Message;
                    }
                }
                return records;
            });
        }
        static uint U(byte[] b,int o){return NpDownloadStream.U(b,o);}
        static bool Witness(Stream card,byte[] h,long data,uint sequence,Func<bool> cancelled){
            Cancel(cancelled);
            long lba=data+128L*sequence;
            byte[] a=NpDownloadCatalog.Sector(card,lba+120),b=NpDownloadCatalog.Sector(card,lba+121);
            var d=new byte[512];Buffer.BlockCopy(a,192,d,0,320);Buffer.BlockCopy(b,0,d,320,192);
            try{Header(d,"NPSDBLK1");NpSdGeometry.Descriptor(h,d,sequence,lba);return true;}
            catch(InvalidDataException){return false;}
        }
        static long CheckOpening(Stream card,NpDownloadRecord r,byte[] h){
            long end=r.End;
            uint tag=U(h,316);
            if(end>card.Length/512 || end>U(h,44) || end<r.CommittedEnd || U(h,12)==0)
                throw new InvalidDataException("Invalid V1 recovery bounds.");
            if(tag==0)return end; // Legacy geometry, sequence and framing checks still apply.
            byte[] opening=NpDownloadCatalog.Sector(card,r.Start+8);Header(opening,"N1ROPN01");
            bool fs2=Encoding.ASCII.GetString(h,464,8)=="NPS2BND1";
            ulong epoch=fs2?BitConverter.ToUInt64(h,472):0;
            uint index=U(opening,44);
            if(U(opening,24)!=card.Length/512 || U(opening,28)!=r.Session || U(opening,32)!=r.Start ||
               U(opening,36)!=U(h,44) || U(opening,52)!=tag || U(opening,84)!=r.HeaderCrc ||
               (r.State==1 && (r.Fault!=0 || U(opening,88)!=r.FooterCrc)) ||
               BitConverter.ToUInt64(opening,56)!=epoch || (fs2 && U(h,480)!=index) ||
               U(opening,40)!=(fs2?Math.Min(r.CommittedEnd+131072,U(h,44)):U(h,44)))
                throw new InvalidDataException("V1 opening does not match the recording.");
            Array.Clear(opening,52,4);
            if(NpDownloadStream.Crc(opening,0,84)!=tag)throw new InvalidDataException("Invalid V1 opening tag.");
            byte[] bound=NpDownloadCatalog.Sector(card,r.Start+9);
            if(bound.All(b=>b==0))return end; // Before the first stopped remount.
            Header(bound,"N1RBND01");
            uint before=U(bound,16),after=U(bound,20);
            if(U(bound,8)!=U(opening,508) || U(bound,12)!=r.FooterCrc || U(bound,24)!=tag ||
               U(bound,28)!=r.Start || U(bound,32)!=index || BitConverter.ToUInt64(bound,36)!=epoch ||
               before>U(h,44) || before<U(opening,40) || after>before || after<r.CommittedEnd ||
               (end!=before && end!=after))
                throw new InvalidDataException("Contradictory V1 recovery boundary.");
            return after; // Never extend the catalog, even during publication.
        }
        private static List<NpDownloadRecord> ReadCore(Stream card,Func<bool> cancelled,Action<int> progress,bool forceHeaders) {
            if(card==null)throw new ArgumentNullException("card");
            Cancel(cancelled);
            if(!card.CanRead || !card.CanSeek)throw new IOException("Catalog recovery requires a readable, seekable source.");
            long length=card.Length,capacity=length/512;
            if(length%512!=0 || capacity<8197 || capacity>uint.MaxValue)throw new IOException("Invalid SD source capacity for V1 catalog recovery.");
            var source=new MetadataSource(card,length,cancelled);
            List<NpDownloadRecord> records;
            try {
                records=NpDownloadCatalog.ReadAvailable(source);
                Cancel(cancelled);
                if(!forceHeaders && records.All(r=>r.Downloadable))return records;
            }catch(Exception ex) when(ex is IOException || ex is InvalidDataException || ex is OverflowException) {
                records=new List<NpDownloadRecord>{Unavailable(0,"Catalog metadata unavailable: "+ex.Message)};
            }
            // An FS2 entry failure must not be bypassed by re-adopting a stale
            // legacy-shaped header at the same LBA/session after a new epoch.
            if(IsStoreV2Source(source,(uint)capacity)) {
                records.Add(Unavailable(0,"Filesystem2 header-only fallback is disabled; only current epoch/index-bound catalog entries are retained. Card unchanged; no allocation inferred."));
                Cancel(cancelled);if(progress!=null)progress(100);return records;
            }
            if(progress!=null)progress(0);
            long start=8192;
            for(int count=0;count<MaxRecords;count++) {
                Cancel(cancelled);
                NpDownloadRecord found;
                try {
                    if(start<8192 || (start&8191)!=0 || start>capacity-5)throw new InvalidDataException("Next recording metadata is outside the source capacity.");
                    byte[] h=NpDownloadCatalog.Sector(source,start+3);
                    Header(h,"NPSDLOG1");
                    uint version=NpDownloadStream.U(h,8);bool media=NpMediaExport.IsTyped(h);
                    if((version!=6 && !media) || NpDownloadStream.U(h,12)==0)throw new InvalidDataException("Recovery accepts only V1 format6/v7/v8 with a nonzero session.");
                    long reserved=NpDownloadStream.U(h,44),hs=NpDownloadStream.U(h,48);
                    if(reserved>capacity || reserved<=start || hs>reserved-start || start+hs>=reserved)throw new InvalidDataException("Recording reservation exceeds the source or cannot contain payload.");
                    byte[] f=NpDownloadCatalog.Sector(source,start+4);Header(f,"NPSDEND1");
                    if(media)NpMediaExport.ValidateCommitted(h,f,start,reserved);
                    else NpSdGeometry.Validate(h,f,start,reserved);
                    uint state=NpDownloadStream.U(f,60),fault=NpDownloadStream.U(f,64),chunks=NpDownloadStream.U(f,68);
                    if(state>4)throw new InvalidDataException("Unknown V1 footer state.");
                    long committed=checked(start+hs+(long)chunks*128);
                    bool complete=state==3 && fault==0 && chunks!=0;
                    long end=complete?committed:reserved;
                    if(media) {
                        if(complete)NpMediaExport.Validate(h,f,start,end);
                        else NpMediaExport.ValidateCommitted(h,f,start,end);
                    }else NpSdGeometry.Validate(h,f,start,end);
                    found=new NpDownloadRecord{Start=start,End=end,CatalogEnd=reserved,CommittedEnd=committed,
                        HeaderCrc=U(h,508),FooterCrc=U(f,508),ExtIoAdc=NpV1SdAdc.Label(h,f),
                        Session=NpDownloadStream.U(h,12),FormatVersion=version,ProbeMask=NpDownloadStream.U(h,16),
                        CameraHz=NpDownloadStream.U(h,112),MicrophoneHz=NpDownloadStream.U(h,116),
                        LaneBytes=NpDownloadStream.U(h,32),ApHz=NpDownloadStream.U(h,24),LfpHz=NpDownloadStream.U(h,28),
                        Chunks=chunks,State=state,Fault=fault,RecoveryNotice=Notice};
                }catch(Exception ex) when(ex is IOException || ex is InvalidDataException || ex is OverflowException) {
                    records.Add(Unavailable(start,"Metadata walk stopped: "+ex.Message+" No later space was inferred free."));
                    break;
                }
                Cancel(cancelled);
                var existing=records.Where(r=>r.Downloadable && r.Start==start).ToArray();
                if(existing.Any(r=>!Same(r,found))) {
                    records.Add(Unavailable(start,"Header/footer reconstruction conflicts with a readable catalog record. The original record and later readable entries were retained; the walk stopped."));
                    break;
                }
                if(existing.Length==0) {
                    records.RemoveAll(r=>!r.Downloadable && r.Start==start);
                    records.Add(found);
                }
                if(progress!=null)progress((int)Math.Min(99,start*100/capacity));
                if(!found.Complete) {
                    records.Add(Unavailable(0,"Interrupted reservation preserved through LBA "+found.End+"; metadata walk stopped without reclaiming or scanning its tail."));
                    break;
                }
                start=checked((found.End+8191)/8192*8192);
                if(count==MaxRecords-1)records.Add(Unavailable(start,"Metadata walk reached the 64512-record bound; later entries were not scanned."));
            }
            Cancel(cancelled);
            records.Sort((a,b)=>a.Start!=b.Start?a.Start.CompareTo(b.Start):b.Downloadable.CompareTo(a.Downloadable));
            if(progress!=null)progress(100);
            return records;
        }
        static void Cancel(Func<bool> cancelled){if(cancelled!=null && cancelled())throw new OperationCanceledException();}
        static bool IsStoreV2Source(Stream source,uint capacity) {
            if(capacity<=8192)return false;
            Func<byte[],bool> recognized=bytes=>bytes!=null && bytes.Length==512 &&
                Encoding.ASCII.GetString(bytes,0,16)=="NP_FILESYSTEM_V2" && Encoding.ASCII.GetString(bytes,32,9)=="NP_CE64_2";
            byte[] primary=null;try{primary=NpDownloadCatalog.Sector(source,16);}catch(IOException){}
            if(NpDownloadCatalog.IsCatalogIdentity(primary))return false;
            // Torn FS2 authority is not permission to adopt an old payload as
            // a legacy catalog. Recognition is deliberately not mount validity.
            if(recognized(primary))return true;
            try{return recognized(NpDownloadCatalog.Sector(source,24));}catch(IOException){return false;}
        }
        static void Header(byte[] bytes,string magic){if(Encoding.ASCII.GetString(bytes,0,8)!=magic || NpDownloadStream.U(bytes,508)!=NpDownloadStream.Crc(bytes,0,508))throw new InvalidDataException("Unknown/torn V1 recording header or footer.");}
        static NpDownloadRecord Unavailable(long start,string error){return new NpDownloadRecord{Start=start,ValidationError=error,RecoveryNotice=Notice};}
        static bool Same(NpDownloadRecord a,NpDownloadRecord b){return a.Start==b.Start && (a.End==b.End || b.Complete && a.End>=b.End && a.End<=b.CatalogEnd) && a.Session==b.Session && a.FormatVersion==b.FormatVersion && a.ProbeMask==b.ProbeMask && a.LaneBytes==b.LaneBytes && a.ApHz==b.ApHz && a.LfpHz==b.LfpHz && a.CameraHz==b.CameraHz && a.MicrophoneHz==b.MicrophoneHz && a.Chunks==b.Chunks && a.State==b.State && a.Fault==b.Fault;}

        // Both existing catalog inspection and the bounded header walk read
        // sectors through this cache: no payload reads or retry of failed I/O.
        sealed class MetadataSource:Stream {
            readonly Stream card;readonly long length;readonly Func<bool> cancelled;
            readonly Dictionary<long,byte[]> sectors=new Dictionary<long,byte[]>();
            readonly Dictionary<long,IOException> failures=new Dictionary<long,IOException>();
            long position;
            internal MetadataSource(Stream card,long length,Func<bool> cancelled){this.card=card;this.length=length;this.cancelled=cancelled;}
            public override int Read(byte[] bytes,int offset,int count) {
                Cancel(cancelled);
                if(bytes==null || offset<0 || count<0 || offset>bytes.Length-count)throw new ArgumentException("Invalid metadata read buffer.");
                if(position<0 || position>length)throw new IOException("Metadata seek outside the source.");
                int total=(int)Math.Min(count,length-position),copied=0;
                while(copied<total) {
                    Cancel(cancelled);long lba=position/512;byte[] sector;IOException failure;
                    if(failures.TryGetValue(lba,out failure))throw failure;
                    if(!sectors.TryGetValue(lba,out sector)) {
                        sector=new byte[512];card.Position=checked(lba*512);int read=0;
                        try {
                            while(read<512){Cancel(cancelled);int n=card.Read(sector,read,512-read);if(n<=0)throw new EndOfStreamException("Short metadata sector at LBA "+lba);read+=n;}
                        }catch(IOException ex){failures.Add(lba,ex);throw;}
                        sectors.Add(lba,sector);
                    }
                    int ncopy=Math.Min(total-copied,512-(int)(position%512));
                    Buffer.BlockCopy(sector,(int)(position%512),bytes,offset+copied,ncopy);position+=ncopy;copied+=ncopy;
                }
                return copied;
            }
            public override bool CanRead{get{return true;}}public override bool CanSeek{get{return true;}}public override bool CanWrite{get{return false;}}
            public override long Length{get{return length;}}public override long Position{get{return position;}set{if(value<0 || value>length)throw new IOException("Metadata seek outside the source.");position=value;}}
            public override long Seek(long offset,SeekOrigin origin){Position=checked((origin==SeekOrigin.Begin?0:origin==SeekOrigin.Current?position:length)+offset);return position;}
            public override void Flush(){}public override void SetLength(long value){throw new NotSupportedException("Read-only recovery.");}
            public override void Write(byte[] bytes,int offset,int count){throw new NotSupportedException("Read-only recovery.");}
        }
    }
}
