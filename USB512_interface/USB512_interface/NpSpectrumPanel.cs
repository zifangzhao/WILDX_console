using System;
using System.Drawing;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace USB512_interface
{
    // Display-owned history only. No device, decoder or recording-file owner.
    internal sealed class NpSpectrumBuffer
    {
        internal const int Capacity=32768;
        readonly object gate=new object();
        readonly double[] values=new double[Capacity];
        int write,count,length,generation;
        long revision;double rate;ulong previous,step;bool havePrevious;
        internal int Generation {get{lock(gate)return generation;}}
        internal void Configure(double sampleRate)
        {
            if(Double.IsNaN(sampleRate)||Double.IsInfinity(sampleRate)||sampleRate<0)throw new ArgumentOutOfRangeException("sampleRate");
            lock(gate){if(rate==sampleRate)return;rate=sampleRate;length=256;
                while(length<Capacity&&length*2<=rate*2)length*=2;
                ResetLocked();}
        }
        void ResetLocked(){count=write=0;havePrevious=false;generation++;revision++;}
        internal void Clear(){lock(gate)ResetLocked();}
        internal void Add(double value,ulong tick,ulong stride)
        {
            lock(gate){
                if(rate<=0)return;
                if(Double.IsNaN(value)||Double.IsInfinity(value)||stride==0){ResetLocked();return;}
                if(havePrevious&&(step!=stride||previous>UInt64.MaxValue-stride||tick!=previous+stride))ResetLocked();
                values[write]=value;write=(write+1)%Capacity;count=Math.Min(count+1,Capacity);
                previous=tick;step=stride;havePrevious=true;revision++;
            }
        }
        internal bool Snapshot(double[] target,out int n,out double hz,out int epoch,out long version)
        {
            lock(gate){n=length;hz=rate;epoch=generation;version=revision;
                if(rate<=0||count<length)return false;
                int first=(write-length+Capacity)%Capacity;
                for(int i=0;i<length;i++)target[i]=values[(first+i)%Capacity];
                return true;
            }
        }
    }

    // One-sided density, mean removed, Hann window; fixed workspace avoids
    // recurring large FFT allocations while a recording is running.
    internal sealed class NpSpectrumTransform
    {
        readonly double[] real=new double[NpSpectrumBuffer.Capacity],imaginary=new double[NpSpectrumBuffer.Capacity],window=new double[NpSpectrumBuffer.Capacity];
        int windowLength;double windowPower;
        internal void Compute(double[] samples,int n,double hz,double[] densityDb)
        {
            if(n<4||n>NpSpectrumBuffer.Capacity||(n&(n-1))!=0||hz<=0||Double.IsNaN(hz)||Double.IsInfinity(hz)||samples.Length<n||densityDb.Length<n/2+1)throw new ArgumentException("Invalid spectrum input.");
            if(windowLength!=n){windowLength=n;windowPower=0;for(int i=0;i<n;i++){window[i]=0.5-0.5*Math.Cos(2*Math.PI*i/(n-1));windowPower+=window[i]*window[i];}}
            double mean=0;for(int i=0;i<n;i++){if(Double.IsNaN(samples[i])||Double.IsInfinity(samples[i]))throw new ArgumentException("Nonfinite spectrum sample.");mean+=samples[i];}mean/=n;
            for(int i=0;i<n;i++){real[i]=(samples[i]-mean)*window[i];imaginary[i]=0;}
            for(int i=1,j=0;i<n;i++){
                int bit=n>>1;for(; (j&bit)!=0;bit>>=1)j^=bit;j^=bit;
                if(i<j){double t=real[i];real[i]=real[j];real[j]=t;}
            }
            for(int size=2;size<=n;size<<=1){
                double wr=Math.Cos(-2*Math.PI/size),wi=Math.Sin(-2*Math.PI/size);
                for(int start=0;start<n;start+=size){double ur=1,ui=0;
                    for(int j=0;j<size/2;j++){
                        int a=start+j,b=a+size/2;double vr=real[b]*ur-imaginary[b]*ui,vi=real[b]*ui+imaginary[b]*ur;
                        real[b]=real[a]-vr;imaginary[b]=imaginary[a]-vi;real[a]+=vr;imaginary[a]+=vi;
                        double next=ur*wr-ui*wi;ui=ur*wi+ui*wr;ur=next;
                    }
                }
            }
            for(int k=0;k<=n/2;k++){
                double power=(real[k]*real[k]+imaginary[k]*imaginary[k])/(hz*windowPower);
                if(k!=0&&k!=n/2)power*=2;
                densityDb[k]=10*Math.Log10(Math.Max(1e-16,power));
            }
        }
    }

    internal sealed class NpSpectrumPanel : Control
    {
        readonly NpSpectrumBuffer input=new NpSpectrumBuffer();
        readonly NpSpectrumTransform transform=new NpSpectrumTransform();
        readonly double[] samples=new double[NpSpectrumBuffer.Capacity];
        readonly double[][] plots={new double[NpSpectrumBuffer.Capacity/2+1],new double[NpSpectrumBuffer.Capacity/2+1]};
        readonly NumericUpDown maximumHz=new NumericUpDown{Minimum=1,Maximum=15000,Value=250,Width=66,DecimalPlaces=0,AccessibleName="Spectrum maximum frequency in Hz"};
        readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer{Interval=500};
        volatile bool collecting;
        volatile bool computing;
        bool changingLimit;decimal preferredMaximumHz=250;
        int plotIndex=-1,plotLength,plotEpoch;long plottedRevision=-1;double plotRate;string title="",error;
        long nextComputeAt;
        Form owner;
        internal NpSpectrumBuffer Input {get{return input;}}
        internal NpSpectrumPanel()
        {
            DoubleBuffered=true;BackColor=Color.FromArgb(27,36,50);ForeColor=Color.FromArgb(221,230,242);
            Controls.Add(maximumHz);maximumHz.ValueChanged+=delegate{if(!changingLimit)preferredMaximumHz=maximumHz.Value;Invalidate();};
            timer.Tick+=delegate{RefreshSpectrum();};
        }
        internal void Configure(double sampleRate,string traceTitle)
        {
            if(title!=traceTitle){title=traceTitle;Clear();}
            input.Configure(sampleRate);
            if(sampleRate>0){decimal limit=(decimal)Math.Max(1,Math.Min(15000,Math.Floor(sampleRate/2)));
                changingLimit=true;try{maximumHz.Maximum=limit;maximumHz.Value=Math.Min(preferredMaximumHz,limit);}finally{changingLimit=false;}}
            maximumHz.Enabled=sampleRate>0;Invalidate();
        }
        internal void Clear(){input.Clear();plotIndex=-1;error=null;Invalidate();}
        internal void Append(double value,ulong sourceTick,ulong step){if(collecting)input.Add(value,sourceTick,step);}
        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);RefreshActivity();
        }
        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);if(timer==null)return;
            if(owner!=null){owner.VisibleChanged-=OwnerChanged;owner.Resize-=OwnerChanged;}
            owner=FindForm();if(owner!=null){owner.VisibleChanged+=OwnerChanged;owner.Resize+=OwnerChanged;}
            RefreshActivity();
        }
        void OwnerChanged(object sender,EventArgs e){RefreshActivity();}
        void RefreshActivity()
        {
            if(timer==null||IsDisposed)return;
            var form=owner??FindForm();bool active=Visible&&form!=null&&form.Visible&&form.WindowState!=FormWindowState.Minimized;
            if(collecting!=active){collecting=active;Clear();}
            timer.Enabled=active;
        }
        protected override void OnResize(EventArgs e){base.OnResize(e);if(maximumHz!=null)maximumHz.Location=new Point(Math.Max(0,Width-102),4);}
        void RefreshSpectrum()
        {
            var form=FindForm();bool active=Visible&&form!=null&&form.Visible&&form.WindowState!=FormWindowState.Minimized;
            if(collecting!=active){collecting=active;Clear();}
            if(!active||computing||Stopwatch.GetTimestamp()<nextComputeAt)return;
            int n,epoch;double hz;long revision;
            if(!input.Snapshot(samples,out n,out hz,out epoch,out revision)){if(plotIndex!=-1){plotIndex=-1;Invalidate();}return;}
            if(plotIndex>=0&&plotEpoch==epoch&&plottedRevision==revision)return;
            int destination=plotIndex==0?1:0;computing=true;
            Task.Run(()=>{
                long started=Stopwatch.GetTimestamp();
                string failure=null;try{transform.Compute(samples,n,hz,plots[destination]);}catch(Exception ex){failure=ex.Message;}
                long work=Stopwatch.GetTimestamp()-started;
                if(IsDisposed||!IsHandleCreated){computing=false;return;}
                try{BeginInvoke((Action)(()=>{
                    computing=false;nextComputeAt=Stopwatch.GetTimestamp()+Math.Max(0,work*3);if(IsDisposed)return;
                    if(input.Generation==epoch&&collecting){plotIndex=failure==null?destination:-1;plotLength=n;plotRate=hz;plotEpoch=epoch;plottedRevision=revision;error=failure;Invalidate();}
                }));}catch(InvalidOperationException){computing=false; /* Closing preview; recording is independent. */ }
            });
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);var g=e.Graphics;var area=new RectangleF(60,35,Math.Max(1,Width-78),Math.Max(1,Height-60));
            using(var text=new SolidBrush(ForeColor))using(var grid=new Pen(Color.FromArgb(50,64,82)))using(var line=new Pen(Color.FromArgb(118,182,255),1.4f)){
                string caption="PSD · "+title;
                if(plotIndex>=0&&plotEpoch==input.Generation)caption+=" · Δf "+(plotRate/plotLength).ToString("0.##")+" Hz";
                g.DrawString(caption,Font,text,new RectangleF(8,5,Math.Max(1,Width-120),25));g.DrawString("Hz",Font,text,Width-32,7);
                double max=(double)maximumHz.Value;
                for(int db=-60;db<=80;db+=20){float y=area.Bottom-(db+60)/140f*area.Height;g.DrawLine(grid,area.Left,y,area.Right,y);g.DrawString(db.ToString(),Font,text,25,y-7);}
                for(int i=0;i<=4;i++){float x=area.Left+area.Width*i/4;g.DrawLine(grid,x,area.Top,x,area.Bottom);g.DrawString((max*i/4).ToString("0.#"),Font,text,x-8,area.Bottom+3);}
                g.DrawString("dB",Font,text,3,area.Top-17);
                if(plotIndex<0||plotEpoch!=input.Generation){g.DrawString(error==null?"Waiting for continuous samples…":"Spectrum unavailable",Font,text,area.Left+12,area.Top+12);return;}
                var saved=g.Save();g.SetClip(area);
                try{
                    double[] data=plots[plotIndex];int last=Math.Min(plotLength/2,(int)Math.Floor(max*plotLength/plotRate));
                    PointF previous=new PointF();bool have=false;int columns=Math.Max(1,Math.Min(last,(int)area.Width));
                    for(int x=0;x<=columns;x++){
                        int first=x*last/(columns+1),end=Math.Min(last,(x+1)*last/(columns+1));double peak=-160;
                        for(int k=first;k<=end;k++)peak=Math.Max(peak,data[k]);
                        var point=new PointF(area.Left+area.Width*x/columns,area.Bottom-(float)((peak+60)/140)*area.Height);
                        if(have)g.DrawLine(line,previous,point);previous=point;have=true;
                    }
                }finally{g.Restore(saved);}
                g.DrawString("counts²/Hz",Font,text,area.Right-85,area.Top+3);
            }
        }
        protected override void Dispose(bool disposing){if(disposing){collecting=false;if(owner!=null){owner.VisibleChanged-=OwnerChanged;owner.Resize-=OwnerChanged;}timer.Stop();timer.Dispose();}base.Dispose(disposing);}
    }
}
