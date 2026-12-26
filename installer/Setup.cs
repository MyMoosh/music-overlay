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
                throw new InvalidDataException("Music Mini bütünlük doğrulaması başarısız.");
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
 const string video="https://youtube.com/shorts/m8-C2w8IstU?si=iKUHVoSqv5-iPaTj";
 static bool Found(){return MusicLaunch.Find()!=null;}
 [STAThread]static void Main(string[] args){if(args.Length==1&&args[0]=="--check"){try{SafeInstall.Package(null);}catch{Environment.ExitCode=1;}return;}Application.EnableVisualStyles();Application.Run(new Setup());}
 Setup(){
 Text="Music Mini kurulumu";ClientSize=new Size(500,300);StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;Font=new Font("Segoe UI",10);
 Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 bool found=Found();
 Controls.Add(new Label{Text="Music Mini",Font=new Font("Segoe UI",18,FontStyle.Bold),Bounds=new Rectangle(22,15,450,42)});
 Controls.Add(new Label{Text=found?"YouTube Music uygulaması bulundu.":"Music Mini için YouTube Music’i Chrome üzerinden uygulama olarak yükle. Videoyu izledikten sonra buraya dönebilirsin.",Bounds=new Rectangle(24,65,450,55)});
 var guide=new LinkLabel{Text="▶  YouTube Music bilgisayara nasıl yüklenir?",Visible=!found,Bounds=new Rectangle(24,124,450,30)};
 guide.LinkClicked+=(o,e)=>{try{Process.Start(new ProcessStartInfo(video){UseShellExecute=true});}catch{MessageBox.Show(video);}};Controls.Add(guide);
 var desktop=new CheckBox{Text="Masaüstü kısayolu oluştur",Checked=true,Bounds=new Rectangle(24,159,400,28)};
 var start=new CheckBox{Text="Windows açıldığında widget’ı başlat",Bounds=new Rectangle(24,189,440,28)};
 Controls.Add(desktop);Controls.Add(start);
 var install=new Button{Text="Music Mini’yi kur",Bounds=new Rectangle(304,242,170,38)};
 install.Click+=(o,e)=>{try{
 if(!Found()&&MessageBox.Show("YouTube Music uygulaması bulunamadı. Yine de Music Mini kurulsun mu?",Text,MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
 if(Process.GetProcessesByName("MusicMini").Length>0){MessageBox.Show("Önce açık Music Mini widget’ını kapat.");return;}
 string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","MusicMini");
 string exe=Path.Combine(dir,"MusicMini.exe");
 SafeInstall.Package(exe);
 dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
 foreach(var folder in new[]{Environment.SpecialFolder.Programs,Environment.SpecialFolder.DesktopDirectory,Environment.SpecialFolder.Startup}){
 bool boot=folder==Environment.SpecialFolder.Startup;
 if((boot&&!start.Checked)||(folder==Environment.SpecialFolder.DesktopDirectory&&!desktop.Checked))continue;
 string link=Path.Combine(Environment.GetFolderPath(folder),"YouTube Music Mini.lnk");
 dynamic l=shell.CreateShortcut(link);
 if(File.Exists(link)&&!String.Equals((string)l.TargetPath,exe,StringComparison.OrdinalIgnoreCase))continue;
 l.TargetPath=exe;l.Arguments=boot?"--background":"";l.WorkingDirectory=dir;l.IconLocation=exe+",0";l.Save();}
 MessageBox.Show("Music Mini kuruldu. Başlat menüsünden açabilirsin.");Close();
 }catch(Exception ex){MessageBox.Show(ex.Message);}};
 Controls.Add(install);}
}
