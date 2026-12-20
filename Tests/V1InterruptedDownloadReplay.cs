// Offline replay: <WILDX_console.exe> <captured FS2 report root> <read-only V1 extents root> <new output root>
// Does not enumerate devices, issue commands or open a physical card. Feed the
// real list/download handlers the same captured metadata and original extents.
using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

static class V1InterruptedDownloadReplay {
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static|BindingFlags.Instance;
    const long Start=157597696,Data=157614080,RetainedEnd=157786112;
    const uint Session=1811554338;
    static string meta,raw,dest;
    static Assembly app;
    static readonly JavaScriptSerializer Json=new JavaScriptSerializer{MaxJsonLength=2000000};
    static int checks;
    static void Check(bool ok,string reason){if(!ok)throw new Exception(reason);checks++;}
    static object Get(object obj,string name){var t=obj.GetType();var f=t.GetField(name,F);return f!=null?f.GetValue(obj):t.GetProperty(name,F).GetValue(obj,null);}
    static void Set(object obj,string name,object value){obj.GetType().GetField(name,F).SetValue(obj,value);}
    static Type T(string name){return app.GetType("CE32_console."+name,true);}
    static string Hash(string name){using(var sha=SHA256.Create())using(var input=File.OpenRead(name))return BitConverter.ToString(sha.ComputeHash(input)).Replace("-","").ToLowerInvariant();}
    static Dictionary<string,object> Load(string file){return Json.Deserialize<Dictionary<string,object>>(File.ReadAllText(file));}

