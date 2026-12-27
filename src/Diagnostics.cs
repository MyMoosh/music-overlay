using System;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using Windows.Media.Control;
using System.Text;

partial class Mini {
 Form diagnostics;
 static string TrackStatus(bool hasSession,bool hasTrack,bool bar,bool pending){
    if(pending)return "Son bilgi beklemede";
    if(!hasTrack)return "Bilgi alınamadı";
    if(bar)return "Oynatıcı çubuğundan";
    return hasSession?"Windows üzerinden":"Son kayıt";
 }
 static string ReportText(string header,string[] names,string[] values){
    var result=new StringBuilder(header);
    for(int i=0;i<names.Length;i++)result.AppendLine().Append(names[i]).Append(" — ").Append(values[i]);
    return result.ToString();
 }
 static string SystemInfo(){
    string build="?";
    try{build=Convert.ToString(Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion","CurrentBuildNumber","?"));}catch{}
    return "Windows "+build+"  ·  "+System.Globalization.CultureInfo.CurrentUICulture.Name;
 }
 void ShowDiagnostics(){
    if(game||IsDisposed)return;
    if(diagnostics!=null&&!diagnostics.IsDisposed){diagnostics.Activate();return;}
    var area=Screen.FromControl(this).WorkingArea;
    float scale;
    using(var g=CreateGraphics())scale=Math.Max(1f,g.DpiX/96f);
    var header=ApplicationName+" "+Current.ToString(3)+"  ·  "+SystemInfo()+"  ·  "+Math.Round(scale*100)+"%";
    scale=Math.Min(scale,Math.Min((area.Width-40)/480f,(area.Height-72)/478f));
    scale=Math.Max(.8f,scale);
    Func<int,int> px=n=>(int)Math.Round(n*scale);
    var f=new Form{Text="Bağlantı tanılama",Icon=Icon,AutoScaleMode=AutoScaleMode.None,
       FormBorderStyle=FormBorderStyle.FixedDialog,MinimizeBox=false,MaximizeBox=false,ShowInTaskbar=false,
       BackColor=A(255,0x201932),ForeColor=Color.White,TopMost=TopMost,StartPosition=FormStartPosition.Manual,
       ClientSize=new Size(px(480),px(478))};
    diagnostics=f;
    var normal=new Font("Segoe UI",px(14),GraphicsUnit.Pixel);
    var bold=new Font("Segoe UI Semibold",px(14),GraphicsUnit.Pixel);
    f.FormClosed+=(o,e)=>{diagnostics=null;normal.Dispose();bold.Dispose();};
    Func<string,int,int,int,int,Label> label=(text,x,y,w,h)=>{
       var l=new Label{Text=text,Bounds=new Rectangle(px(x),px(y),px(w),px(h)),Font=normal,
          TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false,ForeColor=A(255,0xe6ddff)};
       f.Controls.Add(l);return l;};
    label(header,18,8,448,32);
    string[] names={"Uygulama","Windows medya erişimi","Medya oturumu","Şarkı bilgisi","Albüm kapağı",
       SpotifyApp?"Spotify ses seviyesi":"YouTube ses seviyesi","Oynat / duraklat","Önceki / sonraki",HotkeyText(lockMods,lockKey)};
    var labels=new Label[names.Length];
    for(int i=0;i<names.Length;i++){
       int y=46+i*35;
       var left=label("   "+names[i],16,y,212,33);
       var right=labels[i]=label("…",228,y,236,33);
       left.BackColor=right.BackColor=A(255,i%2==0?0x382c53:0x302648);
       right.Font=bold;
    }
    var status=label("Bağlantı kontrol ediliyor…",18,364,444,60);
    Func<string,int,int,Button> button=(text,x,w)=>{
       var b=new Button{Text=text,Font=bold,FlatStyle=FlatStyle.Flat,BackColor=A(255,0x614297),
         Bounds=new Rectangle(px(x),px(425),px(w),px(37))};
       b.FlatAppearance.BorderSize=0;b.FlatAppearance.MouseOverBackColor=A(255,0x7856b6);
       f.Controls.Add(b);return b;};
    var reconnect=button("Yeniden bağlan",16,143);
    var copy=button("Tanılama raporunu kopyala",166,208);
    var close=button("Kapat",381,83);
    close.Click+=(o,e)=>f.Close();f.CancelButton=close;
    string report=null;
    bool sampling=false;
    DateTime messageUntil=DateTime.MinValue;
    Func<bool,Task> sample=async reset=>{
       if(sampling||f.IsDisposed||IsDisposed)return;
       sampling=true;
       try{
          if(reset){
             status.Text="Medya bağlantısı yenileniyor…";copy.Enabled=reconnect.Enabled=false;
             await RetryConnection();
             await Task.Delay(650);
          }
          if(f.IsDisposed||IsDisposed)return;
          bool found=Locate()!=IntPtr.Zero;
          bool installed=found||session!=null;
          if(!installed)try{installed=await Task.Run(()=>MusicLaunch.Find()!=null);}catch{}
          int level=await Task.Run(()=>ReadDiagnosticVolume());
          if(f.IsDisposed||IsDisposed)return;
          string play="Oturum yok",skip=play;
          if(session!=null)try{
             var c=session.GetPlaybackInfo().Controls;
             play=(c.IsPlayPauseToggleEnabled||c.IsPlayEnabled||c.IsPauseEnabled)?"Destekleniyor":"Kullanılamıyor";
             skip=(c.IsPreviousEnabled?"Var":"Yok")+" / "+(c.IsNextEnabled?"Var":"Yok");
          }catch{play=skip="Okunamadı";}
          else if(source=="PLAYER")play=skip="Yedek yol doğrulanmadı";
          string[] values={found?"Pencere bulundu":session!=null?"Oturum bulundu":installed?"Kurulu, pencere yok":"Algılanamadı",
             manager!=null?"Erişim var":connecting?"Bağlanıyor":"Erişim yok",
             session!=null?"Eşleşti":"Eşleşmedi",
             TrackStatus(session!=null,source.Length>0,source=="PLAYER",waiting!=null),
             cover==null?"Görsel yok":waiting!=null?"Son kayıt":"Görsel var",
             level>=0?"%"+level:"Okunamadı",play,skip,registered?"Kayıtlı":"Kullanımda veya kapalı"};
          for(int i=0;i<values.Length;i++){
             labels[i].Text=values[i];
             labels[i].ForeColor=A(255,values[i]=="Eşleşti"||values[i]=="Okunabiliyor"||values[i]=="Görsel var"||values[i]=="Erişim var"?0xa4ffe9:0xf5edff);}
          report=ReportText(header,names,values);
          if(DateTime.UtcNow>=messageUntil||reset)status.Text=session==null?"Oynatıcıda bir şarkı başlatıp bağlantıyı yenile. Rapor, şarkı adı veya hesap bilgisi içermez.":"Kontroller Windows’un bildirdiği desteği gösterir. Rapor, şarkı adı veya hesap bilgisi içermez.";
          copy.Enabled=true;
       }catch(Exception ex){LogMedia("diagnosis",ex);if(!f.IsDisposed){status.Text="Durum okunamadı. Yeniden bağlanmayı dene.";copy.Enabled=false;}}
       finally{sampling=false;if(!f.IsDisposed)reconnect.Enabled=true;}
    };
    copy.Enabled=false;
    copy.Click+=(o,e)=>{messageUntil=DateTime.UtcNow.AddSeconds(4);try{Clipboard.SetText(report);status.Text="Rapor panoya kopyalandı. Otomatik olarak gönderilmez.";}
       catch{status.Text="Pano meşgul. Tekrar dene.";}};
    reconnect.Click+=async(o,e)=>await sample(true);
    var timer=new Timer{Interval=3000};
    timer.Tick+=async(o,e)=>await sample(false);
    f.FormClosed+=(o,e)=>timer.Dispose();
    f.Shown+=async(o,e)=>{timer.Start();await sample(false);};
    var pos=FitPanel(area,Bounds,f.Width,f.Height);
    f.Location=new Point(Math.Max(area.Left,Math.Min(pos.X,area.Right-f.Width)),Math.Max(area.Top,Math.Min(pos.Y,area.Bottom-f.Height)));
    f.Show(this);
 }
}
