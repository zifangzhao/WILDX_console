using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

// Exercises the delivered UI and capability guards without opening a transport.
static class NpGuiReviewTests
{
    const BindingFlags All=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
    static Assembly app;static int checks;
    static Type T(string name){return app.GetType(name.Contains(".")?name:"USB512_interface."+name,true);}
    static object Get(object value,string name){return value.GetType().GetField(name,All).GetValue(value);}
    static void Set(object value,string name,object item){value.GetType().GetField(name,All).SetValue(value,item);}
    static object Call(object value,string name,params object[] args){return value.GetType().GetMethod(name,All).Invoke(value,args);}
    static void Need(bool value,string message){checks++;if(!value)throw new Exception(message);}
    static Button Button(object value,string name){return (Button)Get(value,name);}
    static object Status(uint state,uint flags,uint fault=0){
        var result=Activator.CreateInstance(T("CE32_console.NpSdStatus"),true);
        foreach(var pair in new[]{Tuple.Create("State",state),Tuple.Create("Flags",flags),Tuple.Create("Fault",fault),Tuple.Create("Capacity",100000U),Tuple.Create("Start",8192U),Tuple.Create("Mask",3U),Tuple.Create("Hz",20000U)})Set(result,pair.Item1,pair.Item2);
        return result;
    }
    static void Ble()
    {
        using(var form=(Form)Activator.CreateInstance(T("NpBleForm"),true)){
            ((Timer)Get(form,"timer")).Stop();
            form.ShowInTaskbar=false;form.StartPosition=FormStartPosition.Manual;form.Location=new System.Drawing.Point(-20000,-20000);form.Show();Application.DoEvents();
            var tools=(Control)Get(form,"tools");Need(!tools.Visible,"BLE expert tools start expanded");
            Button(form,"moreTools").PerformClick();Need(tools.Visible,"BLE tools cannot be expanded");
            Button(form,"moreTools").PerformClick();Need(!tools.Visible,"BLE tools cannot be collapsed");
            Need(Button(form,"startRecording").Parent==Button(form,"recordingsButton").Parent,"Recording and files split into different workflows");
            Need(Button(form,"syncTime").Parent==tools && Button(form,"recoverCatalog").Parent==tools,"Expert actions clutter primary recording row");
            foreach(string name in new[]{"startRecording","syncTime","usbStreaming","recoverCatalog"})Need(!Button(form,name).Enabled,"Disconnected command enabled: "+name);
            foreach(int family in new[]{1,2}){
                Set(form,"recorderVersion",family);
                uint flags=family==1?17U|256U|512U|8192U|16384U|1048576U:17U|8192U|16384U;
                Set(form,"current",Status(family==1?0U:1U,flags));Call(form,"UpdateRecordingActions",true);
                Need(Button(form,"startRecording").Enabled,"Idle manual Start unavailable for V"+family);
                foreach(uint state in family==1?new uint[]{1,2}:new uint[]{2,3,4}){
                    Set(form,"current",Status(state,flags));Call(form,"UpdateRecordingActions",true);
                    Need(!Button(form,"startRecording").Enabled,"Active/draining Start enabled V"+family+" state"+state);
                    Need(!Button(form,"syncTime").Enabled,"Active clock write enabled V"+family);
                    Need(!Button(form,"usbStreaming").Enabled,"Active mode switch enabled V"+family);
                    Need(!Button(form,"recoverCatalog").Enabled,"Active recovery enabled V"+family);
                }
                Set(form,"current",Status(family==1?0U:1U,17));Call(form,"UpdateRecordingActions",true);
                Need(!Button(form,"usbStreaming").Enabled,"Unadvertised mode switch enabled V"+family);
                if(family==1)Need(!Button(form,"syncTime").Enabled,"Legacy V1 without clock support has Sync enabled");
                Call(form,"UpdateRecordingActions",false);Need(!Button(form,"startRecording").Enabled,"Busy recording controls enabled");
            }
            // Do not gate V2 manual Start on cached recovery/full/profile qualification.
            Set(form,"recorderVersion",2);Set(form,"current",Status(1,17U|65536U|131072U));Call(form,"UpdateRecordingActions",true);
            Need(Button(form,"startRecording").Enabled,"V2 manual Start replaced firmware admission with a GUI gate");
        }
    }
    static void Download()
    {
        using(var form=(Form)Activator.CreateInstance(T("CE32_console.NpDownloadForm"),All,null,new object[]{null,false},null)){
            form.ShowInTaskbar=false;form.StartPosition=FormStartPosition.Manual;form.Location=new System.Drawing.Point(-20000,-20000);form.Show();Application.DoEvents();
            var combo=(ComboBox)Get(form,"sources");var list=(CheckedListBox)Get(form,"records");
            Need(!Button(form,"save").Enabled,"Download enabled without source/selection");
            Need(!form.Controls.Find("downloadTools",true).Single().Visible,"Download recovery tools start expanded");
            Button(form,"moreTools").PerformClick();Need(form.Controls.Find("downloadTools",true).Single().Visible,"Download tools cannot be expanded");
            Button(form,"moreTools").PerformClick();Need(!form.Controls.Find("downloadTools",true).Single().Visible,"Download tools cannot be collapsed");
            var type=form.GetType().GetNestedType("Source",All);var source=Activator.CreateInstance(type,true);
            Set(source,"Path",@"\\?\usb#vid_1209&pid_b386#npv1-001D00065942500B20313354#{offline}");Set(source,"Usb",true);Set(source,"Label","WILD-X V1 USB");
            combo.Items.Add(source);combo.SelectedItem=source;Call(form,"UpdateControls");
            Need(Button(form,"list").Enabled && !Button(form,"save").Enabled,"List/download readiness not separated");
            Set(form,"listedSource",source);
            var record=Activator.CreateInstance(T("CE32_console.NpDownloadRecord"),true);Set(record,"Session",1U);list.Items.Add(record,true);Call(form,"UpdateControls");
            Need(Button(form,"save").Enabled,"Checked downloadable recording unavailable");
            Set(record,"ValidationError","Invalid extent");Call(form,"UpdateControls");Need(!Button(form,"save").Enabled,"Unavailable recording enables Download");
            Set(record,"ValidationError",null);Call(form,"SetUsbBlocked",true);Need(!Button(form,"save").Enabled && !Button(form,"format").Enabled,"Active USB ownership allows download/format");
            Call(form,"SetUsbBlocked",false);Set(form,"busy",true);Call(form,"UpdateControls");Need(!Button(form,"save").Enabled && !Button(form,"deleteLast").Enabled,"Busy download allows another mutation");
            Need(((CheckBox)Get(form,"mergeDat")).Checked,"Combined DAT default lost");
        }
    }
    [STAThread]static int Main(string[] args){try{
        Application.EnableVisualStyles();app=Assembly.LoadFrom(Path.GetFullPath(args[0]));Ble();Download();
        Console.WriteLine("PASS "+checks+" delivered-assembly GUI readiness, legacy capability, active-operation and workflow checks; no transport opened.");return 0;
    }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}}
}