    sealed class Card : Stream {
        readonly Dictionary<long,Stream> areas=new Dictionary<long,Stream>();
        readonly long length;
        public long Bytes,HighestBodyRead;
        public string Damage;
        public Card(string stage){
            var f=Load(Path.Combine(meta,"r09-record",stage+"-fs2.json"));
            length=Convert.ToInt64(f["capacity"])*512;
            foreach(int n in new[]{16,24,112,113,114,115,128})
                areas.Add(n*512L,new MemoryStream(Convert.FromBase64String((string)f[n==128?"entries":"s"+n]),false));
            // The other 92 directory entries are real; their unprovided recording
            // bodies are holes, not substitutes for older test recordings.
            areas.Add(157515776L*512,File.OpenRead(Path.Combine(raw,"r08-record","clean.bin")));
            areas.Add(Start*512,File.OpenRead(Path.Combine(raw,"r09-record",stage=="at-reset"?"before-recovery.bin":"break.bin")));
            if(stage=="next")areas.Add(RetainedEnd*512,File.OpenRead(Path.Combine(raw,"r09-record","next.bin")));
        }
        public override bool CanRead{get{return true;}}
        public override bool CanSeek{get{return true;}}
        public override bool CanWrite{get{return false;}}
        public override long Length{get{return length;}}
        public override long Position{get;set;}
        public override long Seek(long off,SeekOrigin origin){return Position=(origin==SeekOrigin.Begin?0:origin==SeekOrigin.Current?Position:Length)+off;}
        public override void SetLength(long size){throw new NotSupportedException();}
        public override void Write(byte[] b,int off,int count){throw new Exception("Card write attempted");}
        public override void Flush(){}
        protected override void Dispose(bool disposing){if(disposing)foreach(var region in areas.Values)region.Dispose();base.Dispose(disposing);}
        public override int Read(byte[] b,int off,int count){
            if(Position<0||Position>Length)throw new IOException("Read outside card");
            int n=(int)Math.Min(count,Length-Position);
            Array.Clear(b,off,n);
            foreach(var pair in areas){
                long a=Math.Max(Position,pair.Key),z=Math.Min(Position+n,pair.Key+pair.Value.Length);
                if(z<=a)continue;
                Stream file=pair.Value;file.Position=a-pair.Key;
                for(int j=0;j<z-a;){int p=file.Read(b,off+(int)(a-Position)+j,(int)(z-a)-j);if(p==0)throw new EndOfStreamException();j+=p;}
                if(pair.Key==Start*512 && z>Data*512)HighestBodyRead=Math.Max(HighestBodyRead,z-Data*512);
            }
            long held=Position;Position+=n;Bytes+=n;
            if(Damage!=null){
                long loc=Damage=="opening"?(Start+8)*512+52:Damage=="bound"?(Start+9)*512+24:
                    Damage=="gap"?Data*512+5*65536+65024+22:Damage=="zero"?Data*512+61632:
                    Damage=="read"?Data*512+120*512:-1;
                if(loc>=held && loc<Position){
                    if(Damage=="read")throw new IOException("simulated read error");
                    b[off+(int)(loc-held)]^=1;
                }
            }
            return n;
        }
    }
    static object[] Read(Card stream,Func<bool> cancel=null){
        return ((IEnumerable)T("NpCatalogRecovery").GetMethod("ReadForDownload",F).Invoke(null,new object[]{stream,cancel,null,false})).Cast<object>().ToArray();
    }
    static object Interrupted(object[] all){return all.Single(r=>(uint)Get(r,"Session")==Session);}
    static void Inspect(object[] all,string stage){
        var r=Interrupted(all);
        Check((bool)Get(r,"Downloadable")&&(bool)Get(r,"AutomaticPrefix"),"not eligible: "+r);
        Check(!(bool)Get(r,"Complete")&&(uint)Get(r,"Chunks")==0,"synthetic footer");
        Check((uint)Get(r,"PrefixChunks")==1296 && (long)Get(r,"DownloadEnd")==Data+1296*128,"wrong readable extent");
        Check((long)Get(r,"End")== (stage=="at-reset"?157876224:RetainedEnd),"allocator end changed");
        Check(r.ToString().Contains("~3.4028 s")&&r.ToString().Contains("81.00 MiB")&&r.ToString().Contains("INCOMPLETE"),"bad display: "+r);
        long required=(long)T("NpDownloadForm").GetMethod("RequiredBytes",F).Invoke(null,new object[]{r});
        Check(required>=1296L*65536,"wrong free space estimate");
        Check(all.Count(x=>(bool)Get(x,"Complete"))==(stage=="next"?2:1),"sealed neighbors missing");
        Console.WriteLine(stage+" "+r.ToString().Split(new[]{" — V1 filesystem"},StringSplitOptions.None)[0]);
    }
    static void ExpectSession(string output,int index,bool merged) {
        string label=index==0?"clean":index==1?"break":"next";
        string file=Path.Combine(meta,index==0?"r08-record":"r09-record",label+"-strict-wildx.json");
        var strict=Load(file);
        var expected=Load(file.Replace("-strict-wildx","-decode"));
        var recorded=(Dictionary<string,object>)expected[index==1?"including_unconfirmed_tail":"confirmed"];
        var adc=(Dictionary<string,object>)recorded["adc"];
        string prefix=merged?"neuropixels_":"np1_";
        int ap=Convert.ToInt32(strict["ap_rows"]),lfp=Convert.ToInt32(strict["lfp_rows"]);
        Check(new FileInfo(Path.Combine(output,prefix+"ap.dat")).Length==768L*ap,label+" AP rows");
        Check(new FileInfo(Path.Combine(output,prefix+"lfp.dat")).Length==768L*lfp,label+" LFP rows");
        Check(Hash(Path.Combine(output,"adc.dat"))==(string)adc["sha256"],label+" ADC byte mismatch");
        string status=File.ReadAllText(Path.Combine(output,"capture_status.txt"));
        Check(status.Split('\n').Count(x=>x.StartsWith("lossless="))==1,label+" duplicate lossless key");
        var settings=Load(Path.Combine(output,"recording_settings.json"));
        Check((bool)settings["recording_complete"]==(index!=1),"wrong completion label");
        Check(((string)settings["dat_files"]).Contains("adc.dat"),label+" ADC missing in file list");
        Check(File.ReadAllText(Path.Combine(output,"adc_encoding.txt")).Contains("extio_adc_samples="+adc["samples"]),"ADC sidecar");
        if(index==1)Check(!((string)settings["missing_sample_encoding"]).Contains("placeholders"),"recovery advertised padding");
        Check(status.Contains("extio_adc_samples="+adc["samples"])&&status.Contains("extio_adc_faults=0")&&
              status.Contains("np1_uncalibrated=True"),label+" ADC metadata");
        Check(status.Contains("np1_ap_rows="+ap)&&status.Contains("np1_lfp_rows="+lfp),label+" report rows");
        if(index==1){
            Check(status.StartsWith("complete=False")&&status.Contains("firmware_committed=False")&&
                  status.Contains("recovered_prefix_chunks=1296")&&status.Contains("prefix_export_finished=True")&&
                  status.Contains("np1_scanned_counter_errors=0")&&status.Contains("np1_scanned_frame_errors=0")&&
                  status.Contains("recovered_duration_seconds=3.4028"),"prefix report");
            Check(Convert.ToDouble(settings["recovered_duration_seconds"])==ap/30000.0,"recording settings duration");
            Check(BitConverter.ToUInt32(File.ReadAllBytes(Path.Combine(output,"footer.bin")),68)==0,"footer rewritten");
            Check(new FileInfo(Path.Combine(output,"analogin.dat")).Length==1296*512,"legacy misc");
            Check(new FileInfo(Path.Combine(output,"sensors.bin")).Length==1296*164,"sensor snapshots");
        }
        Console.WriteLine(label+" AP="+ap+" LFP="+lfp+" ADC="+adc["samples"]+" ADC SHA256="+adc["sha256"]+" path="+output);
    }

