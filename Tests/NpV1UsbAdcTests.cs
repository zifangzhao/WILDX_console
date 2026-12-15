// Compile standalone with csc. Arguments: WILDX_console.exe [r20-wire.bin].
// Exercise the production tagged parser and ADC consumer; no device or output files.
using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;

static class NpV1UsbAdcTests
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    const int First=112*512;
    static Type tagged,adc;
    static void Check(bool pass,string what){if(!pass)throw new Exception(what);}
    static void Reject(Action test,string what){
        try{test();}catch(IOException){return;}
        throw new Exception("Accepted invalid fixture: "+what);
    }
    static object New(Type t,params object[] args){return Activator.CreateInstance(t,Flags,null,args,null);}
    static T Bind<T>(object item,string name) where T:class {
        return (T)(object)Delegate.CreateDelegate(typeof(T),item,item.GetType().GetMethod(name,Flags));
    }
    sealed class Reader
    {
        readonly Action<byte[],int,Action<int,byte[],int,int>> feed;
        readonly Action<int,byte[],int,int> receive;
        readonly Action finish;
        readonly Action<long> finishAdc;
        readonly object sink;
        internal long NeuralBytes,Misc;
        internal long Samples {get{return (long)adc.GetProperty("Samples",Flags).GetValue(sink,null);}}
        internal Reader(Stream dest)
        {
            var parser=New(tagged,1,112,false,false);
            feed=Bind<Action<byte[],int,Action<int,byte[],int,int>>>(parser,"Feed");
            finish=Bind<Action>(parser,"Complete");
            receive=(p,b,o,n)=>{Check(p==1 && n==2024,"P1 payload changed");NeuralBytes+=n;};
            tagged.GetField("OnMisc",Flags).SetValue(parser,(Action<byte[],int,int>)((b,o,n)=>{
                Check(o==6 && n==506,"Misc payload changed");Misc++;
            }));
            if(dest==null)return;
            sink=New(adc,dest);
            Bind<Action<uint>>(sink,"Bind")(1);
            tagged.GetField("OnExtIoPacket",Flags).SetValue(parser,Bind<Action<byte[],long>>(sink,"Observe"));
            finishAdc=Bind<Action<long>>(sink,"Complete");
        }
        internal void Feed(byte[] b,int n){feed(b,n,receive);}
        internal void Complete(long rows){finish();if(finishAdc!=null)finishAdc(rows);}
    }
    static void U(byte[] b,int at,int n){Buffer.BlockCopy(BitConverter.GetBytes(n),0,b,at,4);}
    static byte[] Fixture()
    {
        var b=new byte[First+2048+512];
        for(int i=0;i<112;i++){
            int p=i*512;b[p]=0x12;b[p+1]=0xA5;b[p+2]=0x76;b[p+3]=(byte)(0x61|((i&3)<<2));b[p+4]=(byte)i;
        }
        for(int j=0;j<4;j++){
            int p=First+512*j;
            U(b,p,0x017AA512);U(b,p+4,1);U(b,p+8,200000);U(b,p+12,j*240);
            U(b,p+16,112);U(b,p+24,187200000);U(b,p+28,1000);
            for(int i=0;i<240;i++){int v=(i+j*240)<<2;b[p+32+i*2]=(byte)(v&255);b[p+33+i*2]=(byte)(v>>8);}
        }
        U(b,First+2048,0x0805A512);return b;
    }
    static void Run(byte[] b,int n,Stream dest)
    {
        var r=new Reader(dest);
        var fragment=new byte[503];
        for(int pos=0;pos<n;pos+=fragment.Length){
            int take=Math.Min(n-pos,fragment.Length);Buffer.BlockCopy(b,pos,fragment,0,take);r.Feed(fragment,take);
        }
        r.Complete(72);
        Check(r.NeuralBytes==112*506 && r.Misc==(n==b.Length?1:0),"Lost neural or misc data");
    }
    static void Fixtures()
    {
        var b=Fixture();
        using(var f=new MemoryStream()){
            Run(b,b.Length,f);
            Check(f.Length==1920,"ADC byte count");
            var saved=f.ToArray();
            for(int i=0;i<960;i++)Check(BitConverter.ToUInt16(saved,i*2)==i*4,"ADC word/order");
        }
        Run(b,First,null); // Ordinary NP is independent of the opt-in.
        Reject(()=>Run(b,b.Length,null),"unrequested ADC");
        Reject(()=>Run(b,First,Stream.Null),"missing ADC");
        Reject(()=>Run(b,b.Length-1,Stream.Null),"truncated packet");
        Reject(()=>Run(b,First+1024,Stream.Null),"no complete quartet");
        foreach(int offset in new[]{0,2,3,4,8,12,16,20,24,28,32}){
            var bad=(byte[])b.Clone();bad[First+512+offset]^=1;
            Reject(()=>Run(bad,bad.Length,Stream.Null),"header or word byte "+offset);
        }
        var interrupted=(byte[])b.Clone();
        Buffer.BlockCopy(b,First+2048,interrupted,First+512,512);
        Reject(()=>Run(interrupted,interrupted.Length,Stream.Null),"interrupted quartet");
        var late=new Reader(Stream.Null);
        late.Feed(b,b.Length);
        Reject(()=>late.Complete(1800),"late missing ADC");
        Console.WriteLine("PASS V1 ADC demux, fragmentation, continuity, flags, alignment, missing-data and ordinary-NP gates");
    }
    static void Replay(string path)
    {
        using(var f=File.OpenRead(path))
        using(var sha=SHA256.Create())
        using(var hash=new CryptoStream(Stream.Null,sha,CryptoStreamMode.Write)){
            Check(f.Length==7285112832L,"Unexpected r20 wire length");
            var r=new Reader(hash);
            byte[] block=new byte[131071];
            int n;while((n=f.Read(block,0,block.Length))!=0)r.Feed(block,n);
            r.Complete(9000437L);hash.FlushFinalBlock();
            string digest=BitConverter.ToString(sha.Hash).Replace("-","");
            Check(r.NeuralBytes==13874192L*506 && r.Misc==104524 && r.Samples==60004800,"r20 stream counts");
            Check(digest=="732A78D5BB70BE21DC4A65B617EE0E62622143EF5D1177C13B6CC095B6A6EA63","r20 ADC content");
            Console.WriteLine("PASS r20 NP bytes={0} misc={1} adc_samples={2} adc_sha256={3}",r.NeuralBytes,r.Misc,r.Samples,digest);
        }
    }
    static void Main(string[] args)
    {
        Check(args.Length==1 || args.Length==2,"Expected WILDX_console.exe [r20-wire.bin]");
        var app=Assembly.LoadFrom(args[0]);
        tagged=app.GetType("USB512_interface.NpTaggedPacketParser",true);
        adc=app.GetType("USB512_interface.NpV1UsbAdc",true);
        Fixtures();
        if(args.Length==2)Replay(args[1]);
    }
}
