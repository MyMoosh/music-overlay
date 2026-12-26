using System;
using System.Windows.Forms;
using System.Drawing;
using System.IO;
using System.Diagnostics;
using System.Reflection;
class Setup:Form{
 const string video="https://youtube.com/shorts/m8-C2w8IstU?si=iKUHVoSqv5-iPaTj";
 static bool Found(){
 foreach(var key in new[]{Environment.SpecialFolder.DesktopDirectory,Environment.SpecialFolder.Programs,Environment.SpecialFolder.CommonDesktopDirectory,Environment.SpecialFolder.CommonPrograms})
 foreach(string part in new[]{"","Chrome Apps","Chrome Uygulamaları"})
 if(File.Exists(Path.Combine(Environment.GetFolderPath(key),part,"YouTube Music.lnk")))return true;
 return false;}
 [STAThread]static void Main(string[] args){if(args.Length==1&&args[0]=="--check"){Environment.ExitCode=Assembly.GetExecutingAssembly().GetManifestResourceStream("Mini")==null?1:0;return;}Application.EnableVisualStyles();Application.Run(new Setup());}
 Setup(){
 Text="Music Mini kurulumu";ClientSize=new Size(500,300);StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;Font=new Font("Segoe UI",10);
 Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 bool found=Found();
 Controls.Add(new Label{Text="Music Mini",Font=new Font("Segoe UI",18,FontStyle.Bold),Bounds=new Rectangle(22,15,450,42)});
 Controls.Add(new Label{Text=found?"YouTube Music kısayolu bulundu.":"Music Mini için YouTube Music’i Chrome üzerinden uygulama olarak yükle. Videoyu izledikten sonra buraya dönebilirsin.",Bounds=new Rectangle(24,65,450,55)});
 var guide=new LinkLabel{Text="▶  YouTube Music bilgisayara nasıl yüklenir?",Visible=!found,Bounds=new Rectangle(24,124,450,30)};
 guide.LinkClicked+=(o,e)=>{try{Process.Start(new ProcessStartInfo(video){UseShellExecute=true});}catch{MessageBox.Show(video);}};Controls.Add(guide);
 var desktop=new CheckBox{Text="Masaüstü kısayolu oluştur",Checked=true,Bounds=new Rectangle(24,159,400,28)};
 var start=new CheckBox{Text="Windows açıldığında widget’ı başlat",Bounds=new Rectangle(24,189,440,28)};
 Controls.Add(desktop);Controls.Add(start);
 var install=new Button{Text="Music Mini’yi kur",Bounds=new Rectangle(304,242,170,38)};
 install.Click+=(o,e)=>{try{
 if(!Found()&&MessageBox.Show("YouTube Music kısayolu bulunamadı. Yine de Music Mini kurulsun mu?",Text,MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
 if(Process.GetProcessesByName("MusicMini").Length>0){MessageBox.Show("Önce açık Music Mini widget’ını kapat.");return;}
 string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","MusicMini");Directory.CreateDirectory(dir);
 string exe=Path.Combine(dir,"MusicMini.exe");
 using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream("Mini"))using(var output=File.Create(exe))input.CopyTo(output);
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
