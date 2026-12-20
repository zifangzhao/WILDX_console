using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

// Offline checks against the built application. No device or main-window startup.
static class NpBrandingTests
{
    static int checks;
    static void Check(bool ok,string what)
    {
        if(!ok)throw new InvalidOperationException(what);
        checks++;
    }
    [STAThread] static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        var app=Assembly.LoadFrom(args[0]);
        foreach(string file in new[]{"Waveform.ico","Logo-reverse.png"})
        using(var source=app.GetManifestResourceStream("USB512_interface."+file))
        using(var data=new MemoryStream()){
            Check(source!=null,"Missing "+file);
            source.CopyTo(data);
            Check(data.ToArray().SequenceEqual(File.ReadAllBytes(Path.Combine(args[1],file))),file+" content");
        }
        var flags=BindingFlags.Static|BindingFlags.NonPublic;
        var icon=(Icon)app.GetType("USB512_interface.NpPreviewTheme",true).GetField("ApplicationIcon",flags).GetValue(null);
        Check(icon!=null && icon.Width==32 && icon.Height==32,"Window icon");
        using(var dialog=new Form()){
            app.GetType("USB512_interface.WildXTheme",true).GetMethod("Apply",flags).Invoke(null,new object[]{dialog});
            Check(dialog.Icon==icon,"Shared dialog icon");
        }
        using(var tabs=(TabControl)Activator.CreateInstance(app.GetType("USB512_interface.WildXWorkspaceTabs",true),true)){
            foreach(string label in new[]{"USB Mode","BLE Mode","Data Download","Advanced"})tabs.TabPages.Add(label);
            tabs.Size=new Size(1150,130);
            tabs.CreateControl();
            foreach(int width in new[]{1150,tabs.GetTabRect(3).Right+40}){
                tabs.Width=width;
                int h=tabs.DisplayRectangle.Top, cyan=0;
                using(var bmp=new Bitmap(width,tabs.Height)){
                    tabs.DrawToBitmap(bmp,tabs.ClientRectangle);
                    for(int x=tabs.GetTabRect(3).Right+2;x<width;x++)for(int y=0;y<h;y++){
                        Color p=bmp.GetPixel(x,y);
                        if(p.G>165 && p.B>165 && p.R<90)cyan++;
                    }
                    if(width==1150 && args.Length>2)bmp.Save(args[2],System.Drawing.Imaging.ImageFormat.Png);
                    Check(width==1150 ? cyan>=20 : cyan==0,"Wireless arcs or narrow-width guard at "+width);
                }
            }
        }
        Console.WriteLine("PASS "+checks+" WILD-X branding checks");
    }
}
