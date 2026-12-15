// Compile separately; pass the console from the staged runtime. No device or display.
using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

static class NpV1AdcControlsTests {
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static|BindingFlags.Instance;
    static Assembly host;
    static Type T(string n){return host.GetType(n.Contains(".")?n:"USB512_interface."+n,true);}
    static object New(string n,params object[] args){return Activator.CreateInstance(T(n),F,null,args,null);}
    static object Get(object x,string n){return x.GetType().GetField(n,F).GetValue(x);}
    static object Prop(object x,string n){return x.GetType().GetProperty(n,F).GetValue(x,null);}
    static void Set(object x,string n,object v){x.GetType().GetField(n,F).SetValue(x,v);}
    static void Need(bool b,string why){if(!b)throw new Exception(why);}
    static uint Word(byte[] b,int i){return BitConverter.ToUInt32(b,i*4);}
    static void Profile(bool sd,bool v2,bool available){
        object p=New("NpUsbRecordingProfile");
        Set(p,"AvailableMask",7);Set(p,"SelectedMask",1);Set(p,"SelectedHz",30000);
        Set(p,"Rates",new[]{15000,20000,30000});Set(p,"ExtIoAvailable",available);
        Set(p,"Status","fixture");Set(p,"Validate",new Func<int,int,string>((m,h)=>null));
        Set(p,"Warning",new Func<int,int,string>((m,h)=>null));
        using(var d=(Form)New("NpRecordingDialog",v2,1,30000,true,false,false,null,null,sd?New("NpSdRecordingOptions"):null)){
            d.GetType().GetMethod("AdoptProfile",F).Invoke(d,new[]{p});
            var box=(CheckBox)Get(d,"extIo");var rate=(ComboBox)Get(d,"rate");
            Need(box.Enabled==(!v2&&available)&&!(bool)Prop(d,"ExtIoAdc"),"profile admission / default");
            if(!box.Enabled)return;
            box.Checked=true;
            Need((bool)Prop(d,"ExtIoAdc") && !((Button)Get(d,"closedLoop")).Enabled && (sd || (bool)Prop(d,"Misc")),"select ADC");
            var ports=(CheckBox[])Get(d,"ports");
            ports[1].Checked=true;Need(!box.Enabled&&!box.Checked,"P12 must clear ADC");
            ports[1].Checked=false;box.Checked=true;
            rate.SelectedIndex=1;Need(!box.Enabled&&!box.Checked,"P1 20 must clear ADC");
        }
    }
    [STAThread] static void Main(string[] args){
        host=Assembly.LoadFrom(Path.GetFullPath(args[0]));
        using(var f=(Form)New("NpFirmwareForm",new object[]{null})){
            var combo=(ComboBox)Get(f,"firmwareTarget");
            var part=(ComboBox)Get(f,"bundledPart");
            Need(Prop(f,"SelectedFirmwareTarget")!=null,"classic V1 target");
            combo.SelectedIndex=1;Need(Prop(f,"SelectedFirmwareTarget")!=null,"camera target");
            combo.SelectedIndex=2;var r=Prop(f,"SelectedFirmwareTarget");
            Need(r!=null&&part.SelectedIndex==1&&!part.Enabled,"ADC full-only target: "+Get(f,"adcTargetError"));
            var path=(string)Prop(Prop(r,"full"),"path");
            var img=T("NpFirmwareImage").GetMethod("Load",F).Invoke(null,new object[]{Path.Combine(Path.GetDirectoryName(args[0]),"Firmware",path)});
            Need((bool)Get(img,"Full"),"WILDX did not recognize full image");
            Console.WriteLine("PASS firmware targets and full V1 HEX "+path);
        }
        Profile(false,false,true);Profile(true,false,true);Profile(true,false,false);Profile(true,true,true);Profile(false,true,true);
        Console.WriteLine("PASS USB and SD controls, exclusions and default off");
        var s=New("CE32_console.NpSdStatus");
        Set(s,"Mask",1U);Set(s,"Hz",30000U);Set(s,"Capacity",33554432U);
        Set(s,"Start",16384U);Set(s,"LastId",11U);
        var start=T("CE32_console.NpV1BleProtocol").GetMethod("ExtIoStart",F);
        var a=new object[]{s,33554432U,53U};
        foreach(uint flags in new uint[]{49,51,17,113,49|0x40000000,57}){
            Set(s,"Flags",flags);
            bool valid=flags==49||flags==51;
            try {
                var b=(byte[])start.Invoke(null,a);
                uint crc=~0U;
                for(int i=0;i<60;i++){crc^=b[i];for(int j=0;j<8;j++)crc=(crc>>1)^(0xedb88320U&(0U-(crc&1)));}
                var expected=new uint[]{0x31444c4e,1,2,12,1,30000,16384,33554432,53,flags==49?7U:6U,200000,0,0,0,0,~crc};
                Need(valid&&b.Length==64,"unsupported start");
                for(int i=0;i<16;i++)Need(Word(b,i)==expected[i],"NLD1 word "+i);
            }catch(TargetInvocationException e){if(valid||!(e.InnerException is IOException))throw;}
        }
        Console.WriteLine("PASS NLD1 immediate Start flags/rate/CRC; missing capability, busy, running and grid refusal");
    }
}
