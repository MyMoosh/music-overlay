using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using System.Linq;
using System.Drawing;
using System.Threading.Tasks;
class DiagnosticSmoke {
 [STAThread] static int Main(string[] args) {
    var type=Assembly.LoadFile(Path.GetFullPath(args[0])).GetType("Mini");
    var flags=BindingFlags.NonPublic|BindingFlags.Instance;
    Application.EnableVisualStyles();
    int result=1;
    using(var form=(Form)Activator.CreateInstance(type,true)){
      form.Shown+=async(o,e)=>{
       try{
        await Task.Delay(900);
        var menu=(ToolStripMenuItem)type.GetMethod("Preferences",flags).Invoke(form,null);
        menu.DropDownItems.Cast<ToolStripItem>().Single(x=>x.Text=="Bağlantı tanılama").PerformClick();
        await Task.Delay(1200);
        var dialog=(Form)type.GetField("diagnostics",flags).GetValue(form);
        if(!dialog.Visible)throw new Exception("Window");
        var buttons=dialog.Controls.OfType<Button>().ToArray();
        if(buttons.Length!=3||buttons.Any(x=>!x.Enabled))throw new Exception("Actions");
        foreach(var b in buttons)if(!dialog.ClientRectangle.Contains(b.Bounds))throw new Exception("Clipped");
        buttons.Single(x=>x.Text=="Yeniden bağlan").PerformClick();
        await Task.Delay(3500);
        if(buttons.Any(x=>!x.Enabled))throw new Exception("Reconnect");
        if(dialog.Controls.OfType<Label>().Any(l=>l.Text=="…"||l.Text.StartsWith("Durum okunamadı")))throw new Exception("Read");
        buttons.Single(x=>x.Text=="Kapat").PerformClick();
        if(!dialog.IsDisposed)throw new Exception("Close");
        Console.WriteLine("PASS "+args[0]+" diagnostics open, refresh, reconnect, close");
        result=0;
       }catch(Exception ex){Console.WriteLine(ex);}
       finally{form.Close();}
      };
      Application.Run(form);
    }
    return result;
 }
}
