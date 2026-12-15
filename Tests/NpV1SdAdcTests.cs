// Standalone .NET Framework test. Args: WILDX_console.exe [sd-npadc-300s-r2/extent.bin].
// The optional replay hashes production Feed() output; it creates no recording files.
using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;

static class NpV1SdAdcTests {
    const BindingFlags All=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
    static Type adc;
    static Action<byte[],byte[],long,long> geometry;
    static Action<byte[],byte[],uint,long> descriptor;
    static Func<byte[],int,int,uint> crc;
    static uint U(byte[] b,int p){return BitConverter.ToUInt32(b,p);}
    static void Put(byte[] b,int p,uint n){BitConverter.GetBytes(n).CopyTo(b,p);}
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static void Reject(Action action){
        try{action();}catch(InvalidDataException){return;}
        throw new Exception("Invalid ADC data accepted");
    }
    static object Start(byte[] h,byte[] f,Stream output){
        geometry(h,f,U(h,40),U(h,44));
        return Activator.CreateInstance(adc,All,null,new object[]{h,f,output},null);
    }
    static Func<byte[],byte[],int> Feed(object writer){
        return (Func<byte[],byte[],int>)Delegate.CreateDelegate(typeof(Func<byte[],byte[],int>),writer,adc.GetMethod("Feed",All));
    }
    static bool Committed(object writer){return (bool)adc.GetProperty("Committed",All).GetValue(writer,null);}

    static void Cases(){
        var h=new byte[512];
        Put(h,8,6);Put(h,12,4);Put(h,16,1);Put(h,20,1);Put(h,24,30000);Put(h,28,2500);
        Put(h,32,15360);Put(h,36,128);Put(h,40,8192);Put(h,44,32768);Put(h,48,8192);Put(h,80,2);Put(h,96,61632);
        var legacy=(byte[])h.Clone();
        geometry(legacy,legacy,8192,32768);
        Put(h,484,0x3144414e);Put(h,488,200000);Put(h,504,0x40000000);
        var f=(byte[])h.Clone();
        Put(f,60,3);Put(f,68,8);Put(f,492,2);Put(f,504,0xc0000000);
        Reject(()=>geometry(legacy,f,8192,32768));
        var d=(byte[])h.Clone();Put(d,500,2);Put(d,504,0xc0000000);
        var raw=new byte[65024];raw[62144]=4;raw[62146]=8;
        var saved=new MemoryStream();var w=Start(h,f,saved);var write=Feed(w);
        Put(d,124,1);Reject(()=>write(d,raw));Put(d,124,0);
        Put(d,500,1441);Reject(()=>write(d,raw));Put(d,500,2);
        raw[62144]=5;Reject(()=>write(d,raw));raw[62144]=4;
        raw[65023]=1;Reject(()=>write(d,raw));raw[65023]=0;
        Put(d,504,0x80000000);Reject(()=>write(d,raw));Put(d,504,0xc0000000);
        Check(write(d,raw)==4&&BitConverter.ToUInt32(saved.ToArray(),0)==0x00080004&&Committed(w),"nominal data");
        Reject(()=>write(d,raw)); // duplicate ordinal
        Put(f,504,0xc0000010);Check(!Committed(w),"footer-only tail fault");Put(f,504,0xc0000000);
        Put(f,492,3);Check(!Committed(w),"staged count mismatch");Put(f,492,2);
        Put(d,492,2);Put(d,500,0);Array.Clear(raw,62144,4);
        Put(d,504,0x40000000);Reject(()=>write(d,raw)); // actual nominal use changed
        Put(d,504,0xc0000002);Check(write(d,raw)==0&&!Committed(w)&&saved.Length==4,"stopped ADC prefix");
        Put(d,504,0xc0000000);Reject(()=>write(d,raw));
        Console.WriteLine("PASS legacy, nominal, ordinal, padding, count, tail and sticky-fault checks");
    }

    static void Read(Stream input,byte[] bytes){
        for(int p=0;p<bytes.Length;){int n=input.Read(bytes,p,bytes.Length-p);if(n==0)throw new EndOfStreamException();p+=n;}
    }
    static void Replay(string path){
        using(var input=File.OpenRead(path))using(var sha=SHA256.Create())
        using(var sink=new CryptoStream(Stream.Null,sha,CryptoStreamMode.Write)){
            var h=new byte[512];var f=new byte[512];
            input.Position=1536;Read(input,h);Read(input,f);
            Check(crc(h,0,508)==U(h,508)&&crc(f,0,508)==U(f,508),"header CRC");
            var writer=Start(h,f,sink);var write=Feed(writer);
            long lba=U(h,40)+U(h,48),bytes=0;
            var raw=new byte[65024];var d=new byte[512];var misc=new byte[512];
            input.Position=(long)U(h,48)*512;
            for(uint seq=0;seq<U(f,68);seq++,lba+=128){
                Read(input,raw);Read(input,misc);Buffer.BlockCopy(raw,61632,d,0,512);
                Check(crc(d,0,508)==U(d,508),"descriptor CRC");
                descriptor(h,d,seq,lba);
                bytes+=write(d,raw);
            }
            sink.FlushFinalBlock();
            string hash=BitConverter.ToString(sha.Hash).Replace("-","").ToLowerInvariant();
            Check(input.Position==input.Length&&Committed(writer)&&U(f,68)==114432&&bytes==120185880,"committed r2 extent");
            Check(hash=="49fd258b59b040caff3f666cc58192b304cfc01e02b0b4f26bbbe7438f404e5d","r2 ADC bytes");
            Console.WriteLine("PASS NAD1 r2: 114432 chunks, 60092940 samples, SHA256="+hash);
        }
    }

    static void Main(string[] args){
        var app=Assembly.LoadFrom(args[0]);
        adc=app.GetType("CE32_console.NpV1SdAdc",true);
        var geom=app.GetType("CE32_console.NpSdGeometry",true);
        geometry=(Action<byte[],byte[],long,long>)Delegate.CreateDelegate(typeof(Action<byte[],byte[],long,long>),geom.GetMethod("Validate",All));
        descriptor=(Action<byte[],byte[],uint,long>)Delegate.CreateDelegate(typeof(Action<byte[],byte[],uint,long>),geom.GetMethod("Descriptor",All));
        crc=(Func<byte[],int,int,uint>)Delegate.CreateDelegate(typeof(Func<byte[],int,int,uint>),app.GetType("CE32_console.NpDownloadStream",true).GetMethod("Crc",All));
        Cases();
        if(args.Length>1)Replay(args[1]);
    }
}
