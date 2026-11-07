using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using USB512_interface;

static class NpSpectrumTests
{
    static int checks;
    static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static void Need(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
    static int Length(double hz){int n=256;while(n<NpSpectrumBuffer.Capacity&&n*2<=hz*2)n*=2;return n;}
    static double Total(double[] db,int n,double hz){double total=0;for(int i=0;i<=n/2;i++)total+=Math.Pow(10,db[i]/10);return total*hz/n;}
    static int Peak(double[] db,int n){int result=1;for(int i=2;i<=n/2;i++)if(db[i]>db[result])result=i;return result;}
    static void MathChecks(){
        var fft=new NpSpectrumTransform();
        foreach(double hz in new[]{500.0,625,5000.0/9,1250,20000.0/12,7500,15000,20000,30000}){
            int n=Length(hz);var data=new double[n];var db=new double[n/2+1];double tone=Math.Min(151.3,hz/4);
            for(int i=0;i<n;i++)data[i]=1000+50*Math.Sin(2*Math.PI*tone*i/hz);
            fft.Compute(data,n,hz,db);
            Need(Math.Abs(Peak(db,n)*hz/n-tone)<=hz/n,"wrong peak at actual Fs="+hz);
            Need(Math.Abs(Total(db,n,hz)-1250)<5,"one-sided density normalization at Fs="+hz);
            double original=db[Peak(db,n)];
            for(int i=0;i<n;i++)data[i]=2000+100*Math.Sin(2*Math.PI*tone*i/hz);
            fft.Compute(data,n,hz,db);Need(Math.Abs(db[Peak(db,n)]-original-20*Math.Log10(2))<0.01,"amplitude dB scale");
        }
        var constant=new double[512];var output=new double[257];for(int i=0;i<constant.Length;i++)constant[i]=123;
        fft.Compute(constant,512,500,output);foreach(double p in output)Need(p==-160,"DC was not removed or output is nonfinite");
        for(int i=0;i<512;i++)constant[i]=(i&1)==0?20:-20;
        fft.Compute(constant,512,500,output);Need(Math.Abs(Total(output,512,500)-400)<0.01,"Nyquist power was doubled");
        bool rejected=false;try{fft.Compute(constant,2,500,output);}catch(ArgumentException){rejected=true;}Need(rejected,"degenerate Hann accepted");
        var sw=Stopwatch.StartNew();var full=new double[32768];var fullOutput=new double[16385];for(int i=0;i<20;i++)fft.Compute(full,32768,30000,fullOutput);
        Console.WriteLine("32768-point FFT average "+(sw.Elapsed.TotalMilliseconds/20).ToString("0.###")+" ms; fixed workspaces, max two updates/s, slow work gets three work intervals idle.");
    }
    static void HistoryChecks(){
        var history=new NpSpectrumBuffer();history.Configure(500);var snapshot=new double[NpSpectrumBuffer.Capacity];int n,epoch;double hz;long revision;
        for(ulong i=0;i<511;i++)history.Add(i,i*17,17);
        Need(!history.Snapshot(snapshot,out n,out hz,out epoch,out revision),"short history zero-filled");
        history.Add(511,511*17,17);Need(history.Snapshot(snapshot,out n,out hz,out epoch,out revision)&&n==512&&hz==500&&snapshot[0]==0&&snapshot[511]==511,"ordered exact snapshot");
        int oldEpoch=epoch;history.Add(512,513*17,17);Need(!history.Snapshot(snapshot,out n,out hz,out epoch,out revision)&&epoch!=oldEpoch,"gap bridged in FFT");
        for(ulong i=1;i<=511;i++)history.Add(i,(513+i)*17,17);Need(history.Snapshot(snapshot,out n,out hz,out epoch,out revision),"fresh contiguous history did not recover");
        history.Add(Double.NaN,1025*17,17);Need(!history.Snapshot(snapshot,out n,out hz,out epoch,out revision),"invalid sample retained as a spectrum");
        history.Configure(625);for(ulong i=0;i<1024;i++)history.Add(i,10000+i*7,7);
        Need(history.Snapshot(snapshot,out n,out hz,out epoch,out revision)&&n==1024&&hz==625,"actual rate/window change");
        history.Add(0,1,7);Need(!history.Snapshot(snapshot,out n,out hz,out epoch,out revision),"reset/regressed time bridged");
        history.Clear();history.Configure(500);var producer=Task.Run(()=>{for(ulong i=0;i<60000;i++)history.Add(i,i*13,13);});
        int snapshots=0;while(!producer.IsCompleted){if(history.Snapshot(snapshot,out n,out hz,out epoch,out revision)){for(int i=1;i<n;i++)Need(snapshot[i]==snapshot[i-1]+1,"torn concurrent history");snapshots++;}Thread.Yield();}
        producer.GetAwaiter().GetResult();Need(history.Snapshot(snapshot,out n,out hz,out epoch,out revision)&&snapshot[n-1]==59999,"latest bounded history");
        Console.WriteLine("Concurrent history snapshots: "+snapshots);
    }
    static object Field(object target,string name){return target.GetType().GetField(name,Flags).GetValue(target);}
    static void Refresh(NpSpectrumPanel panel){typeof(NpSpectrumPanel).GetMethod("RefreshSpectrum",Flags).Invoke(panel,null);}
    static void Pump(Func<bool> ready){var sw=Stopwatch.StartNew();while(!ready()){if(sw.ElapsedMilliseconds>5000)throw new Exception("Spectrum UI did not complete");Application.DoEvents();Thread.Sleep(5);}}
    static void PanelChecks(string output){
        Application.EnableVisualStyles();
        using(var form=new Form{ClientSize=new Size(960,290),ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,Location=new Point(-20000,-20000)})
        using(var panel=new NpSpectrumPanel{Dock=DockStyle.Fill}){
            form.Controls.Add(panel);form.Show();Application.DoEvents();panel.Configure(500,"P1 · Ch 0 · LFP");
            for(ulong i=0;i<1024;i++)panel.Append(40*Math.Sin(2*Math.PI*151.3*i/500),i*40,40);
            Refresh(panel);Pump(()=> (int)Field(panel,"plotIndex")>=0);
            var maximum=(NumericUpDown)Field(panel,"maximumHz");Need(maximum.Value==250&&maximum.Maximum==250,"BLE frequency axis exceeds Nyquist");
            using(var bitmap=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(bitmap,new Rectangle(Point.Empty,form.Size));bitmap.Save(Path.Combine(output,"spectrum-panel.png"),ImageFormat.Png);}
            panel.Configure(0,"P1 · Ch 1 · LFP");panel.Configure(500,"P1 · Ch 1 · LFP");Need(maximum.Value==250,"unknown rate lost selected frequency range");
            Need((int)Field(panel,"plotIndex")==-1,"old channel spectrum survived selection");
            form.Hide();Application.DoEvents();for(ulong i=0;i<1024;i++)panel.Append(1,i,1);
            var buffer=new double[NpSpectrumBuffer.Capacity];int n,g;double rate;long revision;
            Need(!panel.Input.Snapshot(buffer,out n,out rate,out g,out revision),"hidden preview still collected FFT samples");
            form.Show();Application.DoEvents();Refresh(panel);for(ulong i=0;i<512;i++)panel.Append(Math.Sin(i),i,1);Refresh(panel);
            Pump(()=> (int)Field(panel,"plotIndex")>=0);Need(true,"spectrum resumed");
            form.WindowState=FormWindowState.Minimized;Application.DoEvents();Refresh(panel);Need(!(bool)Field(panel,"collecting"),"minimized spectrum kept computing");
        }
    }
    [STAThread]static int Main(string[] args){try{Directory.CreateDirectory(args[0]);MathChecks();HistoryChecks();PanelChecks(args[0]);Console.WriteLine("PASS "+checks+" actual spectrum math/history/UI checks; no hardware.");return 0;}catch(Exception ex){Console.Error.WriteLine(ex);return 1;}}
}
