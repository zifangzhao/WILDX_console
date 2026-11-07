using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

static class NpSpectrumAppTests
{
    const BindingFlags F=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    static int checks;
    static object Field(object value,string name){return value.GetType().GetField(name,F).GetValue(value);}
    static object Call(object value,string name,params object[] args){try{return value.GetType().GetMethod(name,F).Invoke(value,args);}catch(TargetInvocationException ex){throw ex.InnerException??ex;}}
    static void Need(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
    static void Wait(Func<bool> ready,string why){var sw=Stopwatch.StartNew();while(!ready()){if(sw.ElapsedMilliseconds>6000)throw new Exception(why);Application.DoEvents();Thread.Sleep(5);}}
    static double Peak(object panel){int which=(int)Field(panel,"plotIndex");var db=((double[][])Field(panel,"plots"))[which];int n=(int)Field(panel,"plotLength"),peak=1;for(int i=2;i<=n/2;i++)if(db[i]>db[peak])peak=i;return peak*(double)Field(panel,"plotRate")/n;}
    static long Sum(short[] data){long sum=0;for(int i=0;i<data.Length;i++)sum=unchecked(sum*31+data[i]);return sum;}
    static void Feed(Form form,int hz,ref long source,int batches)
    {
        var data=new short[512*384];var method=form.GetType().GetMethod("PushSamples",F,null,new[]{typeof(int),typeof(short[]),typeof(int),typeof(short[]),typeof(int)},null);
        for(int block=0;block<batches;block++){
            for(int row=0;row<512;row++){
                short a=(short)Math.Round(60*Math.Sin(2*Math.PI*150*(source+row)/hz));
                short b=(short)Math.Round(50*Math.Sin(2*Math.PI*60*(source+row)/hz));
                for(int ch=0;ch<384;ch++)data[row*384+ch]=ch==1?b:a;
            }
            long before=Sum(data);method.Invoke(form,new object[]{1,data,512,null,0});Need(before==Sum(data),"Preview modified supplied recording samples");
            source+=512;Application.DoEvents();Thread.Sleep(25);
        }
    }
    static void Usb(Assembly assembly,bool np2,string output)
    {
        var type=assembly.GetType("USB512_interface.NeuropixelsPreviewForm",true);
        using(var form=(Form)type.GetConstructor(F,null,new[]{typeof(int),typeof(int),typeof(bool),typeof(int)},null).Invoke(new object[]{20000,np2?7:3,np2,np2?12:10})){
            try{
                form.ShowInTaskbar=false;form.StartPosition=FormStartPosition.Manual;form.Location=new Point(-20000,-20000);form.Show();Application.DoEvents();
                var enabled=(CheckBox)Field(form,"spectrumBox");var channels=(ComboBox)Field(form,"spectrumChannel");var panel=(Control)Field(form,"spectrum");
                Need(!enabled.Checked&&!panel.Visible,"Spectrum should default off");enabled.Checked=true;Application.DoEvents();
                Need(channels.Items.Count==64&&panel.Visible,"Current-page channel selector or panel missing");
                long source=0;Feed(form,20000,ref source,80);
                Wait(()=> (int)Field(panel,"plotIndex")>=0,"USB spectrum did not receive drained preview samples");
                Need(Math.Abs(Peak(panel)-150)<1,"Wrong USB channel/Fs: "+Peak(panel));
                Need((double)Field(panel,"plotRate")==20000,"USB PSD rate changed to render cadence");
                var graph=(Control)Field(form,"graph");Need(graph.Bottom<=panel.Top&&graph.Height>100,"Waveform/spectrum overlap or cutoff");
                using(var bitmap=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(bitmap,new Rectangle(Point.Empty,form.Size));bitmap.Save(Path.Combine(output,np2?"usb-v2-spectrum.png":"usb-v1-spectrum.png"),ImageFormat.Png);}
                channels.SelectedIndex=1;Need((int)Field(panel,"plotIndex")==-1,"Old channel spectrum retained");
                Feed(form,20000,ref source,80);Wait(()=> (int)Field(panel,"plotIndex")>=0,"New channel spectrum did not recover");Need(Math.Abs(Peak(panel)-60)<1,"PSD did not follow selected hardware channel");
                form.ClientSize=new Size(840,450);Application.DoEvents();Need(graph.Bottom<=panel.Top&&graph.Height>=100,"Small preview clips spectrum into waveform");
                if(!np2){((ComboBox)Field(form,"bandBox")).SelectedIndex=1;Need((int)Field(panel,"plotIndex")==-1,"AP history leaked into LFP");}
                form.Hide();Application.DoEvents();Need(!(bool)Field(panel,"collecting"),"Hidden USB spectrum remained active");
                enabled.Checked=false;
            }finally{form.Close();}
        }
    }
    static void Ble(Assembly app,bool np2,string output)
    {
        using(var connection=(IDisposable)Activator.CreateInstance(app.GetType("USB512_interface.NpBleConnection",true),true))
        using(var form=(Form)Activator.CreateInstance(app.GetType("USB512_interface."+(np2?"NpBlePreviewForm":"NpV1BlePreviewForm"),true),F,null,new object[]{connection,null,(Func<bool>)(()=>true),null},null)){
            // Keep the actual parent/layout; stop its device timer before pumping
            // messages. The independent spectrum timer consumes synthetic samples.
            form.ClientSize=new Size(850,550);form.ShowInTaskbar=false;form.StartPosition=FormStartPosition.Manual;form.Location=new Point(-20000,-20000);
            form.Show();Application.DoEvents();((System.Windows.Forms.Timer)Field(form,"timer")).Stop();
            var checkbox=(CheckBox)Field(form,"spectrumEnabled");var panel=(Control)Field(form,"spectrum");var plot=(Control)Field(form,"plot");
            Need(!checkbox.Checked&&!panel.Visible,"BLE spectrum should default off");checkbox.Checked=true;Application.DoEvents();
            Need(checkbox.Visible&&checkbox.Parent.ClientRectangle.Contains(checkbox.Bounds),"BLE spectrum toggle clipped: "+checkbox.Bounds+" in "+checkbox.Parent.ClientRectangle);
            double fs=np2?500:20000.0*780/28080;
            if(np2){Call(plot,"SetSampleRate",500U);Call(plot,"SetHighPass",0.0);
                for(ulong block=0;block<32;block++){
                    var data=new ushort[32,1];for(int i=0;i<32;i++)data[i,0]=(ushort)(2048-(int)Math.Round(60*Math.Sin(2*Math.PI*150*(block*32+(ulong)i)/fs)));
                    Call(plot,"Append",data,block*32*40,40UL,0xffffffffUL);
                }
            }else{Call(plot,"Clear",20000.0*780);var data=new double[1024];for(int i=0;i<data.Length;i++)data[i]=60*Math.Sin(2*Math.PI*150*i/fs);Call(plot,"Append",data,0UL,28080UL);}
            Need(!((System.Windows.Forms.Timer)Field(form,"timer")).Enabled,"Device timer was not isolated before synthetic replay");
            Wait(()=> (int)Field(panel,"plotIndex")>=0,"Delivered BLE plot did not feed the shared spectrum");
            Need(Math.Abs((double)Field(panel,"plotRate")-fs)<0.001&&Math.Abs(Peak(panel)-150)<1,"BLE spectrum used AP rate or wrong samples");
            Need(panel.ForeColor.GetBrightness()>0.5,"BLE theme made spectral text unreadable");
            var traces=(Control)Field(form,np2?"multiPlots":"traces");Need(traces.Bottom<=panel.Top,"BLE waveform overlaps spectrum");
            using(var bitmap=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(bitmap,new Rectangle(Point.Empty,form.Size));bitmap.Save(Path.Combine(output,np2?"ble-v2-spectrum.png":"ble-v1-spectrum.png"),ImageFormat.Png);}
            form.ClientSize=new Size(700,450);Application.DoEvents();Need(panel.Bottom<=form.ClientSize.Height&&traces.Bottom<=panel.Top,"BLE minimum-size panel cutoff");
            Need(checkbox.Parent.ClientRectangle.Contains(checkbox.Bounds),"BLE spectrum toggle clipped at minimum width");
            form.Hide();Application.DoEvents();Need(!(bool)Field(panel,"collecting"),"Hidden BLE spectrum kept computing");form.Close();
        }
    }
    [STAThread]static int Main(string[] args){try{Directory.CreateDirectory(args[1]);Application.EnableVisualStyles();var app=Assembly.LoadFrom(Path.GetFullPath(args[0]));bool ble=args.Length>2&&args[2]=="ble";if(ble){Ble(app,false,args[1]);Ble(app,true,args[1]);}else{Usb(app,false,args[1]);Usb(app,true,args[1]);}Console.WriteLine("PASS "+checks+" actual delivered "+(ble?"BLE":"USB")+" V1/V2 spectrum checks; selected channel/Fs, input preservation, reset, minimum layout, hidden lifecycle. Synthetic samples only; no hardware/radio.");return 0;}catch(Exception ex){Console.Error.WriteLine(ex);return 1;}}
}
