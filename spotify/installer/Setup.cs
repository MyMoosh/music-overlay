using System;
using System.Windows.Forms;
using System.Drawing;
using System.IO;
using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;

internal static class SafeInstall {
    static void CheckPath(string path) {
        for (; path != null; path = Path.GetDirectoryName(path)) {
            try {
                if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Bağlantılı kurulum yolu reddedildi.");
            } catch (FileNotFoundException) {} catch (DirectoryNotFoundException) {}
        }
    }

    internal static void Verify(Stream data, string expected) {
        using (var sha = SHA256.Create()) {
            if (data == null || !String.Equals(BitConverter.ToString(sha.ComputeHash(data)).Replace("-", ""), expected, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Spotify Mini bütünlük doğrulaması başarısız.");
        }
    }

    internal static void Package(string destination) {
        var assembly = Assembly.GetExecutingAssembly();
        using (var digest = new StreamReader(assembly.GetManifestResourceStream("Mini.sha256")))
        using (var input = assembly.GetManifestResourceStream("Mini")) {
            string expected = digest.ReadToEnd().Trim();
            if (destination == null) Verify(input, expected);
            else Write(input, destination, expected);
        }
    }

    internal static void Write(Stream input, string destination, string expected) {
        CheckPath(destination);
        string dir = Path.GetDirectoryName(destination);
        Directory.CreateDirectory(dir);
        CheckPath(destination);
        string stage = Path.Combine(dir, Path.GetRandomFileName());
        bool owned = false;
        try {
            using (var output = new FileStream(stage, FileMode.CreateNew, FileAccess.Write, FileShare.None)) {
                owned = true;
                input.CopyTo(output);
                output.Flush(true);
            }
            using (var saved = File.OpenRead(stage)) Verify(saved, expected);
            CheckPath(destination);
            if (File.Exists(destination)) File.Replace(stage, destination, null);
            else File.Move(stage, destination);
            owned = false;
        } finally {
            if (owned) File.Delete(stage);
        }
    }
}
class Setup:Form{
 const string download="https://www.spotify.com/download/windows/";
 static bool Found(){return MusicLaunch.Find()!=null;}
 [STAThread]static void Main(string[] args){if(args.Length==1&&args[0]=="--check"){try{SafeInstall.Package(null);}catch{Environment.ExitCode=1;}return;}Application.EnableVisualStyles();Application.Run(new Setup());}
 Setup(){
 Text="Spotify Mini kurulumu";ClientSize=new Size(500,300);StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;Font=new Font("Segoe UI",10);
 Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 bool found=Found();
 Controls.Add(new Label{Text="Spotify Mini",Font=new Font("Segoe UI",18,FontStyle.Bold),Bounds=new Rectangle(22,15,450,42)});
 var status=new Label{Text=found?"Spotify masaüstü uygulaması bulundu.":"Spotify kurulumu için resmi indirme sayfası açılır. Spotify yüklenince widget kurulumu devam eder.",Bounds=new Rectangle(24,65,450,55)};Controls.Add(status);
 var guide=new LinkLabel{Text="Spotify masaüstü uygulamasını indir",Visible=!found,Bounds=new Rectangle(24,124,450,30)};
 guide.LinkClicked+=(o,e)=>{try{Process.Start(new ProcessStartInfo(download){UseShellExecute=true});}catch{MessageBox.Show(download);}};Controls.Add(guide);
 var desktop=new CheckBox{Text="Masaüstü kısayolu oluştur",Checked=true,Bounds=new Rectangle(24,159,400,28)};
 var start=new CheckBox{Text="Windows açıldığında widget’ı başlat",Bounds=new Rectangle(24,189,440,28)};
 Controls.Add(desktop);Controls.Add(start);
 var install=new Button{Text=found?"Spotify Mini’yi kur":"Spotify ve Spotify Mini’yi kur",Bounds=new Rectangle(175,242,299,38)};
 var skip=new Button{Text="Sadece widget",Visible=!found,Bounds=new Rectangle(20,242,145,38)};
 Controls.Add(skip);
 var stop=new System.Threading.CancellationTokenSource();
 FormClosed+=(o,e)=>stop.Cancel();
 Action setup=()=>{try{
 if(Process.GetProcessesByName("SpotifyMini").Length>0){MessageBox.Show("Önce açık Spotify Mini widget’ını kapat.");return;}
 string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","SpotifyMini");
 string exe=Path.Combine(dir,"SpotifyMini.exe");
 SafeInstall.Package(exe);
 dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
 foreach(var folder in new[]{Environment.SpecialFolder.Programs,Environment.SpecialFolder.DesktopDirectory,Environment.SpecialFolder.Startup}){
 bool boot=folder==Environment.SpecialFolder.Startup;
 if((boot&&!start.Checked)||(folder==Environment.SpecialFolder.DesktopDirectory&&!desktop.Checked))continue;
 string link=Path.Combine(Environment.GetFolderPath(folder),"Spotify Mini.lnk");
 dynamic l=shell.CreateShortcut(link);
 if(File.Exists(link)&&!String.Equals((string)l.TargetPath,exe,StringComparison.OrdinalIgnoreCase))continue;
 l.TargetPath=exe;l.Arguments=boot?"--background":"";l.WorkingDirectory=dir;l.IconLocation=exe+",0";l.Save();}
 MessageBox.Show("Spotify Mini kuruldu. Başlat menüsünden açabilirsin.");Close();
 }catch(Exception ex){MessageBox.Show(ex.Message);}};
 skip.Click+=(o,e)=>{if(!install.Enabled)stop.Cancel();setup();};
 install.Click+=async (o,e)=>{
    if(Found()){setup();return;}
    if(stop.IsCancellationRequested)stop=new System.Threading.CancellationTokenSource();install.Enabled=skip.Enabled=desktop.Enabled=start.Enabled=false;
    status.Text="Spotify kurulumunu tamamla. Bu pencereyi açık bırak.";
    skip.Enabled=true;
    try {
        Process.Start(new ProcessStartInfo(download){UseShellExecute=true});
        for(int i=0;i<180;i++){
            if(Found()){setup();return;}
            await System.Threading.Tasks.Task.Delay(1000,stop.Token);
        }
        status.Text="Kurulum doğrulanamadı. Tekrar deneyebilir veya sadece widget’ı kurabilirsin.";
    } catch(OperationCanceledException) {} catch(Exception) {
        status.Text="Spotify indirme sayfası açılamadı.";
    } finally {
        if(!IsDisposed) install.Enabled=skip.Enabled=desktop.Enabled=start.Enabled=true;
    }
 };
 Controls.Add(install);}
}
