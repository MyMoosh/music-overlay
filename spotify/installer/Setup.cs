using System;
using System.Windows.Forms;
using System.Drawing;
using System.IO;
using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;

[assembly: System.Reflection.AssemblyProduct("Spotify Overlay")]
internal static partial class SafeInstall {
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
                throw new InvalidDataException("Spotify Overlay bütünlük doğrulaması başarısız.");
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
 const string previousName="SpotifyMini";
 const string previousShortcut="Spotify Mini.lnk";
 static string PreviousDir {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs",previousName);}}
 static bool OwnsLegacyLink(string path){return OwnsLink(path,Path.Combine(PreviousDir,previousName+".exe"));}
 static bool OwnsLink(string path,string target){
 if(!File.Exists(path)||(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)return false;
 dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
 dynamic link=shell.CreateShortcut(path);
 return String.Equals((string)link.TargetPath,target,StringComparison.OrdinalIgnoreCase);
 }
 static void ImportAppearance(string dir){
 string source=Path.Combine(PreviousDir,"appearance.txt"),dest=Path.Combine(dir,"appearance.txt");
 if(File.Exists(dest)||!File.Exists(source))return;
 if((File.GetAttributes(PreviousDir)&FileAttributes.ReparsePoint)!=0||
 (File.GetAttributes(source)&FileAttributes.ReparsePoint)!=0||new FileInfo(source).Length>128)return;
 string[] v=File.ReadAllLines(source);
 int size,fade,theme;
 if(v.Length==3&&int.TryParse(v[0],out size)&&int.TryParse(v[1],out fade)&&int.TryParse(v[2],out theme))
 using(var w=new StreamWriter(new FileStream(dest,FileMode.CreateNew,FileAccess.Write))){
 w.WriteLine(size);w.WriteLine(fade);w.WriteLine(theme);}
 }
 [System.Runtime.InteropServices.DllImport("shell32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
 static extern void SHChangeNotify(int change,uint flags,string path,IntPtr unused);
 static string InstallIcon(string dir){
 using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream("WidgetIcon"))
 using(var sha=SHA256.Create()){
 var digest=BitConverter.ToString(sha.ComputeHash(input)).Replace("-","");
 var file=Path.Combine(dir,"SpotifyOverlay-"+digest.Substring(0,12)+".ico");
 input.Position=0;
 SafeInstall.Write(input,file,digest);
 return file;
 }}
 const string download="https://www.spotify.com/download/windows/";
 static bool Found(){return MusicLaunch.Find()!=null;}
 [STAThread]static void Main(string[] args){if(args.Length==1&&args[0]=="--check"){try{SafeInstall.Package(null);}catch{Environment.ExitCode=1;}return;}Application.EnableVisualStyles();Application.Run(new Setup());}
 static Color Ink(int rgb){return Color.FromArgb(unchecked((int)0xff000000)|rgb);}
 static Font Face(int px,bool bold=false){return new Font(bold?"Segoe UI Semibold":"Segoe UI",px,GraphicsUnit.Pixel);}
 Label Copy(string text,int x,int y,int w,int h,int size,int color,bool bold=false){
 var line=new Label{Text=text,UseMnemonic=false,Bounds=new Rectangle(x,y,w,h),Font=Face(size,bold),
 ForeColor=Ink(color),BackColor=Color.Transparent,TextAlign=ContentAlignment.MiddleLeft};
 Controls.Add(line);return line;}
 void StyleAction(Button b,bool primary){
 b.FlatStyle=FlatStyle.Flat;b.Font=Face(14,true);b.ForeColor=Color.White;b.UseVisualStyleBackColor=false;
 b.BackColor=Ink(primary?0x764bc2:0x302b44);b.FlatAppearance.BorderSize=0;
 b.FlatAppearance.MouseOverBackColor=Ink(primary?0x8659d5:0x403755);
 b.FlatAppearance.MouseDownBackColor=Ink(0x52328a);}
 protected override void OnPaint(PaintEventArgs e){
 base.OnPaint(e);
 var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
 using(var line=new Pen(Ink(0x383149)))g.DrawLine(line,390,28,390,389);
 using(var path=new System.Drawing.Drawing2D.GraphicsPath()){
 path.AddArc(24,72,36,36,180,90);path.AddArc(330,72,36,36,270,90);
 path.AddArc(330,194,36,36,0,90);path.AddArc(24,194,36,36,90,90);path.CloseFigure();
 using(var fill=new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(24,72,342,158),Ink(0x7548b8),Ink(0x342359),60f))
 using(var rim=new Pen(Ink(0x9873cf))){g.FillPath(fill,path);g.DrawPath(rim,path);}}
 if(Icon!=null)g.DrawIcon(Icon,new Rectangle(414,27,44,44));
 }
 void GuidePanel(){
 Copy("Kullanım kılavuzu",24,21,340,36,23,0xffffff,true);
 Copy("Oyun kilidi",41,84,170,38,21,0xffffff,true);
 Copy("Alt + K",258,82,100,40,26,0xffffff,true);
 Copy("Alt + K ile kilidi aç veya kapat. Kilitliyken tıklamalar doğrudan oyuna geçer.",41,127,308,46,14,0xffffff,true);
 Copy("Kilidi kaldırmak için bildirim alanındaki widget simgesine de tıklayabilirsin.",41,173,308,45,14,0xf1eaff);
 string[] labels={"Oynatma","Arama","Konum","Görünüm"};
 string[] hints={"Kontroller için fareyi üzerine getir.","Büyüteçle arama kutusuna geç.","Sürükle ve raptiyeyle sabitle.","Dişliden tema ve saydamlığı ayarla."};
 for(int i=0;i<labels.Length;i++){
 Copy(labels[i],25,246+37*i,83,32,14,0xd5baff,true);
 Copy(hints[i],109,246+37*i,264,32,14,0xe7e2f5);}
 }
 Setup(){
 Text="Spotify Overlay kurulumu";AutoScaleMode=AutoScaleMode.None;ClientSize=new Size(794,416);DoubleBuffered=true;BackColor=Ink(0x19162a);ForeColor=Color.White;StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;Font=Face(14);
 Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 bool found=Found();
 if(found)Copy("Kılavuza daha sonra Ayarlar → Kullanım kılavuzu menüsünden ulaşabilirsin.",414,126,350,52,14,0xd5baff);
 GuidePanel();Copy("Spotify Overlay",468,23,300,32,22,0xffffff,true);Copy("Kurulum",469,53,280,22,14,0xd5baff,true);
 var status=new Label{Text=found?"Spotify masaüstü uygulaması bulundu.":"Spotify kurulumu için resmi indirme sayfası açılır. Spotify yüklenince widget kurulumu devam eder.",Bounds=new Rectangle(414,91,354,found?30:65),ForeColor=Ink(0xebe7fa)};Controls.Add(status);
 var guide=new LinkLabel{Text="Spotify masaüstü uygulamasını indir",Visible=!found,Bounds=new Rectangle(414,158,356,30),LinkColor=Ink(0xd5baff),ActiveLinkColor=Color.White,VisitedLinkColor=Ink(0xd5baff)};
 guide.LinkClicked+=(o,e)=>{try{Process.Start(new ProcessStartInfo(download){UseShellExecute=true});}catch{MessageBox.Show(download);}};Controls.Add(guide);
 Copy("Kurulum seçenekleri",414,197,350,28,15,0xd5baff,true);
 var desktop=new CheckBox{Text="Masaüstü kısayolu oluştur",Checked=true,Bounds=new Rectangle(417,229,352,28)};
 var start=new CheckBox{Text="Windows açıldığında widget’ı başlat",Bounds=new Rectangle(417,260,352,28)};
 start.Checked=OwnsLegacyLink(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),previousShortcut));
 Controls.Add(desktop);Controls.Add(start);
 var install=new Button{Text=found?"Spotify Overlay’i kur":"Spotify ile birlikte kur",Bounds=new Rectangle(414,found?343:309,354,44)};
 var skip=new Button{Text="Sadece widget",Visible=!found,Bounds=new Rectangle(414,362,354,32)};
 StyleAction(install,true);StyleAction(skip,false);Controls.Add(skip);
 var stop=new System.Threading.CancellationTokenSource();
 FormClosed+=(o,e)=>stop.Cancel();
 Action setup=()=>{try{
 if(Process.GetProcessesByName(previousName).Length>0||Process.GetProcessesByName("SpotifyOverlay").Length>0){MessageBox.Show("Önce açık Spotify Overlay widget’ını kapat.");return;}
 string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","SpotifyOverlay");
 string exe=Path.Combine(dir,"SpotifyOverlay.exe");
 string iconPath=InstallIcon(dir);
 bool replacing=File.Exists(exe);
 SafeInstall.Package(exe);
 ImportAppearance(dir);
 SafeInstall.Cleanup(dir,PreviousDir,previousName,iconPath,replacing);
 dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
 foreach(var folder in new[]{Environment.SpecialFolder.Programs,Environment.SpecialFolder.DesktopDirectory,Environment.SpecialFolder.Startup}){
 bool boot=folder==Environment.SpecialFolder.Startup;
 string previous=Path.Combine(Environment.GetFolderPath(folder),previousShortcut);
 string link=Path.Combine(Environment.GetFolderPath(folder),"Spotify Overlay.lnk");
 if((boot&&!start.Checked)||(folder==Environment.SpecialFolder.DesktopDirectory&&!desktop.Checked)){
 if(OwnsLegacyLink(previous))File.Delete(previous);
 if(OwnsLink(link,exe))File.Delete(link);
 continue;}

 dynamic l=shell.CreateShortcut(link);
 if(File.Exists(link)&&!String.Equals((string)l.TargetPath,exe,StringComparison.OrdinalIgnoreCase))continue;
 l.TargetPath=exe;l.Arguments=boot?"--background":"";l.WorkingDirectory=dir;l.IconLocation=iconPath+",0";l.Save();if(OwnsLegacyLink(previous))File.Delete(previous);SHChangeNotify(0x2000,5,link,IntPtr.Zero);}
 MessageBox.Show("Spotify Overlay kuruldu. Başlat menüsünden açabilirsin.");Close();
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