    static void Wait(Form form,string operation) {
        Task task=(Task)form.GetType().GetMethod(operation,F).Invoke(form,null);
        var sw=Stopwatch.StartNew();
        while(!task.IsCompleted){
            if(sw.Elapsed.TotalSeconds>60)throw new Exception(operation+" timeout");
            Application.DoEvents();Thread.Sleep(2);
        }
        task.GetAwaiter().GetResult();Application.DoEvents();
        Console.WriteLine(operation+" "+((Control)Get(form,"status")).Text);
    }
    static void Ui(){
        Type ft=T("NpDownloadForm");
        using(var form=(Form)Activator.CreateInstance(ft,F,null,new object[]{null,false},null)){
            var list=(CheckedListBox)Get(form,"records");
            var sources=(ComboBox)Get(form,"sources");
            var entry=Activator.CreateInstance(ft.GetNestedType("Source",F),true);
            Set(entry,"Path","offline-read-only");Set(entry,"Label","Captured V1");Set(entry,"MediaType","Disk image");
            int opens=0;
            Set(form,"openReader",(Func<string,Stream>)(s=>{opens++;return new Card("next");}));
            sources.Items.Add(entry);sources.SelectedIndex=0;
            var output=Directory.CreateDirectory(Path.Combine(dest,"download")).FullName;
            ((TextBox)Get(form,"destination")).Text=output;
            Wait(form,"ListAsync");
            var all=list.Items.Cast<object>().ToArray();
            Inspect(all,"next");
            for(int i=0;i<all.Length;i++){
                uint id=(uint)Get(all[i],"Session");
                if(id>=Session-1 && id<=Session+1)list.SetItemChecked(i,true);
            }
            ft.GetMethod("UpdateControls",F).Invoke(form,null);
            Check(list.CheckedItems.Count==3&&((Button)Get(form,"save")).Enabled,"download control not enabled");
            Check(((CheckBox)Get(form,"mergeDat")).Checked,"default merge changed");
            Wait(form,"SaveAsync");
            Check(opens==2,"did not reopen read-only catalog");
            var record=Interrupted(list.Items.Cast<object>().ToArray());
            Check(record.ToString().Contains("3.4028 s recovered")&&record.ToString().Contains("INCOMPLETE")&&
                 list.CheckedItems.Count==3,"recovered row or selection missing: "+record);
            var folders=Directory.GetFiles(output,"descriptor.bin",SearchOption.AllDirectories);
            Check(folders.Length==3,"not all selected sessions exported");
            foreach(string file in folders){
                int i=checked((int)(BitConverter.ToUInt32(File.ReadAllBytes(file),12)-(Session-1)));
                string folder=Path.GetDirectoryName(file);
                ExpectSession(folder,i,true);
                if(i==1){
                    var report=File.ReadAllText(Path.Combine(folder,"download_catalog.txt"));
                    Check(report.Contains("footer_reported_chunks=0")&&report.Contains("recovered_duration_seconds=3.4028"),"catalog recovery receipt");
                    var perf=(Dictionary<string,object>)Load(Path.Combine(folder,"download_performance.json"))["record"];
                    Check((bool)perf["prefix_recovery"]&&Convert.ToUInt32(perf["recovered_chunks"])==1296,"download receipt");
                }
            }
        }
    }
    static void Download(bool damaged){
        using(var image=new Card("at-reset")){
            image.Damage=damaged?"gap":null;
            var record=Interrupted(Read(image));
            string output=Path.Combine(dest,damaged?"damaged":"early");
            using(var prefetch=(Stream)Activator.CreateInstance(T("NpDownloadPrefetchStream"),F,null,new object[]{
                image,Start*512,(long)Get(record,"DownloadEnd")*512,(Func<bool>)(()=>false),1024*1024,false},null)){
                uint chunks=0;double seconds=0;
                Action<uint,double> save=(n,t)=>{chunks=n;seconds=t;};
                T("NpCe64Export").GetMethod("ExportRecovered",F).Invoke(null,new object[]{prefetch,record,output,null,null,save});
                if(!damaged){
                    Check(chunks==1296&&seconds==3.4028,"wrong prefix");
                    ExpectSession(output,1,false);
                }else{
                    Check(chunks==5&&seconds>0&&seconds<0.014,"skipped a damaged chunk");
                    Check(new FileInfo(Path.Combine(output,"analogin.dat")).Length==5*512,"misc rollback");
                    image.Position=(Data+5*128)*512+61632+492;
                    byte[] ordinal=new byte[8];image.Read(ordinal,0,8);
                    Check(new FileInfo(Path.Combine(output,"adc.dat")).Length==2*BitConverter.ToInt64(ordinal,0),"ADC rollback");
                    Check(new FileInfo(Path.Combine(output,"np1_ap.dat")).Length==768*Math.Round(seconds*30000),"duration did not roll back");
                    Console.WriteLine("Damaged misc #5: kept "+chunks+" chunks, "+seconds+" s.");
                }
            }
        }
    }
    [STAThread] static int Main(string[] args){
        try{
            Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
            app=Assembly.LoadFrom(args[0]);meta=args[1];raw=args[2];dest=args[3];
            if(Directory.Exists(dest)||File.Exists(dest))throw new Exception("Use a new output folder.");
            Console.WriteLine(app.GetName().Version+" SHA256="+Hash(args[0]));
            foreach(string name in new[]{"at-reset","break","next"})using(var card=new Card(name)){
                Inspect(Read(card),name);
                Check(card.Bytes<512*1024,"listing scanned payload");
                Console.WriteLine("Metadata bytes read: "+card.Bytes);
            }
            foreach(string damage in new[]{"opening","bound","read","zero"})using(var card=new Card("next")){
                card.Damage=damage;
                var all=Read(card);
                Check(!(bool)Get(Interrupted(all),"Downloadable"),"unsafe recovery: "+damage);
                Check(all.Count(r=>(bool)Get(r,"Complete"))==2,"blocked neighbors: "+damage);
            }
            using(var card=new Card("next")){
                try{Read(card,()=>true);throw new Exception("cancel ignored");}
                catch(TargetInvocationException ex){Check(ex.InnerException is OperationCanceledException,"cancel");}
            }
            Download(true);Download(false);
            using(var guard=new System.Threading.Timer(_=>{Console.Error.WriteLine("UI blocked by unexpected prompt/timeout");Environment.Exit(3);},null,90000,Timeout.Infinite))
                Ui();
            Console.WriteLine("PASS "+checks+" checks. Source read only. No device used.");return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
