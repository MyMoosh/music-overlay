using System.Windows.Automation;
using System.Runtime.InteropServices;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Diagnostics;
using System.IO;
using Windows.Media.Control;
using S=Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
[assembly: System.Reflection.AssemblyProduct("YouTube Music Overlay")]
partial class Mini:Form{
 const bool SpotifyApp=false;
 const string ApplicationName="YouTubeMusicOverlay";
 static System.Threading.Tasks.Task<T> RunOp<T>(Windows.Foundation.IAsyncOperation<T> op){
 var t=new System.Threading.Tasks.TaskCompletionSource<T>();
 op.Completed=(x,y)=>{try{t.SetResult(x.GetResults());}catch(Exception ex){t.TrySetException(ex);}};
 return t.Task;}
 GlobalSystemMediaTransportControlsSessionManager manager;
 S session;
 string title="YouTube Music", artist="Açmak için oynat'a bas", source="";
 bool playing;
 Image cover;
 int revision;
 Point drag;

 [DllImport("user32.dll")]static extern bool SetProcessDPIAware();
 [STAThread] static void Main(string[] args){
 SetProcessDPIAware();
 if(args.Length>0&&args[0]=="--apply-update"){ApplyUpdate(args);return;}
 bool first, silent=Array.IndexOf(args,"--background")>=0;
 using(var signal=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,"Local\\YouTubeMusicOverlay.OpenMusic.26"))
 using(var m=new System.Threading.Mutex(true,"Local\\YouTubeMusicOverlay.Widget.1",out first)){
 if(!first){if(!silent)signal.Set();return;}
 if(Array.IndexOf(args,"--skip-update")<0&&StartUpdate(silent))return;
 Application.EnableVisualStyles();
 using(var ui=new Mini()){
 System.Threading.RegisteredWaitHandle listener=null;
 ui.Shown+=(o,e)=>{
 listener=System.Threading.ThreadPool.RegisterWaitForSingleObject(signal,(state,timedOut)=>ui.Post(ui.ShowWidget),null,-1,false);
 if(!silent){ui.ShowWidget();ui.Post(()=>ui.OpenMusic(true,false,true));}ui.LoadInitialTrack();ui.ScheduleUpdates(silent);ui.Post(()=>UpdateReady(args));};
 try{Application.Run(ui);}finally{if(listener!=null)listener.Unregister(null);}
 }}}
 Mini(){
 SetStyle(ControlStyles.Selectable,false);
 Text="YouTube Music Overlay";FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;DoubleBuffered=true;StartPosition=FormStartPosition.Manual;
 BackColor=Color.FromArgb(27,26,33);TopMost=true;ClientSize=new Size(198,48);
 LoadPrefs();home=CenterHome();Location=home;FormClosing+=(o,e)=>ClosePanel(false);
 clock.Tick+=(o,e)=>{if(!scrub){UpdateTime();RenderGlass();}};FormClosed+=(o,e)=>{DisconnectMedia();clock.Dispose();DropLayer();if(cover!=null)cover.Dispose();};Expand(false);
 var menu=new ContextMenuStrip();menu.Items.Add("Müzik penceresini aç / gizle",null,(o,e)=>OpenMusic());
 var pin=new ToolStripMenuItem("Her zaman üstte"){CheckOnClick=true,Checked=true};pin.CheckedChanged+=(o,e)=>TopMost=pin.Checked;menu.Items.Add(pin);
 menu.Items.Add("Widget'ı kapat",null,(o,e)=>Close());ContextMenuStrip=menu; menu.Items.Insert(1,new ToolStripMenuItem("Görev çubuğuna geri getir",null,(o,e)=>{ClosePanel(false);var h=Locate();if(h!=IntPtr.Zero&&!IsWindowVisible(h))ShowWindow(h,7);}));
 menu.Items.Insert(0,fixItem);fixItem.Checked=fixedPlace;fixItem.Click+=(o,e)=>TogglePlace();
 menu.Items.Insert(1,gameItem);gameItem.Click+=(o,e)=>ToggleGame();
 menu.Items.Insert(2,Preferences());menu.Items.Insert(3,new ToolStripSeparator());
 StyleMenu(menu);
 Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);rescue.Icon=Icon;rescue.Text="YouTube Music Overlay • Oyun kilidini kaldır";
 rescue.MouseClick+=(o,e)=>{if(game)ToggleGame();};
 FormClosed+=(o,e)=>{keysReady=false;if(registered)UnregisterHotKey(Handle,73);keyCheck.Dispose();rescue.Dispose();};
 buttonCheck.Tick+=(o,e)=>{CheckButton();if(++trackTicks>=8){trackTicks=0;CheckTrack();}};
 FormClosed+=(o,e)=>buttonCheck.Dispose();
 Shown+=async(o,e)=>{keysReady=true;BindKeys();CheckButton();buttonCheck.Start();

 RenderGlass();await ConnectMedia();};
 }
 void Post(Action a){try{BeginInvoke(a);}catch{}}
 sealed class BarTrack {
 public string Title,Artist;
 public bool Playing,Invoked;
 public double Position,Length;
 }
 static bool IsPlayLabel(string name){
 return Array.IndexOf(new[]{"Play","Oynat","Çal","Wiedergabe","Abspielen","Reproducir","Lire","Lecture","Riproduci","Reproduzir"},name)>=0;}
 static bool IsPauseLabel(string name){
 return Array.IndexOf(new[]{"Pause","Duraklat","Pausar","Pausa","Metti in pausa"},name)>=0;}
 int trackTicks,missingTicks,coverChecks;
 bool checkingTrack;
 static bool IsMissing(int failures){return failures>=3;}
 void MissingTrack(int version){
 if(IsDisposed||version!=revision||waiting!=null)return;
 if(!IsMissing(++missingTicks))return;
 missingTicks=0;
 if(source.Length>0){
 ++revision;
 if(cover!=null){cover.Dispose();cover=null;}
 title="YouTube Music";artist="Bağlantı bekleniyor";source="";Text="YouTube Music Overlay";
 playing=false;clock.Stop();duration=elapsed=0;canSeek=false;RenderGlass();}
 if(manager!=null)SelectMusic();
 }
 async void CheckTrack(){
 if(checkingTrack||IsDisposed||waiting!=null||sending||controlling||barBusy)return;
 if(expanded&&!adjusting&&!busy&&!ratingBusy)RefreshPlayerVolume(false);
 checkingTrack=true;
 int version=revision;
 try{
 var target=session;
 if(target==null){
 if(manager!=null&&Locate()!=IntPtr.Zero){
 foreach(var candidate in manager.GetSessions()){
 if(MatchesApp(candidate.SourceAppUserModelId,false)){SelectMusic();return;}
 }}
 if(!await ReadPausedBar(false))MissingTrack(version);
 return;
 }
 var data=await RunOp(target.TryGetMediaPropertiesAsync());
 if(IsDisposed||target!=session||version!=revision)return;
 if(data==null||String.IsNullOrWhiteSpace(data.Title)){
 if(!await ReadPausedBar(false,false,true))MissingTrack(version);
 return;
 }
 missingTicks=0;
 if(NeedsRefresh(source,title,artist,data.Title,data.Artist)){
 RefreshSong();Playback();
 }else{
 var state=target.GetPlaybackInfo().PlaybackStatus;
 if(playing!=(state==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing))Playback();
 if(cover==null&&data.Thumbnail!=null&&++coverChecks>=3){coverChecks=0;await TryCover(data,version);}
 }
 }catch(Exception ex){if(!IsDisposed){LogMedia("track-check",ex);MissingTrack(version);}}
 finally{checkingTrack=false;}
 }
 static bool NeedsRefresh(string origin,string oldTitle,string oldArtist,string newTitle,string newArtist){
 return origin=="PLAYER"||oldTitle!=newTitle||oldArtist!=newArtist;}
 static bool PlayerScope(string css){
 var words=" "+(css??"")+" ";
 return words.Contains(" ytmusic-player-bar ")||words.Contains(" ytmusic-player-controls ");}
 static bool TitleClass(string css){
 var words=" "+(css??"")+" ";
 return words.Contains(" title ")&&PlayerScope(css);}
 static AutomationElement PlayerTitle(AutomationElement root){
 var label=root.FindFirst(TreeScope.Descendants,new OrCondition(
 new PropertyCondition(AutomationElement.ClassNameProperty,"title style-scope ytmusic-player-bar"),
 new PropertyCondition(AutomationElement.ClassNameProperty,"title style-scope ytmusic-player-controls")));
 if(label!=null&&!String.IsNullOrWhiteSpace(label.Current.Name))return label;
 var cache=new CacheRequest();
 cache.Add(AutomationElement.ClassNameProperty);
 using(cache.Activate()){
 var text=new OrCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Text),
 new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Hyperlink));
 foreach(AutomationElement item in root.FindAll(TreeScope.Descendants,text))
 if(TitleClass(item.Cached.ClassName)&&!String.IsNullOrWhiteSpace(item.Current.Name))return item;
 }
 return null;}
 static BarTrack ReadPlayer(IntPtr h,bool resume,bool pause){
 try{
 uint pid;GetWindowThreadProcessId(h,out pid);
 using(var app=Process.GetProcessById((int)pid))
 if(!String.Equals(app.ProcessName,"chrome",StringComparison.OrdinalIgnoreCase))return null;
 var root=AutomationElement.FromHandle(h);
 var label=resume?null:PlayerTitle(root);
 if(!resume&&label==null)return null;
 var track=new BarTrack{Title=label==null?"":label.Current.Name,Artist=""};
 if(label!=null)try{
 var sibling=TreeWalker.ControlViewWalker.GetNextSibling(label);
 if(sibling!=null&&(sibling.Current.ControlType==ControlType.Text||(sibling.Current.ClassName??"").Contains("byline ")))
 track.Artist=(sibling.Current.Name??"").Split(new[]{" • "," · "},StringSplitOptions.None)[0].Trim();
 }catch{}
 if(!resume)try{
 var progress=root.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.AutomationIdProperty,"progress-bar"));
 object pattern;
 if(progress!=null&&(progress.Current.ClassName??"").Contains("ytmusic-player-")&&progress.TryGetCurrentPattern(RangeValuePattern.Pattern,out pattern)){
 var range=((RangeValuePattern)pattern).Current;
 if(range.Maximum>0&&range.Maximum<=86400&&range.Value>=0&&range.Value<=range.Maximum){
 track.Position=range.Value;track.Length=range.Maximum;}
 }
 }catch{}
 var group=root.FindFirst(TreeScope.Descendants,new OrCondition(
 new PropertyCondition(AutomationElement.AutomationIdProperty,"play-pause-button-mweb"),
 new PropertyCondition(AutomationElement.AutomationIdProperty,"play-pause-button"),
 new PropertyCondition(AutomationElement.ClassNameProperty,"play-pause-button style-scope ytmusic-player-bar"),
 new PropertyCondition(AutomationElement.ClassNameProperty,"play-pause-button style-scope ytmusic-player-controls")));
 if(group==null||(resume&&!PlayerScope(group.Current.ClassName)))return track;
 var button=group.Current.ControlType==ControlType.Button?group:group.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button));
 if(button==null)return track;
 string name=button.Current.Name;
 track.Playing=IsPauseLabel(name);
 object action;
 if(resume&&(pause?track.Playing:IsPlayLabel(name))&&button.Current.IsEnabled&&button.TryGetCurrentPattern(InvokePattern.Pattern,out action)){
 ((InvokePattern)action).Invoke();track.Invoked=true;}
 return track;
 }catch{return null;}}
 async System.Threading.Tasks.Task<bool> ReadPausedBar(bool resume,bool pause=false,bool emptySession=false){
 int before=revision;var original=session;
 var h=Locate();if(h==IntPtr.Zero)return false;
 var data=await System.Threading.Tasks.Task.Run(()=>ReadPlayer(h,resume,pause));
 if(data==null||IsDisposed)return false;
 if(resume){
 if(data.Invoked){playing=!pause;RenderGlass();await System.Threading.Tasks.Task.Delay(350);
 if(!IsDisposed&&session==null)await ReadPausedBar(false);}
 return data.Invoked||data.Playing;}
 if(String.IsNullOrWhiteSpace(data.Title))return false;
 if((session==null||(emptySession&&original==session))&&before==revision&&Locate()==h){
 missingTicks=0;
 if(source=="PLAYER"&&title==data.Title&&artist==data.Artist&&playing==data.Playing){
 if(data.Length>0){duration=data.Length;elapsed=data.Position;if(expanded)RenderGlass();}
 if(cover==null&&++coverChecks>=4){coverChecks=0;await MatchingCover(before);}
 return true;}
 int barRevision=++revision;
 missingTicks=coverChecks=0;
 if(cover!=null&&(title!=data.Title||artist!=data.Artist)){cover.Dispose();cover=null;}
 title=data.Title;artist=data.Artist;source="PLAYER";Text=title+" / "+artist;RatingChanged();
 playing=data.Playing;duration=data.Length;elapsed=data.Position;canSeek=false;RenderGlass();
 if(cover==null)FindBarCover(barRevision);}
 return true;}
 bool controlling;
 Point CenterHome(){
 var b=Screen.PrimaryScreen.Bounds;
 return new Point(b.Left+(b.Width-Scaled(198))/2,b.Top+(b.Height-Scaled(48))/2);}
 void ShowWidget(){
 if(IsDisposed||!IsHandleCreated)return;
 home=CenterHome();Expand(false);
 if(!Visible)Show();
 // Raise the widget without activating the player or taking keyboard focus.
 SetWindowPos(Handle,TopMost?new IntPtr(-1):IntPtr.Zero,0,0,0,0,0x13);
 }
 async void LoadInitialTrack(){
 foreach(int ms in new[]{0,250,500,900,1500,2200,3000,4000}){
 await System.Threading.Tasks.Task.Delay(ms);
 if(IsDisposed||source.Length>0)return;
 if(manager!=null)SelectMusic();
 if(session==null&&await ReadPausedBar(false))return;
 }}
 async System.Threading.Tasks.Task ControlTrack(){
 if(controlling)return;
 controlling=true;
 bool pause=playing;
 try{
 for(int attempt=0;attempt<24&&!IsDisposed&&!game;attempt++){
 var target=session;
 if(target!=null){
 try{
 var info=target.GetPlaybackInfo();
 bool active=info.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
 if(pause!=active){Playback();return;}
 bool ok;
 if(pause&&info.Controls.IsPauseEnabled)ok=await RunOp(target.TryPauseAsync());
 else if(!pause&&info.Controls.IsPlayEnabled)ok=await RunOp(target.TryPlayAsync());
 else if(info.Controls.IsPlayPauseToggleEnabled)ok=await RunOp(target.TryTogglePlayPauseAsync());
 else ok=false;
 if(ok){if(!IsDisposed)Playback();return;}
 }catch{}
 }
 if((target==null||session==target)&&await ReadPausedBar(true,pause))return;
 if(pause)return;
 if(attempt==0&&Locate()==IntPtr.Zero&&!busy)OpenMusic(true);
 await System.Threading.Tasks.Task.Delay(300);
 if(!IsDisposed&&manager!=null&&session==null)SelectMusic();
 }
 }finally{controlling=false;}}
 void Info(S s,MediaPropertiesChangedEventArgs a){Post(RefreshSong);}
 void State(S s,PlaybackInfoChangedEventArgs a){Post(()=>{Playback();if(source.Length==0||source=="PLAYER")RefreshSong();});}
 void Playback(){if(session==null&&source.Length>0)return;try{playing=session!=null&&session.GetPlaybackInfo().PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;clock.Enabled=expanded&&playing;if(expanded&&!scrub)UpdateTime();RenderGlass();}catch{}}
 System.Threading.Tasks.TaskCompletionSource<S> waiting;
 async void HoldTrack(){
 if(waiting!=null)return;
 var gate=new System.Threading.Tasks.TaskCompletionSource<S>();waiting=gate;
 canSeek=false;
 await System.Threading.Tasks.Task.Delay(4000);
 if(IsDisposed||waiting!=gate)return;
 SelectMusic();
 if(waiting!=gate)return;
 waiting=null;gate.TrySetResult(null);
 if(session==null&&await ReadPausedBar(false))return;
 if(IsDisposed)return;
 if(session!=null)return;
 if(cover!=null){cover.Dispose();cover=null;}
 title="YouTube Music";artist="Açmak için oynat’a bas";source="";Text="YouTube Music Overlay";
 playing=false;clock.Stop();duration=elapsed=0;RenderGlass();}
 void ResumeTrack(){
 var gate=waiting;waiting=null;if(gate!=null)gate.TrySetResult(session);}
 async void RefreshSong(){
 int i=++revision;
 if(session==null){if(source.Length>0&&source!="PLAYER")HoldTrack();else if(source=="PLAYER"&&cover==null)FindBarCover(i);return;}
 ResumeTrack();
 try{var data=await ReadMetadata(i);if(i!=revision||IsDisposed)return;
 if(data==null||string.IsNullOrWhiteSpace(data.Title))return;
 source=session.SourceAppUserModelId.ToLowerInvariant().Contains("cinhimb")?"YOUTUBE MUSIC":"CHROME";
 missingTicks=coverChecks=0;
 bool changed=title!=data.Title||artist!=data.Artist;
 if(cover!=null&&changed){cover.Dispose();cover=null;}
 title=data.Title;artist=data.Artist;Text=title+" / "+artist;
 if(expanded&&!scrub)UpdateTime();
 if(changed||ratedSong!=title||ratedArtist!=artist)RatingChanged();
 if(IsHandleCreated&&Visible)DrawGlass();else RenderGlass();
 if(!changed&&cover!=null)return;
 for(int attempt=0;attempt<5;attempt++){
 if(attempt>0){
 await System.Threading.Tasks.Task.Delay(CoverDelay(attempt));
 if(i!=revision||IsDisposed||session==null)return;
 try{data=await RunOp(session.TryGetMediaPropertiesAsync());}catch{continue;}
 if(i!=revision||IsDisposed||data==null||data.Title!=title||data.Artist!=artist)return;}
 if(await TryCover(data,i)||i!=revision||IsDisposed)return;
 if((attempt==1||attempt==4)&&await MatchingCover(i))return;
 }
 }catch{}}
 static int CoverDelay(int attempt){return attempt==1?100:attempt==2?220:attempt==3?450:900;}
 async void FindBarCover(int i){
 for(int attempt=0;attempt<5;attempt++){
 if(attempt>0)await System.Threading.Tasks.Task.Delay(CoverDelay(attempt));
 if(i!=revision||IsDisposed||source!="PLAYER"||await MatchingCover(i))return;
 }}
 static bool SameTrack(string t,string a,string otherTitle,string otherArtist){
 return !String.IsNullOrWhiteSpace(t)&&!String.IsNullOrWhiteSpace(a)
 &&String.Equals(t.Trim(),(otherTitle??"").Trim(),StringComparison.OrdinalIgnoreCase)
 &&String.Equals(a.Trim(),(otherArtist??"").Trim(),StringComparison.OrdinalIgnoreCase);}
 // Borrow artwork only. Never redirect playback commands to another session.
 async System.Threading.Tasks.Task<bool> MatchingCover(int i){
 if(manager==null||IsDisposed||i!=revision)return false;
 try{foreach(var candidate in manager.GetSessions()){
 if(i!=revision||IsDisposed)return false;
 if(candidate==session)continue;
 try{
 var metadata=await RunOp(candidate.TryGetMediaPropertiesAsync());
 if(i!=revision||IsDisposed)return false;
 if(metadata!=null&&SameTrack(title,artist,metadata.Title,metadata.Artist)&&await TryCover(metadata,i))return true;
 }catch{}
 }}catch{}return false;}
 bool ApplyCover(Bitmap candidate){
 if(ChromeBadge(candidate)){candidate.Dispose();return false;}
 var old=cover;cover=candidate;if(old!=null)old.Dispose();return true;}
 static bool ChromeBadge(Bitmap b){
 // Match the blue disc surrounded by red, yellow and green sectors at several icon sizes.
 foreach(int radius in new[]{47,42,37,32,27,22,17,12,8}){
 int blue=0,red=0,yellow=0,green=0;
 for(int dy=-2;dy<=2;dy++)for(int dx=-2;dx<=2;dx++){
 int x=48+dx*radius/12,y=48+dy*radius/12;
 var c=b.GetPixel(x,y);
 if(c.B>135&&c.B>c.R+45&&c.B>c.G+25)blue++;
 c=b.GetPixel(x,y-radius*7/10);
 if(c.R>145&&c.R>c.G+55&&c.R>c.B+50)red++;
 c=b.GetPixel(x+radius*6/10,y+radius*3/10);
 if(c.R>150&&c.G>100&&c.B+65<c.G&&c.R>c.B+90)yellow++;
 c=b.GetPixel(x-radius*6/10,y+radius*3/10);
 if(c.G>85&&c.G>c.R+24&&c.G>c.B+12)green++;
 }
 if(blue>=18&&red>=14&&yellow>=14&&green>=14)return true;
 }
 return false;}
 IntPtr panel;
 bool busy;
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string c,string t);
 [DllImport("user32.dll")]static extern bool ShowWindow(IntPtr h,int mode);
 [DllImport("user32.dll")]static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr z,int x,int y,int w,int height,int flags);
 [DllImport("user32.dll")]static extern bool GetWindowPlacement(IntPtr h,ref Placement p);
 [DllImport("user32.dll")]static extern bool SetWindowPlacement(IntPtr h,ref Placement p);
 [StructLayout(LayoutKind.Sequential)]struct Placement{public int length,flags,show;public Point min,max;public Rectangle rect;}
 Placement saved;
 uint panelPid;
 IntPtr Locate(){uint id;if(panel!=IntPtr.Zero&&GetWindowThreadProcessId(panel,out id)!=0&&id==panelPid)return panel;return FindWindow("Chrome_WidgetWin_1","YouTube Music");}
 sealed class MusicOwner:IWin32Window{public IntPtr Handle{get;private set;}public MusicOwner(IntPtr value){Handle=value;}}
 [StructLayout(LayoutKind.Sequential)]struct BoundsData{public int l,t,r,b;}
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out BoundsData rect);
 [DllImport("user32.dll")]static extern bool PhysicalToLogicalPointForPerMonitorDPI(IntPtr h,ref Point p);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
 delegate void EventProc(IntPtr hook,uint ev,IntPtr h,int obj,int child,uint tid,uint time);
 [DllImport("user32.dll")]static extern IntPtr SetWinEventHook(uint first,uint last,IntPtr dll,EventProc proc,uint pid,uint tid,uint flags);
 [DllImport("user32.dll")]static extern bool UnhookWinEvent(IntPtr hook);
 const int WS_EX_NOACTIVATE=0x08000000,WM_MOUSEACTIVATE=0x21,MA_NOACTIVATE=3;
 class DownButton:Form{
 protected override CreateParams CreateParams{get{var cp=base.CreateParams;cp.ExStyle|=WS_EX_NOACTIVATE;return cp;}}
 protected override void WndProc(ref Message m){
 if(m.Msg==WM_MOUSEACTIVATE){m.Result=new IntPtr(MA_NOACTIVATE);return;}
 base.WndProc(ref m);}
 public DownButton(){SetStyle(ControlStyles.Selectable,false);Text="YouTube Music Overlay - Küçült";ShowInTaskbar=false;FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;TopMost=true;DoubleBuffered=true;BackColor=Color.FromArgb(33,33,35);Cursor=Cursors.Hand;}
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);BackColor=Color.FromArgb(76,57,65);}
 protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);BackColor=Color.FromArgb(33,33,35);}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;int x=Width/2,y=Height/2;using(var p=new Pen(Color.WhiteSmoke,1.6f)){g.DrawLines(p,new[]{new Point(x-6,y-4),new Point(x,y+2),new Point(x+6,y-4)});g.DrawLine(p,x-7,y+6,x+7,y+6);}}
 }
 DownButton down;
 [DllImport("user32.dll")]static extern uint GetDpiForWindow(IntPtr hwnd);
 [DllImport("user32.dll")]static extern bool IsZoomed(IntPtr hwnd);
 [DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(IntPtr hwnd,int attribute,out BoundsData value,int size);
 readonly Timer buttonCheck=new Timer{Interval=500};
 IntPtr buttonWindow;
 uint buttonPid;
 IntPtr watch;
 EventProc callback;
 void RemoveButton(){
 buttonWindow=IntPtr.Zero;
 if(watch!=IntPtr.Zero){UnhookWinEvent(watch);watch=IntPtr.Zero;}
 if(down!=null){down.Dispose();down=null;}}
 void CheckButton(){
 if(IsDisposed||Disposing)return;
 if(buttonWindow!=IntPtr.Zero){PositionButton();return;}
 var h=Locate();
 if(h!=IntPtr.Zero&&IsWindowVisible(h)&&!IsIconic(h))InstallButton();
 }
 void PositionButton(){
 if(down==null||down.IsDisposed)return;
 if(ratingBusy){if(down.Visible)down.Hide();return;}
 IntPtr h=buttonWindow;
 uint pid;
 if(h==IntPtr.Zero||GetWindowThreadProcessId(h,out pid)==0||pid!=buttonPid){RemoveButton();return;}
 if(!IsWindowVisible(h)||IsIconic(h)){down.Hide();return;}
 BoundsData rect;
 if(DwmGetWindowAttribute(h,9,out rect,Marshal.SizeOf(typeof(BoundsData)))!=0&&!GetWindowRect(h,out rect)){down.Hide();return;}
 if(IsZoomed(h)){
 var work=Screen.FromHandle(h).WorkingArea;
 rect.r=Math.Min(rect.r,work.Right);rect.t=Math.Max(rect.t,work.Top);}
 double scale=Math.Max(96u,GetDpiForWindow(h))/96.0;
 int width=(int)Math.Ceiling(47*scale),height=(int)Math.Ceiling(34*scale);
 var bounds=new Rectangle(rect.r-width,rect.t,width,height);
 if(down.Bounds!=bounds)down.Bounds=bounds;
 bool top=(GetWindowLong(h,-20)&8)!=0;
 if(down.TopMost!=top)down.TopMost=top;
 if(!down.Visible)down.Show(new MusicOwner(h));
 }
 void InstallButton(){
 var target=Locate();
 if(target==IntPtr.Zero)return;
 if(buttonWindow==target&&down!=null&&!down.IsDisposed){PositionButton();return;}
 RemoveButton();
 uint pid;uint thread=GetWindowThreadProcessId(target,out pid);
 if(thread==0)return;
 try{using(var p=Process.GetProcessById((int)pid))
 if(!String.Equals(p.ProcessName,"chrome",StringComparison.OrdinalIgnoreCase))return;}catch{return;}
 buttonWindow=target;buttonPid=pid;
 down=new DownButton();
 down.MouseUp+=(o,e)=>{
 if(e.Button!=MouseButtons.Left||down==null||!down.ClientRectangle.Contains(e.Location))return;
 uint current;
 if(GetWindowThreadProcessId(target,out current)==0||current!=pid){RemoveButton();return;}
 if(panel==target)ClosePanel(true);
 else{down.Hide();ShowWindow(target,6);}
 };
 callback=(hook,ev,h,obj,child,tid,time)=>{if(hook!=watch||h!=buttonWindow||obj!=0||child!=0)return;
 if(ev==0x8001){if(panel==h){markedPanel=gameBehind=IntPtr.Zero;panel=IntPtr.Zero;}RemoveButton();}
 else if(ev==0x8002||ev==0x8003||ev==0x800B)PositionButton();};
 watch=SetWinEventHook(0x8001,0x800B,IntPtr.Zero,callback,pid,thread,0);
 PositionButton();}
 static Rectangle FitPanel(Rectangle area,Rectangle widget,int width,int height){
 var b=Rectangle.Inflate(area,-8,-8);
 int w=Math.Min(b.Width,width),h=Math.Min(b.Height,height);
 int x=Math.Max(b.Left,Math.Min(widget.Left+widget.Width/2-w/2,b.Right-w));
 int below=b.Bottom-widget.Bottom-8,above=widget.Top-b.Top-8;
 int y;
 if(Math.Max(above,below)>=Math.Min(510,h)){
 h=Math.Min(h,Math.Max(above,below));
 y=below>=above?widget.Bottom+8:widget.Top-8-h;
 }else{
 int left=widget.Left-b.Left-8,right=b.Right-widget.Right-8;
 if(Math.Max(left,right)>=Math.Min(w,650)){
 w=Math.Min(w,Math.Max(left,right));x=right>=left?widget.Right+8:widget.Left-8-w;
 }else if(Math.Max(left,right)>=48){
 x=right>=left?Math.Min(b.Right-w,widget.Right+8):Math.Max(b.Left,widget.Left-8-w);}
 y=Math.Max(b.Top,Math.Min(widget.Top+widget.Height/2-h/2,b.Bottom-h));
 }
 return new Rectangle(x,y,w,h);}
 [ComImport,Guid("602D4995-B13A-429B-A66E-1935E44F4317"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface ITaskbarList2{
 void HrInit();
 void AddTab(IntPtr h);
 void DeleteTab(IntPtr h);
 void ActivateTab(IntPtr h);
 void SetActiveAlt(IntPtr h);
 void MarkFullscreenWindow(IntPtr h,[MarshalAs(UnmanagedType.Bool)]bool full);}
 [DllImport("user32.dll")]static extern IntPtr GetShellWindow();
 [DllImport("user32.dll")]static extern IntPtr GetDesktopWindow();
 [DllImport("user32.dll")]static extern bool GetClientRect(IntPtr h,out BoundsData r);
 [DllImport("user32.dll")]static extern bool ClientToScreen(IntPtr h,ref Point p);
 IntPtr gameBehind,markedPanel;
 static bool CoversDisplay(Rectangle bounds,Point origin,int w,int h){
 return Math.Abs(origin.X-bounds.Left)<=3&&Math.Abs(origin.Y-bounds.Top)<=3&&Math.Abs(w-bounds.Width)<=4&&Math.Abs(h-bounds.Height)<=4;}
 bool FullscreenBehind(IntPtr h){
 if(h==IntPtr.Zero||h==Handle||h==panel||h==GetShellWindow()||h==GetDesktopWindow()||!IsWindowVisible(h)||IsIconic(h))return false;
 BoundsData rect;Point origin=Point.Empty;
 if(!GetClientRect(h,out rect)||!ClientToScreen(h,ref origin))return false;
 var screen=Screen.FromControl(this);
 return Screen.FromHandle(h).DeviceName==screen.DeviceName&&CoversDisplay(screen.Bounds,origin,rect.r,rect.b);}
 static bool MarkMusic(IntPtr h,bool full){
 ITaskbarList2 shell=null;
 try{shell=(ITaskbarList2)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("56FDF344-FD6D-11d0-958A-006097C9A090")));
 shell.HrInit();shell.MarkFullscreenWindow(h,full);return true;}
 catch(Exception){return false;}
 finally{if(shell!=null)Marshal.ReleaseComObject(shell);}}
 void ResetMusicMark(){
 if(markedPanel!=IntPtr.Zero){MarkMusic(markedPanel,false);markedPanel=IntPtr.Zero;}
 gameBehind=IntPtr.Zero;}
 void ClosePanel(bool hide){
 var previousGame=gameBehind;
 bool restore=hide&&GetForegroundWindow()==panel&&FullscreenBehind(previousGame);

 RemoveButton();
 if(panel!=IntPtr.Zero&&panel==Locate()){
 SetWindowPos(panel,new IntPtr(-2),0,0,0,0,19);
 if(hide){ShowWindow(panel,0);ResetMusicMark();if(restore&&GetForegroundWindow()!=previousGame)SetForegroundWindow(previousGame);return;}
 ResetMusicMark();
 if(!IsWindowVisible(panel))saved.show=7;
 SetWindowPlacement(panel,ref saved);}
 panel=IntPtr.Zero;}

 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 async System.Threading.Tasks.Task FocusMusicSearch(IntPtr h){
 bool invoked=false;
 for(int step=0;step<24;step++){
 if(step>0)await System.Threading.Tasks.Task.Delay(step<7?100:260);
 if(IsDisposed||game||panel!=h||!IsWindowVisible(h)||IsIconic(h))return;
 var front=GetForegroundWindow();
 if(front!=h){
 if(front!=Handle&&(down==null||!down.IsHandleCreated||front!=down.Handle))return;
 SetForegroundWindow(h);
 if(GetForegroundWindow()!=h)continue;}
 int result=await System.Threading.Tasks.Task.Run(()=>{
 try{
 var root=AutomationElement.FromHandle(h);
 var field=new PropertyCondition(AutomationElement.AutomationIdProperty,"input");
 foreach(AutomationElement input in root.FindAll(TreeScope.Descendants,field)){
 if(input.Current.IsOffscreen||!input.Current.IsEnabled||!input.Current.IsKeyboardFocusable)continue;
 if(input.Current.ControlType!=ControlType.ComboBox&&input.Current.ControlType!=ControlType.Edit)continue;
 if(GetForegroundWindow()!=h)return 0;
 if(!input.Current.HasKeyboardFocus)input.SetFocus();
 if(input.Current.HasKeyboardFocus)return 2;
 return 1;}
 if(invoked||GetForegroundWindow()!=h)return 0;
 var trigger=new AndCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button),
 new OrCondition(new PropertyCondition(AutomationElement.NameProperty,"Aramayı başlat"),
 new PropertyCondition(AutomationElement.NameProperty,"Suchen"),new PropertyCondition(AutomationElement.NameProperty,"Buscar"),new PropertyCondition(AutomationElement.NameProperty,"Rechercher"),new PropertyCondition(AutomationElement.NameProperty,"Cerca"),new PropertyCondition(AutomationElement.NameProperty,"Start search"),new PropertyCondition(AutomationElement.NameProperty,"Search"),new PropertyCondition(AutomationElement.NameProperty,"Ara")));
 foreach(AutomationElement item in root.FindAll(TreeScope.Descendants,trigger)){
 object action;
 if(!item.Current.IsOffscreen&&item.Current.IsEnabled&&item.TryGetCurrentPattern(InvokePattern.Pattern,out action)&&GetForegroundWindow()==h){
 ((InvokePattern)action).Invoke();return 1;}}
 }catch(ElementNotAvailableException){}catch(InvalidOperationException){}catch(COMException){}
 return 0;});
 if(result==2)return;
 if(result==1)invoked=true;

 }}
 [DllImport("user32.dll")]static extern void keybd_event(byte vk,byte scan,uint flags,UIntPtr extra);
 [DllImport("user32.dll")]static extern uint MapVirtualKey(uint code,uint mapType);
 async System.Threading.Tasks.Task<bool> SendCtrlKey(IntPtr h,byte vk){
 if(IsDisposed||panel!=h||game||!IsWindowVisible(h)||IsIconic(h)||GetForegroundWindow()!=h||Control.ModifierKeys!=Keys.None)return false;
 byte ctrlScan=(byte)MapVirtualKey(0x11,0),keyScan=(byte)MapVirtualKey(vk,0);
 keybd_event(0x11,ctrlScan,0,UIntPtr.Zero);
 try{
 await System.Threading.Tasks.Task.Delay(45);
 if(IsDisposed||panel!=h||GetForegroundWindow()!=h)return false;
 keybd_event(vk,keyScan,0,UIntPtr.Zero);
 await System.Threading.Tasks.Task.Delay(25);
 keybd_event(vk,keyScan,2,UIntPtr.Zero);
 await System.Threading.Tasks.Task.Delay(45);
 return true;
 }finally{
 keybd_event(0x11,ctrlScan,2,UIntPtr.Zero);
 }}
 IntPtr fittedWindow;
 async System.Threading.Tasks.Task FitMusicContent(IntPtr h){
 if(fittedWindow==h)return;
 for(int n=0;n<20;n++){
 await System.Threading.Tasks.Task.Delay(100);
 if(IsDisposed||panel!=h||!IsWindowVisible(h)||GetForegroundWindow()!=h)return;
 int size=await System.Threading.Tasks.Task.Run(()=>{
 try{
 var root=AutomationElement.FromHandle(h);
 var compact=root.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.ClassNameProperty,"expand-button style-scope ytmusic-player-bar"));
 if(compact==null)return root.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.ClassNameProperty,"middle-controls-buttons style-scope ytmusic-player-bar"))!=null?0:-1;
 var rect=compact.Current.BoundingRectangle;
 return rect.IsEmpty?-1:(int)Math.Round(rect.Width*96/Math.Max(96u,GetDpiForWindow(h)));
 }catch{return -1;}});
 if(size<0)continue;
 if(size<=29||n>=4){fittedWindow=h;return;}
 if(!await SendCtrlKey(h,0x6D))return;
 await System.Threading.Tasks.Task.Delay(140);
 }}
 bool searchPending;
 async void OpenMusic(bool showOnly=false,bool search=false,bool behind=false){
 if(search)searchPending=true;
 if(busy)return;busy=true;
 var prior=GetForegroundWindow();
 var background=prior==panel?gameBehind:prior;
 bool fromGame=!behind&&FullscreenBehind(background);
 try{
 var h=Locate();
 if(h==IntPtr.Zero){
 var link=MusicLaunch.Find();
 if(link==null){Process.Start(new ProcessStartInfo("https://music.youtube.com/"){UseShellExecute=true});return;}
 Process.Start(link);
 for(int i=0;i<60&&!IsDisposed&&h==IntPtr.Zero;i++){await System.Threading.Tasks.Task.Delay(250);h=Locate();}}
 if(h==IntPtr.Zero||IsDisposed)return;
 if(!showOnly&&!searchPending&&panel==h&&IsWindowVisible(h)&&!IsIconic(h)){ClosePanel(true);return;}
 if(panel!=h){saved.length=Marshal.SizeOf(typeof(Placement));if(!GetWindowPlacement(h,ref saved))return;panel=h;GetWindowThreadProcessId(h,out panelPid);}
 bool wasMuted=await System.Threading.Tasks.Task.Run(()=>IsPlayerMuted(h));
 int mixerBefore=await System.Threading.Tasks.Task.Run(()=>ChromeLevel.Access(-1));
 var b=Screen.FromControl(this).WorkingArea;
 var target=FitPanel(b,Bounds,518,530);
 int x=target.X,y=target.Y,w=target.Width,height=target.Height;
 if(!fromGame||markedPanel!=h)ResetMusicMark();
 if(fromGame){gameBehind=background;if(MarkMusic(h,true))markedPanel=h;}
 if(behind){
  ShowWindow(h,4);
  SetWindowPos(h,new IntPtr(-2),x,y,w,height,0x0010|0x0040);
  if(fittedWindow!=h){SetForegroundWindow(h);}
  InstallButton();
  try{await FitMusicContent(h);}catch{}
  if(panel!=h||IsDisposed)return;
  SetWindowPos(h,new IntPtr(-2),x,y,w,height,0x0010|0x0040);
  if(TopMost)SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,0x13);
  PositionButton();
 }else{
  ShowWindow(h,9);SetWindowPos(h,new IntPtr(-1),x,y,w,height,64);SetForegroundWindow(h);InstallButton();
  if(searchPending)SetForegroundWindow(h);
  if(fromGame&&MarkMusic(h,true))markedPanel=h;
  try{await FitMusicContent(h);}catch{}
  if(panel!=h||IsDisposed)return;
  if(TopMost)SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,0x13);
  PositionButton();
 }
 if(expanded){ReadRating(0);}
 if(searchPending){await FocusMusicSearch(h);if(!IsDisposed&&panel==h){if(TopMost)SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,0x13);PositionButton();if(markedPanel==h&&GetForegroundWindow()==h)MarkMusic(h,true);}}
 if(!wasMuted&&!IsDisposed&&panel==h){
  await System.Threading.Tasks.Task.Run(()=>{
   if(IsPlayerMuted(h))UnmutePlayer(h);
   if(mixerBefore>0&&ChromeLevel.Access(-1)==0)ChromeLevel.Access(mixerBefore);
  });
 }
 }catch{artist="YouTube Music açılamadı";RenderGlass();}finally{busy=false;searchPending=false;if(expanded&&!IsDisposed)ReadVolume();}}
 [DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr h,int id,uint mods,uint key);
 [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr h,int id);
 [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int idx);
 [DllImport("user32.dll")]static extern int SetWindowLong(IntPtr h,int idx,int val);
 [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
 [DllImport("user32.dll")]static extern int GetMessageTime();
 readonly Timer keyCheck=new Timer{Interval=32};
 bool registered,game,fixedPlace,keysReady,held,havePress;
 int lastPress;
 static bool Down(int key){return GetAsyncKeyState(key)<0;}
 [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr h,uint cmd);
 IntPtr lastFront;
 int topTick;
 bool MenuOpen(){
 return (gearMenu!=null&&gearMenu.Visible)||(ContextMenuStrip!=null&&ContextMenuStrip.Visible)
 ||(guide!=null&&!guide.IsDisposed&&guide.Visible)||(diagnostics!=null&&!diagnostics.IsDisposed&&diagnostics.Visible)
 ||(hotkeyDialog!=null&&!hotkeyDialog.IsDisposed&&hotkeyDialog.Visible);}
 void KeepOnTop(bool frameChanged=false){
 if(IsDisposed||!IsHandleCreated||!TopMost||!Visible||MenuOpen())return;
 SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,frameChanged?0x33:0x13);}
 async void ReassertTopMost(){
 await System.Threading.Tasks.Task.Delay(120);
 KeepOnTop();}
 bool CoveredByOther(){
 uint selfPid=(uint)Process.GetCurrentProcess().Id;
 for(IntPtr prev=GetWindow(Handle,3);prev!=IntPtr.Zero;prev=GetWindow(prev,3)){
 if(!IsWindowVisible(prev))continue;
 uint pid;GetWindowThreadProcessId(prev,out pid);
 if(pid==selfPid)continue;
 BoundsData r;if(!GetWindowRect(prev,out r)||r.r-r.l<=2||r.b-r.t<=2)continue;
 if(r.r<=Left||r.l>=Right||r.b<=Top||r.t>=Bottom)continue;
 try{using(var p=Process.GetProcessById((int)pid)){
  if(String.Equals(p.ProcessName,"YouTubeMusicOverlay",StringComparison.OrdinalIgnoreCase)||String.Equals(p.ProcessName,"SpotifyOverlay",StringComparison.OrdinalIgnoreCase))continue;
 }}catch{}
 return true;}
 return false;}
 void BindKeys(){
 if(registered){UnregisterHotKey(Handle,73);registered=false;}
 registered=IsMouseHotkey(lockKey)||RegisterHotKey(Handle,73,0x4000|lockMods,lockKey);
 string hk=HotkeyText(lockMods,lockKey);
 gameItem.Text=registered?"Oyun kilidi     "+hk:"Oyun kilidi ("+hk+" kullanımda)";
 keyCheck.Tick-=CheckKeys;
 keyCheck.Tick+=CheckKeys;
 keyCheck.Enabled=true;
 short st=GetAsyncKeyState((int)lockKey);
 held=st<0&&((lockMods&1)==0||Down(18))&&((lockMods&2)==0||Down(17))&&((lockMods&4)==0||Down(16));}
 protected override void OnHandleCreated(EventArgs e){
 base.OnHandleCreated(e);if(keysReady)BindKeys();}
 protected override void OnHandleDestroyed(EventArgs e){
 if(keysReady){keyCheck.Stop();if(registered)UnregisterHotKey(Handle,73);registered=false;}
 base.OnHandleDestroyed(e);}
 void CheckKeys(object sender,EventArgs e){
 var front=GetForegroundWindow();
 if(lastFront!=front){lastFront=front;KeepOnTop();}
 else if(++topTick>=15){topTick=0;if(TopMost&&Visible&&!MenuOpen()&&CoveredByOther())KeepOnTop();}
 if(!registered||hotkeyDialog!=null)return;
 bool alt=Down(18),ctrl=Down(17),shift=Down(16),win=Down(91)||Down(92);
 bool wantAlt=(lockMods&1)!=0,wantCtrl=(lockMods&2)!=0,wantShift=(lockMods&4)!=0;
 short state=GetAsyncKeyState((int)lockKey);
 bool k=state<0||(IsMouseHotkey(lockKey)&&(state&1)!=0);
 if(!k||alt!=wantAlt||ctrl!=wantCtrl||shift!=wantShift){held=false;return;}
 if(held)return;
 if(win){held=true;return;}
 held=true;PressLock(Environment.TickCount,false);}
 void PressLock(int stamp,bool native){
 if(havePress&&unchecked(stamp-lastPress)<130)return;
 if(native)held=true;
 lastPress=stamp;havePress=true;ToggleGame();}
 Point home;
 const int DefaultFade=10,DefaultTheme=3;
 int zoom=100,fade=DefaultFade,theme=DefaultTheme;
 readonly int[] scales={75,85,100,115,130,150};
 readonly int[] fades={0,10,22,35,50,65,80};
 readonly string[] themes={"Liquid Glass","Gece","Okyanus","Mor kristal","Gül","Zümrüt"};
 readonly int[] upper={0x31394c,0x17181f,0x117ec2,0x8654ca,0xc14b75,0x168571};
 readonly int[] lower={0x151d2b,0x030409,0x042b5b,0x2b114e,0x591535,0x03382d};
 string prefs=Path.Combine(Application.StartupPath,"appearance.txt");
 int Scaled(int n){return (int)Math.Round(n*zoom/100.0);}
 void LoadPrefs(){
 try{var v=File.ReadAllLines(prefs);int z=int.Parse(v[0]),f=int.Parse(v[1]),t=int.Parse(v[2]);
 if(Array.IndexOf(scales,z)>=0&&Array.IndexOf(fades,f)>=0&&t>=0&&t<themes.Length){zoom=z;fade=f;theme=t;}
 uint m,k;if(v.Length>3&&ParseHotkey(v[3],out m,out k)){lockMods=m;lockKey=k;}}catch{}}
 void ApplyPrefs(){
 try{File.WriteAllLines(prefs,new[]{zoom.ToString(),fade.ToString(),theme.ToString(),lockMods+","+lockKey});}catch{MessageBox.Show("Görünüm ayarları kaydedilemedi.");}
 Expand(expanded);}
 ToolStripMenuItem Choices(string caption,int[] values,Func<int> current,Action<int> apply){
 var group=new ToolStripMenuItem(caption);
 foreach(int n in values){int value=n;var option=new ToolStripMenuItem(values==null?"":(caption=="Tema"?themes[n]:"%"+n));
 option.Tag=value;option.Click+=(o,e)=>{apply(value);ApplyPrefs();};group.DropDownItems.Add(option);}
 group.DropDownOpening+=(o,e)=>{foreach(ToolStripMenuItem item in group.DropDownItems)item.Checked=(int)item.Tag==current();};
 return group;}
 readonly Font menuFont=new Font("Segoe UI",10f,FontStyle.Regular);
 void StyleMenu(ToolStripDropDown popup){

 popup.AutoSize=true;popup.Padding=new Padding(5,7,5,7);popup.Font=menuFont;
 popup.Renderer=new Frost(this);popup.DropShadowEnabled=false;
 bool drawing=false;
 Action refresh=()=>{
 if(drawing||popup.IsDisposed||!popup.Visible||popup.Width<36||popup.Height<36)return;
 drawing=true;
 try{int flags=GetWindowLong(popup.Handle,-20);
 if((flags&0x80000)==0)SetWindowLong(popup.Handle,-20,flags|0x80000);
 using(var image=MenuImage(popup)){
 if(!Present(popup.Handle,popup.Location,image,255))SetWindowLong(popup.Handle,-20,flags&~0x80000);}
 }finally{drawing=false;}};
 popup.Opened+=(o,e)=>refresh();
 popup.Paint+=(o,e)=>refresh();
 popup.SizeChanged+=(o,e)=>ShapeMenu(popup);
 popup.Opening+=(o,e)=>{ShapeMenu(popup);popup.Invalidate();};
 foreach(ToolStripItem entry in popup.Items){
 var item=entry as ToolStripMenuItem;
 if(item==null)continue;
 item.Padding=new Padding(3,7,9,7);
 if(item.HasDropDownItems)StyleMenu(item.DropDown);}
 ShapeMenu(popup);}
 void ShapeMenu(ToolStripDropDown popup){
 if(popup.Width<36||popup.Height<36)return;
 using(var p=Round(0,0,popup.Width,popup.Height,18))popup.Region=new Region(p);}
 int IdleOpacity{get{return (int)Math.Round(255*(100-fade)/100.0);}}
 int IdleGlass{get{return theme==0?52:94;}}
 Bitmap MenuImage(ToolStripDropDown popup){
 int w=popup.Width,h=popup.Height;
 var bmp=new Bitmap(w,h,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
 using(var big=new Bitmap(w*2,h*2,System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
 using(var g=Graphics.FromImage(big)){
 g.ScaleTransform(2,2);g.SmoothingMode=SmoothingMode.AntiAlias;
 g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
 // Keep menu text legible independently of the idle widget opacity.
 using(var panelPath=Round(1,1,w-2,h-2,18))
 using(var baseFill=new SolidBrush(A(228,0x0d0e19)))g.FillPath(baseFill,panelPath);
 Lens(g,1,1,w-2,h-2,18,86);
 foreach(ToolStripItem entry in popup.Items){
 var item=entry as ToolStripMenuItem;
 int cy=entry.Bounds.Top+entry.Height/2;
 if(item==null){using(var sep=new Pen(A(84,0xffffff),.7f))g.DrawLine(sep,16,cy,w-16,cy);continue;}
 if(item.Selected||item.Pressed||item.Checked)Lens(g,6,entry.Bounds.Top+1,w-12,entry.Height-2,12,item.Selected?98:48);
 string text=item.Text;
 int index=Array.IndexOf(themes,text);
 if(item.Checked){
 using(var check=new Pen(A(255,0x9affea),2)){check.StartCap=check.EndCap=LineCap.Round;check.LineJoin=LineJoin.Round;
 g.DrawLines(check,new[]{new Point(15,cy),new Point(19,cy+4),new Point(27,cy-5)});}}
 else if(index>=0){
 using(var b=new LinearGradientBrush(new Rectangle(14,cy-7,14,14),A(255,upper[index]),A(255,lower[index]),65f))
 using(var p=new Pen(A(180,0xffffff))){g.FillEllipse(b,14,cy-7,14,14);g.DrawEllipse(p,14,cy-7,14,14);}}
 else{
 string icon=Frost.Glyph(text);
 if(icon!=null){
 Lens(g,9,cy-12,24,24,12,48);
 using(var f=new Font("Segoe MDL2 Assets",12,GraphicsUnit.Pixel))
 using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
 g.DrawString(icon,f,Brushes.White,new RectangleF(9,cy-12,24,24),fmt);}}
 LabelGlass(g,text,36,cy-9.5f,w-49,13,true,255);
 if(item.HasDropDownItems){
 using(var p=new Pen(A(225,0xffffff),1.6f)){p.LineJoin=LineJoin.Round;g.DrawLines(p,new[]{new Point(w-21,cy-4),new Point(w-17,cy),new Point(w-21,cy+4)});}}
 }
 using(var output=Graphics.FromImage(bmp)){output.InterpolationMode=InterpolationMode.HighQualityBicubic;output.PixelOffsetMode=PixelOffsetMode.Half;output.DrawImage(big,0,0,w,h);}
 }return bmp;}
 class Frost:ToolStripRenderer{
 public static string Glyph(string t){string icon=null;
 if(t=="Bağlantı tanılama")icon="\uE9D9";else if(t=="Kullanım kılavuzu")icon="\uE897";else if(t.StartsWith("Konumu"))icon="\uE718";else if(t.StartsWith("Oyun kilidi k"))icon="\uE765";else if(t.StartsWith("Oyun"))icon="\uE72E";
 else if(t=="Ayarlar")icon="\uE713";else if(t.StartsWith("Müzik penceresini"))icon="\uE8A7";
 else if(t.StartsWith("Görev"))icon="\uE73F";else if(t.StartsWith("Her zaman"))icon="\uE74A";
 else if(t==DismissText||t=="Widget'ı kapat")icon="\uE711";else if(t=="Boyut")icon="\uE8A3";
 else if(t=="Saydamlık")icon="\uE706";else if(t=="Tema")icon="\uE790";else if(t.StartsWith("Varsayılan"))icon="\uE72C";
 return icon;} readonly Mini app;
 public Frost(Mini m){app=m;}
 protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){
 var g=e.Graphics;var area=e.ToolStrip.ClientRectangle;if(area.Width<2||area.Height<2)return;
 using(var b=new LinearGradientBrush(area,A(255,app.upper[app.theme]),A(255,app.lower[app.theme]),65f))g.FillRectangle(b,area);
 using(var veil=new LinearGradientBrush(area,A(126,0x0d0e19),A(144,0x080f20),90f))g.FillRectangle(veil,area);}
 protected override void OnRenderImageMargin(ToolStripRenderEventArgs e){}
 protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){
 var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;int w=e.ToolStrip.Width,h=e.ToolStrip.Height;
 if(w<35||h<35)return;
 using(var path=Round(.8f,.8f,w-1.7f,h-1.7f,15))
 using(var rim=new LinearGradientBrush(e.ToolStrip.ClientRectangle,A(190,0xf6fcff),A(64,0xc1dcff),60f))
 using(var pen=new Pen(rim,1.2f))g.DrawPath(pen,path);}
 protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e){
 int y=e.Item.Height/2;using(var p=new Pen(A(47,0xffffff)))e.Graphics.DrawLine(p,12,y,e.Item.Width-13,y);}
 protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){
 var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;int w=e.Item.Owner.ClientSize.Width-6,h=e.Item.Height;
 var item=e.Item as ToolStripMenuItem;bool active=item!=null&&item.Checked;
 if(e.Item.Selected||e.Item.Pressed||active){
 using(var p=Round(3,1,w-6,h-2,10))
 using(var b=new LinearGradientBrush(new Rectangle(0,0,w,h),A(e.Item.Selected?62:29,0xffffff),A(e.Item.Selected?33:16,0xb6dfff),90f))
 using(var rim=new Pen(A(e.Item.Selected?72:32,0xffffff))){g.FillPath(b,p);g.DrawPath(rim,p);}}
 if(active)return;
 string t=e.Item.Text;string icon=Glyph(t); if(icon!=null)using(var font=new Font("Segoe MDL2 Assets",14,GraphicsUnit.Pixel))
 TextRenderer.DrawText(g,icon,font,new Rectangle(7,0,22,h),t=="Widget'ı kapat"?A(255,0xffb7c0):A(255,0xe3efff),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
 int index=Array.IndexOf(app.themes,t);
 if(index>=0)using(var b=new LinearGradientBrush(new Rectangle(12,h/2-6,12,12),A(255,app.upper[index]),A(255,app.lower[index]),65f))
 using(var p=new Pen(A(150,0xffffff))){g.FillEllipse(b,12,h/2-6,12,12);g.DrawEllipse(p,12,h/2-6,12,12);}}
 protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){
 e.TextColor=e.Item.Text=="Widget'ı kapat"?A(255,0xffbbc5):Color.White;
 var r=e.TextRectangle; e.TextRectangle=new Rectangle(r.X,0,r.Width,e.Item.Height);e.TextFormat=TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix;base.OnRenderItemText(e);}
 protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e){
 var g=e.Graphics;int y=e.Item.Height/2;g.SmoothingMode=SmoothingMode.AntiAlias;
 using(var p=new Pen(A(255,0xa4ffe9),2)){p.LineJoin=LineJoin.Round;p.StartCap=p.EndCap=LineCap.Round;g.DrawLines(p,new[]{new Point(12,y),new Point(16,y+4),new Point(24,y-5)});}}
 protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e){
 var g=e.Graphics;var r=e.ArrowRectangle;int x=r.Left+r.Width/2-2,y=r.Top+r.Height/2;g.SmoothingMode=SmoothingMode.AntiAlias;
 using(var p=new Pen(A(220,0xe3efff),1.6f)){p.LineJoin=LineJoin.Round;g.DrawLines(p,new[]{new Point(x-2,y-4),new Point(x+2,y),new Point(x-2,y+4)});}}
 }
 int ReadDiagnosticVolume(){return ReadEffectiveVolume(Locate(),false);}
 System.Threading.Tasks.Task TryFallbackTrack(){return ReadPausedBar(false);}
 Form guide;
 void ShowGuide(){
 if(guide!=null&&!guide.IsDisposed){guide.Activate();return;}
 var f=new Form{Text="YouTube Music Overlay • Kullanım kılavuzu",Icon=Icon,ClientSize=new Size(458,436),
 FormBorderStyle=FormBorderStyle.FixedDialog,MinimizeBox=false,MaximizeBox=false,
 StartPosition=FormStartPosition.Manual,ShowInTaskbar=false,TopMost=TopMost,
 BackColor=A(255,0x19162a),KeyPreview=true,AutoScaleMode=AutoScaleMode.None};
 guide=f;
 var normal=new Font("Segoe UI",14,GraphicsUnit.Pixel);
 var bold=new Font("Segoe UI Semibold",14,GraphicsUnit.Pixel);
 var large=new Font("Segoe UI Semibold",26,GraphicsUnit.Pixel);
 f.FormClosed+=(o,e)=>{guide=null;normal.Dispose();bold.Dispose();large.Dispose();};
 f.KeyDown+=(o,e)=>{if(e.KeyCode==Keys.Escape)f.Close();};
 Action<string,int,int,int,int,Font,Color> line=(text,x,y,w,h,font,color)=>{
 f.Controls.Add(new Label{Text=text,Bounds=new Rectangle(x,y,w,h),Font=font,ForeColor=color,
 BackColor=Color.Transparent,UseMnemonic=false,TextAlign=ContentAlignment.MiddleLeft});};
 Color soft=A(255,0xe3ddf6),accent=A(255,0xd5baff);
 f.Paint+=(o,e)=>{
 var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
 using(var path=Round(16,14,426,172,18))
 using(var fill=new LinearGradientBrush(new Rectangle(16,14,426,172),A(255,0x6440a1),A(255,0x30204f),63f))
 using(var rim=new Pen(A(130,0xd8baff))){g.FillPath(fill,path);g.DrawPath(rim,path);}
 };
 string hk=HotkeyText(lockMods,lockKey);
 line("Oyun kilidi",32,24,200,40,large,Color.White);
 line(hk,236,24,198,40,hk.Length>9?bold:large,Color.White);
 line(registered?hk+" ile kilidi aç veya kapat.":hk+" kullanımda. Ayarlardan kısayolu değiştirebilir veya sağ tık menüsünü kullanabilirsin.",32,66,394,40,bold,Color.White);
 line("Kilitliyken tıklamalar oyuna geçer. Kilidi kaldırmak için aynı tuşlara tekrar bas veya Windows bildirim alanındaki widget simgesine tıkla.",32,106,394,70,normal,soft);
 line("Oynatma",22,198,105,40,bold,accent);
 line("Fareyi widget’ın üzerine getir. Şarkıyı değiştir, süreyi veya sesi ayarla.",130,198,310,40,normal,soft);
 line("Arama",22,248,105,40,bold,accent);
 line("Başlık müzik penceresini açar. Büyütece bas ve şarkı adını yaz.",130,248,310,40,normal,soft);
 line("Konum",22,298,105,40,bold,accent);
 line("Başlığı sürükle. Raptiyeyle konumu sabitle veya sabitlemeyi kaldır.",130,298,310,40,normal,soft);
 line("Görünüm",22,348,105,40,bold,accent);
 line("Dişliden veya sağ tık menüsünden boyutu, saydamlığı ve temayı değiştir.",130,348,310,40,normal,soft);
 var close=new Button{Text="Kapat",Bounds=new Rectangle(337,396,99,31),FlatStyle=FlatStyle.Flat,BackColor=A(255,0x624196),ForeColor=Color.White,Font=bold};
 close.FlatAppearance.BorderSize=0;close.Click+=(o,e)=>f.Close();f.Controls.Add(close);
 var area=Screen.FromControl(this).WorkingArea;
 var pos=FitPanel(area,Bounds,f.Width,f.Height);
 f.Location=new Point(Math.Max(area.Left,Math.Min(pos.X,area.Right-f.Width)),Math.Max(area.Top,Math.Min(pos.Y,area.Bottom-f.Height)));
 f.Show(this);
 }
 const string DismissText="Menüyü kapat";
 void DismissMenus(){
 if(gearMenu!=null&&gearMenu.Visible)gearMenu.Close();
 if(ContextMenuStrip!=null&&ContextMenuStrip.Visible)ContextMenuStrip.Close();
 }
 ContextMenuStrip gearMenu;
 void EnsureSettings(){
 if(gearMenu==null){
 gearMenu=new ContextMenuStrip();
 using(var opts=Preferences()){
 while(opts.DropDownItems.Count>0)gearMenu.Items.Add(opts.DropDownItems[0]);}
 StyleMenu(gearMenu);
 gearMenu.Closed+=(o,e)=>{if(!IsDisposed&&!Bounds.Contains(Cursor.Position))Expand(false);};
 FormClosed+=(o,e)=>gearMenu.Dispose();}
 }
 void ShowSettings(){
 EnsureSettings();
 if(gearMenu.Visible){gearMenu.Close();return;}
 gearMenu.Show(this,new Point(Scaled(197),Scaled(44)));}
 ToolStripMenuItem Preferences(){
 var settings=new ToolStripMenuItem("Ayarlar");
 settings.DropDownItems.Add(Choices("Boyut",scales,()=>zoom,v=>zoom=v));
 settings.DropDownItems.Add(Choices("Saydamlık",fades,()=>fade,v=>fade=v));
 settings.DropDownItems.Add(Choices("Tema",new[]{0,1,2,3,4,5},()=>theme,v=>theme=v));
 settings.DropDownItems.Add(new ToolStripSeparator());
 settings.DropDownItems.Add("Varsayılan görünüme dön",null,(o,e)=>{zoom=100;fade=DefaultFade;theme=DefaultTheme;ApplyPrefs();});
 settings.DropDownItems.Add("Oyun kilidi kısayolu…",null,(o,e)=>Post(ShowHotkeyPicker));
 settings.DropDownItems.Add(new ToolStripSeparator());
 settings.DropDownItems.Add("Bağlantı tanılama",null,(o,e)=>Post(ShowDiagnostics));
 settings.DropDownItems.Add("Kullanım kılavuzu",null,(o,e)=>Post(ShowGuide));
 settings.DropDownItems.Add(DismissText,null,(o,e)=>DismissMenus());
 return settings;}
 MouseEventArgs Logical(MouseEventArgs e){return new MouseEventArgs(e.Button,e.Clicks,(int)(e.X*100.0/zoom),(int)(e.Y*100.0/zoom),e.Delta);}
 readonly NotifyIcon rescue=new NotifyIcon();
 readonly ToolStripMenuItem fixItem=new ToolStripMenuItem("Konumu sabitle");
 readonly ToolStripMenuItem gameItem=new ToolStripMenuItem("Oyun kilidi     Alt+K");
 protected override void WndProc(ref Message m){
 if(m.Msg==WM_MOUSEACTIVATE){m.Result=new IntPtr(MA_NOACTIVATE);return;}
 if(m.Msg==0x312&&m.WParam.ToInt32()==73){PressLock(GetMessageTime(),true);return;}
 if(game&&m.Msg==0x84){m.Result=new IntPtr(-1);return;}
 base.WndProc(ref m);}
 void ToggleGame(){
 if(diagnostics!=null&&!diagnostics.IsDisposed)diagnostics.Close();
 if(guide!=null&&!guide.IsDisposed)guide.Close();
 if(hotkeyDialog!=null&&!hotkeyDialog.IsDisposed)hotkeyDialog.Close();
 game=!game;scrub=false;Capture=false;
 if(game&&panel!=IntPtr.Zero&&IsWindowVisible(panel))ClosePanel(true);
 Expand(false);
 int style=GetWindowLong(Handle,-20);
 SetWindowLong(Handle,-20,(game?style|32:style&~32)|(TopMost?8:0));
 KeepOnTop(true);
 ReassertTopMost();
 rescue.Visible=game;gameItem.Checked=game;
 if(game&&!registered)rescue.ShowBalloonTip(3000,"Oyun kilidi","Kilidi açmak için bu simgeye tıkla.",ToolTipIcon.Info);
 RenderGlass();}

 void TogglePlace(){fixedPlace=!fixedPlace;fixItem.Checked=fixedPlace;RenderGlass();}
 bool expanded,scrub,canSeek;
 readonly Timer clock=new Timer{Interval=1000};
 double elapsed,duration;
 S scrubSession;
 int scrubRevision;
 void UpdateTime(){if(waiting!=null||(session==null&&source=="PLAYER"))return;
 duration=elapsed=0;canSeek=false;
 try{if(session==null)return;
 var t=session.GetTimelineProperties();var info=session.GetPlaybackInfo();
 duration=t.EndTime.TotalSeconds;
 if(duration<=0||duration>86400){duration=0;return;}
 double age=info.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing?Math.Max(0,(DateTimeOffset.Now-t.LastUpdatedTime).TotalSeconds):0;
 elapsed=Math.Min(duration,Math.Max(0,t.Position.TotalSeconds+age*(info.PlaybackRate??1.0)));
 canSeek=info.Controls.IsPlaybackPositionEnabled;
 }catch{duration=elapsed=0;}}
 string Stamp(double sec){return ((int)sec/60).ToString()+":"+((int)sec%60).ToString("00");}
 void PreviewTime(int x){elapsed=duration*Math.Max(0,Math.Min(1,(x-110)/101.0));RenderGlass();}
 async void FinishTime(int x){
 PreviewTime(x);scrub=false;
 try{if(scrubSession!=null&&scrubSession==session&&scrubRevision==revision&&canSeek){
 bool ok=await RunOp(session.TryChangePlaybackPositionAsync(TimeSpan.FromSeconds(elapsed).Ticks));
 if(ok)return;}}catch{}UpdateTime();RenderGlass();}
 Point start;
 bool moved;
 protected override bool ShowWithoutActivation{get{return true;}}
 static Point ClampHome(Rectangle area,Point p,int expandedWidth,int expandedHeight){
 int maxX=Math.Max(area.Left,area.Right-expandedWidth);
 int maxY=Math.Max(area.Top,area.Bottom-expandedHeight);
 return new Point(Math.Max(area.Left,Math.Min(p.X,maxX)),Math.Max(area.Top,Math.Min(p.Y,maxY)));}
 void Expand(bool open){
 expanded=open;
 int w=Scaled(open?316:198),h=Scaled(open?96:48);
 var bounds=Screen.FromPoint(home).WorkingArea;
 home=ClampHome(bounds,home,Scaled(316),Scaled(96));
 var next=new Rectangle(home.X,home.Y,w,h);
 bool resized=Width!=w||Height!=h;
 if(Bounds!=next)Bounds=next;
 clock.Enabled=open&&playing;
 if(open){UpdateTime();if(resized)DropLayer();}else{scrub=false;DropLayer();}
 if(IsHandleCreated&&Visible)DrawGlass();else RenderGlass();}
 protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);if(game||expanded)return;Expand(true);ReadVolume();ReadRating(0);RefreshBarOnHover();}
 bool barBusy;
 async void RefreshBarOnHover(){
 if(barBusy||session!=null||waiting!=null||sending||controlling)return;
 barBusy=true;
 try{await ReadPausedBar(false);}finally{barBusy=false;}}
 protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);if(Capture||(gearMenu!=null&&gearMenu.Visible)||(expanded&&Bounds.Contains(Cursor.Position)))return;Expand(false);}
 readonly System.Collections.Generic.Queue<int> skips=new System.Collections.Generic.Queue<int>();
 bool sending;
 int flash,flashId;
 async void FlashSkip(int direction){
 int id=++flashId;flash=direction;
 if(IsHandleCreated&&Visible)DrawGlass();else RenderGlass();
 await System.Threading.Tasks.Task.Delay(145);
 if(id==flashId&&!IsDisposed){flash=0;RenderGlass();}}
 static bool SkipButton(string id,string css,string name,int direction){
 string key=direction<0?"previous-button":"next-button";
 if(String.Equals(id,key,StringComparison.Ordinal)||(" "+css+" ").Contains(" "+key+" "))return true;
 if(!PlayerScope(css))return false;
 foreach(string label in direction<0?new[]{"Previous","Previous song","Önceki","Önceki şarkı","Zurück","Anterior","Précédent","Precedente"}:new[]{"Next","Next song","Sonraki","Sonraki şarkı","Weiter","Siguiente","Suivant","Successivo","Próxima"}){
 if(String.Equals(name,label,StringComparison.OrdinalIgnoreCase))return true;}
 return false;}
 static bool InvokeSkipInScope(AutomationElement scope,int direction){
 var cache=new CacheRequest();
 cache.Add(AutomationElement.ClassNameProperty);
 cache.Add(AutomationElement.AutomationIdProperty);
 cache.Add(AutomationElement.NameProperty);
 cache.Add(AutomationElement.IsEnabledProperty);
 using(cache.Activate()){
  var buttons=scope.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button));
  foreach(AutomationElement button in buttons){
   string cls=button.Cached.ClassName??"",aid=button.Cached.AutomationId??"",nm=button.Cached.Name??"";
   if(!PlayerScope(cls)||!SkipButton(aid,cls,nm,direction)){
    if(!(" "+cls+" ").Contains(" yt-icon-button "))continue;
    var parent=TreeWalker.ControlViewWalker.GetParent(button);
    if(parent==null)continue;
    var css=parent.Current.ClassName??"";
    if(!PlayerScope(css)||!SkipButton("",css,"",direction))continue;
   }
   object action;
   if(!button.Cached.IsEnabled||!button.TryGetCurrentPattern(InvokePattern.Pattern,out action))return false;
   ((InvokePattern)action).Invoke();return true;
  }
 }
 return false;}
 static bool InvokePlayerSkip(IntPtr h,int direction){
 try{
 uint pid;GetWindowThreadProcessId(h,out pid);
 using(var app=Process.GetProcessById((int)pid))
 if(!String.Equals(app.ProcessName,"chrome",StringComparison.OrdinalIgnoreCase))return false;
 var bar=GetPlayerBar(h);
 if(bar!=null&&InvokeSkipInScope(bar,direction))return true;
 return InvokeSkipInScope(AutomationElement.FromHandle(h),direction);
 }catch{}return false;}
 static BarTrack ReadBarTrackFast(IntPtr h){
 if(h==IntPtr.Zero)return null;
 try{
  var bar=GetPlayerBar(h);
  if(bar==null)return null;
  var cache=new CacheRequest();
  cache.Add(AutomationElement.NameProperty);
  cache.Add(AutomationElement.ClassNameProperty);
  cache.Add(AutomationElement.ControlTypeProperty);
  using(cache.Activate()){
   var items=bar.FindAll(TreeScope.Descendants,new OrCondition(
    new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Text),
    new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Hyperlink)));
   for(int idx=0;idx<items.Count;idx++){
    var item=items[idx];
    string cls=item.Cached.ClassName??"";
    string nm=(item.Cached.Name??"").Trim();
    if(nm.Length==0||!TitleClass(cls))continue;
    string art="";
    if(idx+1<items.Count){
     string nextName=(items[idx+1].Cached.Name??"").Trim();
     if(nextName.Length>0)art=nextName.Split(new[]{" • "," · "},StringSplitOptions.None)[0].Trim();
    }
    return new BarTrack{Title=nm,Artist=art};
   }
  }
 }catch{}
 return null;}
 async System.Threading.Tasks.Task SkipFromBar(int direction){
 var h=Locate();if(h==IntPtr.Zero||game||IsDisposed)return;
 if(!await System.Threading.Tasks.Task.Run(()=>InvokePlayerSkip(h,direction)))return;
 if(skips.Count>0)return;
 await System.Threading.Tasks.Task.Delay(180);
 if(!IsDisposed&&skips.Count==0&&session==null&&Locate()==h)await ReadPausedBar(false);}
 int skipWatchId;
 async void WatchSkip(int id,string prevTitle,string prevArtist,int prevRev,int direction){
 var h=Locate();
 BarTrack initialDom=h!=IntPtr.Zero?await System.Threading.Tasks.Task.Run(()=>ReadBarTrackFast(h)):null;
 string baseDomTitle=initialDom!=null?initialDom.Title:"";
 bool domApplied=false;
 foreach(int wait in new[]{60,90,110,130,160,200,260,350,450}){
  await System.Threading.Tasks.Task.Delay(wait);
  if(IsDisposed||id!=skipWatchId||skips.Count>0)return;
  if(revision!=prevRev)return;
  var target=session;
  if(target!=null){
   try{
    var data=await RunOp(target.TryGetMediaPropertiesAsync());
    if(IsDisposed||id!=skipWatchId||revision!=prevRev)return;
    if(data!=null&&!String.IsNullOrWhiteSpace(data.Title)&&(data.Title!=prevTitle||data.Artist!=prevArtist)){
     RefreshSong();Playback();return;
    }
    if(direction<0&&expanded&&!scrub){UpdateTime();RenderGlass();}
   }catch{}
  }
  if(!domApplied&&h!=IntPtr.Zero){
   var dom=await System.Threading.Tasks.Task.Run(()=>ReadBarTrackFast(h));
   if(IsDisposed||id!=skipWatchId||revision!=prevRev)return;
   if(dom!=null&&!String.IsNullOrWhiteSpace(dom.Title)&&dom.Title!=baseDomTitle&&dom.Title!=prevTitle){
    domApplied=true;
    if(cover!=null){cover.Dispose();cover=null;}
    title=dom.Title;
    if(!String.IsNullOrWhiteSpace(dom.Artist))artist=dom.Artist;
    Text=title+" / "+artist;
    elapsed=0;
    if(IsHandleCreated&&Visible)DrawGlass();else RenderGlass();
   }
  }
 }
 }
 async void Skip(int direction){
 if(session==null&&manager!=null&&waiting==null)SelectMusic();
 skips.Enqueue(direction);
 if(sending){FlashSkip(direction);return;}
 sending=true;
 int lastDir=direction;
 string prevTitle=title,prevArtist=artist;
 int prevRev=revision;
 try{
 while(skips.Count>0&&!IsDisposed){
 int d=skips.Dequeue();lastDir=d;var target=session;
 if(target==null&&waiting!=null){FlashSkip(d);target=await waiting.Task;if(IsDisposed)return;}
 if(game){skips.Clear();break;}
 if(target==null){FlashSkip(d);await SkipFromBar(d);continue;}
 try{
 var command=d<0?RunOp(target.TrySkipPreviousAsync()):RunOp(target.TrySkipNextAsync());
 FlashSkip(d);
 if(!await command&&!IsDisposed){SelectMusic();await SkipFromBar(d);}
 }catch{if(!IsDisposed)SelectMusic();}
 }
 }finally{sending=false;}
 if(!IsDisposed&&!game&&skips.Count==0)WatchSkip(++skipWatchId,prevTitle,prevArtist,prevRev,lastDir);}
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);e=Logical(e);if(game)return;drag=e.Location;pressedSong=title;pressedArtist=artist;start=Cursor.Position;moved=false;if(e.Button==MouseButtons.Left&&drag.Y>=48){if(drag.X<36){Skip(-1);return;}if(drag.X>70&&drag.X<102){Skip(1);return;}if(VolumeHit(drag))SetLevel(e.X);else if(drag.X>=226)return;else if(drag.X>=102&&canSeek){scrubSession=session;scrubRevision=revision;scrub=true;PreviewTime(e.X);}}}
 protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);e=Logical(e);if(game)return;if(scrub&&e.Button==MouseButtons.Left){PreviewTime(e.X);return;}if(e.Button==MouseButtons.Left&&Capture&&VolumeHit(drag)){SetLevel(e.X);return;}if(!fixedPlace&&e.Button==MouseButtons.Left&&drag.Y<48&&drag.X<(SpotifyApp?177:151)&&(moved||Math.Abs(Cursor.Position.X-start.X)>4||Math.Abs(Cursor.Position.Y-start.Y)>4)){moved=true;var area=Screen.FromPoint(Cursor.Position).WorkingArea;home=ClampHome(area,new Point(Left+Scaled(e.X-drag.X),Top+Scaled(e.Y-drag.Y)),Scaled(316),Scaled(96));Location=home;}}
 static bool CloseHit(Point p){return new Rectangle(279,10,30,30).Contains(p);}
 protected override async void OnMouseUp(MouseEventArgs e){
 base.OnMouseUp(e);bool inside=ClientRectangle.Contains(e.Location);e=Logical(e);if(game)return;if(moved){moved=false;if(!inside)Expand(false);return;}if(scrub&&e.Button==MouseButtons.Left){FinishTime(e.X);if(!inside)Expand(false);return;}if(!inside){Expand(false);return;}if(drag.Y>=48&&drag.X>=102)return;if(e.Button!=MouseButtons.Left)return;
 if(drag.Y<48&&drag.X>=(SpotifyApp?177:151)&&drag.X<203){
 int action=RatingAt(drag,SpotifyApp);
 if(action!=0&&action==RatingAt(e.Location,SpotifyApp)&&pressedSong==title&&pressedArtist==artist)ReadRating(action);
 return;}
 if(drag.Y<48&&drag.X>=203&&drag.X<229){ShowSettings();return;}
 if(drag.Y<48&&drag.X>=229&&drag.X<255){TogglePlace();return;}

 if(drag.Y<48&&drag.X>=278){if(expanded&&CloseHit(drag)&&CloseHit(e.Location))Close();return;}
 if(drag.Y<48){OpenMusic(drag.X>=255,drag.X>=255);return;}
 if(drag.X<36||drag.X>70||e.Y<48||e.X<36||e.X>70)return;
 await ControlTrack();}
 const string UnmuteLabels="Sesi aç|Sesi Aç|Unmute|Ton einschalten|Activar sonido|Réactiver le son|Riattiva audio|Ativar som";
 static AutomationElement FindUnmuteButton(AutomationElement root){
 var cache=new CacheRequest();cache.Add(AutomationElement.NameProperty);
 using(cache.Activate()){
  var buttons=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button));
  foreach(AutomationElement b in buttons){
   string name=b.Cached.Name??"";
   if(Named(UnmuteLabels,name))return b;
  }
 }
 return null;}
 static bool IsPlayerMuted(IntPtr h){
 if(h==IntPtr.Zero)return false;
 try{
  uint pid;GetWindowThreadProcessId(h,out pid);
  using(var p=Process.GetProcessById((int)pid))if(p.ProcessName!="chrome")return false;
  var scope=GetPlayerBar(h)??AutomationElement.FromHandle(h);
  if(FindUnmuteButton(scope)!=null)return true;
  var filter=new OrCondition(new PropertyCondition(AutomationElement.AutomationIdProperty,"volume-slider"),
   new PropertyCondition(AutomationElement.ClassNameProperty,"expand-volume-slider style-scope ytmusic-player-bar"));
  var slider=scope.FindFirst(TreeScope.Descendants,filter);
  object r;
  if(slider!=null&&PlayerScope(slider.Current.ClassName)&&slider.TryGetCurrentPattern(RangeValuePattern.Pattern,out r)){
   var range=(RangeValuePattern)r;
   if(range.Current.Minimum==0&&range.Current.Maximum==100&&Math.Round(range.Current.Value)<=0)return true;
  }
 }catch{}
 return false;}
 static bool UnmutePlayer(IntPtr h){
 if(h==IntPtr.Zero)return false;
 lock(playerAudioLock){
  Action close=null;
  try{
   uint pid;GetWindowThreadProcessId(h,out pid);
   using(var p=Process.GetProcessById((int)pid))if(p.ProcessName!="chrome")return false;
   var root=AutomationElement.FromHandle(h);
   var btn=FindUnmuteButton(root);
   if(btn==null){
    var group=root.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.ClassNameProperty,"expand-button style-scope ytmusic-player-bar"));
    if(group!=null){
     var b=group.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button));
     object pattern;
     if(b!=null){
      if(b.TryGetCurrentPattern(TogglePattern.Pattern,out pattern)){
       var toggle=(TogglePattern)pattern;
       if(toggle.Current.ToggleState==ToggleState.Off){toggle.Toggle();close=()=>{if(toggle.Current.ToggleState==ToggleState.On)toggle.Toggle();};}
      }else if(b.TryGetCurrentPattern(ExpandCollapsePattern.Pattern,out pattern)){
       var ec=(ExpandCollapsePattern)pattern;
       if(ec.Current.ExpandCollapseState==ExpandCollapseState.Collapsed){ec.Expand();close=()=>ec.Collapse();}
      }
      for(int i=0;i<6&&btn==null;i++){System.Threading.Thread.Sleep(50);btn=FindUnmuteButton(root);}
     }
    }
   }
   object invoke;
   if(btn!=null&&btn.Current.IsEnabled&&btn.TryGetCurrentPattern(InvokePattern.Pattern,out invoke)){
    ((InvokePattern)invoke).Invoke();
    System.Threading.Thread.Sleep(80);
    return true;
   }
  }catch(Exception ex){LogMedia("player-unmute",ex);}
  finally{if(close!=null)try{close();}catch{}}
  return false;
 }}
 static int ReadEffectiveVolume(IntPtr h,bool reveal){
 int mixer=ChromeLevel.Access(-1);
 if(h!=IntPtr.Zero){
  if(IsPlayerMuted(h))return 0;
  if(mixer<0){
   int pv=PlayerVolume(h,-1,reveal);
   if(pv>=0)return pv;
  }
 }
 return mixer;}
 static int WriteEffectiveVolume(IntPtr h,int value){
 if(value>0&&h!=IntPtr.Zero&&IsPlayerMuted(h))UnmutePlayer(h);
 int mixer=ChromeLevel.Access(value);
 if(mixer>=0)return mixer;
 return h!=IntPtr.Zero?PlayerVolume(h,value,true):-1;}
 static readonly object playerAudioLock=new object();
 static int PlayerVolume(IntPtr h,int value,bool reveal){
 if(h==IntPtr.Zero)return -1;
 lock(playerAudioLock){
 Action close=null;
 try{
 uint pid;GetWindowThreadProcessId(h,out pid);
 using(var p=Process.GetProcessById((int)pid))if(p.ProcessName!="chrome")return -1;
 var root=AutomationElement.FromHandle(h);
 var filter=new OrCondition(new PropertyCondition(AutomationElement.AutomationIdProperty,"volume-slider"),
 new PropertyCondition(AutomationElement.ClassNameProperty,"expand-volume-slider style-scope ytmusic-player-bar"));
 var slider=root.FindFirst(TreeScope.Descendants,filter);
 if(slider==null&&reveal){
 var group=root.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.ClassNameProperty,"expand-button style-scope ytmusic-player-bar"));
 if(group==null)return -1;
 var b=group.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button));
 object pattern;
 if(b==null)return -1;
 if(b.TryGetCurrentPattern(TogglePattern.Pattern,out pattern)){
 var toggle=(TogglePattern)pattern;
 if(toggle.Current.ToggleState==ToggleState.Off){toggle.Toggle();close=()=>{if(toggle.Current.ToggleState==ToggleState.On)toggle.Toggle();};}
 }else if(b.TryGetCurrentPattern(ExpandCollapsePattern.Pattern,out pattern)){
 var ec=(ExpandCollapsePattern)pattern;
 if(ec.Current.ExpandCollapseState==ExpandCollapseState.Collapsed){ec.Expand();close=()=>ec.Collapse();}
 }
 for(int i=0;i<8&&slider==null;i++){System.Threading.Thread.Sleep(50);slider=root.FindFirst(TreeScope.Descendants,filter);}
 }
 object r;
 if(slider==null||!PlayerScope(slider.Current.ClassName)||!slider.TryGetCurrentPattern(RangeValuePattern.Pattern,out r))return -1;
 var range=(RangeValuePattern)r;
 if(range.Current.Minimum!=0||range.Current.Maximum!=100)return -1;
 if(value>=0&&value<=100&&!range.Current.IsReadOnly){
 range.SetValue(value);System.Threading.Thread.Sleep(90);}
 return (int)Math.Round(range.Current.Value);
 }catch(Exception ex){LogMedia("player-volume",ex);return -1;}
 finally{if(close!=null)try{close();}catch{}}
 }}


 int vol=-1;
  int queuedVolume=-1;
 bool adjusting;
 async void SetVolume(int value){
 volumeVersion++;vol=value;queuedVolume=value;RenderGlass();
 if(adjusting)return;
 adjusting=true;
 try{
 while(queuedVolume>=0&&!IsDisposed){
 int next=queuedVolume;queuedVolume=-1;
 int actual=await System.Threading.Tasks.Task.Run(()=>WriteEffectiveVolume(Locate(),next));
 if(queuedVolume<0&&!IsDisposed&&actual!=vol){vol=actual;RenderGlass();}
 if(queuedVolume>=0)await System.Threading.Tasks.Task.Delay(15);
 }
 }finally{adjusting=false;}}
 int volumeVersion;
 void ReadVolume(){RefreshPlayerVolume(false);}
 async void RefreshPlayerVolume(bool reveal){if(adjusting||busy)return;int id=++volumeVersion;var h=Locate();
 int level=await System.Threading.Tasks.Task.Run(()=>ReadEffectiveVolume(h,reveal));
 if(id==volumeVersion&&!IsDisposed&&level!=vol&&(level>=0||reveal)){vol=level;RenderGlass();}}
 static bool VolumeHit(Point p){return p.X>=232&&p.X<=305&&p.Y>=67&&p.Y<=85;}
 void SetLevel(int x){
 int v=Math.Max(0,Math.Min(100,(int)Math.Round((x-233)/0.67)));
 if(vol!=v)SetVolume(v);}
 protected override void OnMouseWheel(MouseEventArgs e){
 if(expanded&&!game&&VolumeHit(Logical(e).Location)&&vol>=0){SetVolume(Math.Max(0,Math.Min(100,vol+Math.Sign(e.Delta)*3)));}else base.OnMouseWheel(e);}
 protected override CreateParams CreateParams{get{var cp=base.CreateParams;cp.ExStyle|=0x80000|WS_EX_NOACTIVATE;return cp;}}
 [DllImport("user32.dll",SetLastError=true)]static extern bool UpdateLayeredWindow(IntPtr h,IntPtr dest,ref Point loc,ref Size size,IntPtr src,ref Point origin,int key,ref int blend,int flags);
 [DllImport("gdi32.dll")]static extern IntPtr CreateCompatibleDC(IntPtr h);
 [DllImport("gdi32.dll")]static extern IntPtr SelectObject(IntPtr h,IntPtr obj);
 [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr obj);
 [DllImport("gdi32.dll")]static extern bool DeleteDC(IntPtr h);
 Bitmap layer;
 string layerTitle,layerArtist;
 Image layerCover;
 int layerTheme,layerFlash;
 bool layerPin,layerPlaying;
 void DropLayer(){if(layer!=null)layer.Dispose();layer=null;layerCover=null;}
 bool ValidLayer(){return expanded&&layer!=null&&layer.Width==Width*2&&layer.Height==Height*2&&layerTitle==title&&layerArtist==artist&&layerCover==cover&&layerTheme==theme&&layerFlash==flash&&layerPin==fixedPlace&&layerPlaying==playing;}
 void CacheLayer(Bitmap b){
 DropLayer();layer=(Bitmap)b.Clone();layerTitle=title;layerArtist=artist;layerCover=cover;layerTheme=theme;layerFlash=flash;layerPin=fixedPlace;layerPlaying=playing;}
 bool renderQueued;
 void RenderGlass(){
 if(!IsHandleCreated||IsDisposed||!Visible||renderQueued)return;
 renderQueued=true;
 BeginInvoke((Action)(()=>{renderQueued=false;DrawGlass();}));}
 void DrawGlass(){
 if(!IsHandleCreated||IsDisposed||!Visible)return;
 using(var bmp=Glass())if(!Present(Handle,Location,bmp,expanded?255:IdleOpacity))Text="Glass error "+Marshal.GetLastWin32Error();}
 static bool Present(IntPtr hwnd,Point pos,Bitmap bmp,int alpha){
 var dc=CreateCompatibleDC(IntPtr.Zero);var bits=bmp.GetHbitmap(Color.FromArgb(0));var old=SelectObject(dc,bits);
 try{var size=bmp.Size;var zero=Point.Empty;int blend=0x01000000|(alpha<<16);
 return UpdateLayeredWindow(hwnd,IntPtr.Zero,ref pos,ref size,dc,ref zero,0,ref blend,2);}
 finally{SelectObject(dc,old);DeleteObject(bits);DeleteDC(dc);}}
 static GraphicsPath Round(float x,float y,float w,float h,float radius){
 var p=new GraphicsPath();float d=radius*2;
 p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);
 p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;}
 static Color A(int a,int rgb){return Color.FromArgb(a,Color.FromArgb(rgb));}
 void Lens(Graphics g,float x,float y,float w,float h,float radius,int alpha){
 using(var path=Round(x,y,w,h,radius))
 using(var fill=new LinearGradientBrush(new RectangleF(x,y,w,h),A(alpha,upper[theme]),A(alpha,lower[theme]),90f))
 using(var shine=new LinearGradientBrush(new RectangleF(x,y,w,h),A(58,0xffffff),A(1,0xffffff),90f))
 using(var rim=new LinearGradientBrush(new RectangleF(x,y,w,h),Color.White,Color.White,32f)){
 g.FillPath(fill,path);shine.SetBlendTriangularShape(0f,.72f);g.FillPath(shine,path);
 rim.InterpolationColors=new ColorBlend{Positions=new float[]{0,.15f,.45f,.72f,1},Colors=new[]{A(236,0xffffff),A(130,0xeaf8ff),A(50,0xc2d4e8),A(90,0xdecfff),A(220,0xe4ffff)}};
 using(var p=new Pen(rim,1.05f))g.DrawPath(p,path);
 using(var hl=new Pen(A(84,0xffffff),.8f))g.DrawArc(hl,x+1,y+1,radius*2-2,radius*2-2,190,74);
 }}
 void LabelGlass(Graphics g,string str,float x,float y,float w,float size,bool bold,int alpha){
 using(var font=new Font(bold?"Segoe UI Semibold":"Segoe UI",size,FontStyle.Regular,GraphicsUnit.Pixel))
 using(var format=new StringFormat{Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap,LineAlignment=StringAlignment.Center})
 using(var shadow=new SolidBrush(A(145,0x060818)))
 using(var ink=new SolidBrush(A(alpha,0xffffff))){
 g.DrawString(str,font,shadow,new RectangleF(x,y+1,w,19),format);
 g.DrawString(str,font,ink,new RectangleF(x,y,w,19),format);}}
 void Slider(Graphics g,int left,int right,double value,bool active){
 float px=left+(float)(value*(right-left));
 using(var track=Round(left-2,73.5f,right-left+4,5,2.5f))
 using(var dim=new SolidBrush(A(65,0xe2ebff)))g.FillPath(dim,track);
 using(var lit=new Pen(A(242,0xe7f5ff),5)){lit.StartCap=LineCap.Round;g.DrawLine(lit,left,76,px,76);}
 if(active){using(var shade=new SolidBrush(A(95,0x142235)))g.FillEllipse(shade,px-6,71,12,12);
 g.FillEllipse(Brushes.White,px-5,71,10,10);}}
 Bitmap Glass(){
 int w=Width,h=Height;
 var bmp=new Bitmap(w,h,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
 bool reuse=ValidLayer();
 using(var big=reuse?(Bitmap)layer.Clone():new Bitmap(w*2,h*2,System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
 using(var g=Graphics.FromImage(big)){
 g.ScaleTransform(2f*w/(expanded?316:198),2f*h/(expanded?96:48));g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
 g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
 if(!reuse){
 Lens(g,1,1,expanded?314:196,expanded?94:46,expanded?23:18,expanded?192:IdleGlass);
 int x=expanded?9:7,y=expanded?7:6;
 using(var tile=Round(x,y,36,36,12)){
 if(cover!=null){
 using(var texture=new TextureBrush(cover,WrapMode.Clamp)){texture.TranslateTransform(x,y);texture.ScaleTransform(36f/cover.Width,36f/cover.Height);g.FillPath(texture,tile);}
 }else{
 if(source.Length>0){Lens(g,x,y,36,36,12,80);using(var bar=new Pen(Color.White,2.5f)){bar.StartCap=bar.EndCap=LineCap.Round;for(int k=-2;k<=2;k++){int len=k==0?8:Math.Abs(k)==1?5:2;g.DrawLine(bar,x+18+4*k,y+18-len,x+18+4*k,y+18+len);}}}else{
 using(var grad=new LinearGradientBrush(new Rectangle(x,y,36,36),A(255,0xff8fa7),A(255,0xe32461),65f))g.FillPath(grad,tile);
 g.FillPolygon(Brushes.White,new[]{new Point(x+14,y+10),new Point(x+14,y+26),new Point(x+26,y+18)});}}
 using(var p=new Pen(A(120,0xffffff),.8f))g.DrawPath(p,tile);}
 LabelGlass(g,title,expanded?50:48,expanded?6:5,expanded?(SpotifyApp?124:98):(game?118:141),14,true,255);
 LabelGlass(g,artist,expanded?50:48,expanded?23:22,expanded?(SpotifyApp?124:98):(game?118:141),12,false,216);
 if(expanded){
 var header=g.Save();
 g.TranslateTransform(216,25);g.ScaleTransform(26f/38,26f/38);g.TranslateTransform(-213,-25);
 Lens(g,197,9,32,32,16,38);
 using(var cog=new Pen(Color.White,1.6f)){
 cog.LineJoin=LineJoin.Round;
 var points=new PointF[32];
 for(int j=0;j<32;j++){
 double angle=j*Math.PI/16-Math.PI/32;
 double radius=j%4<2?8.7:6.55;
 points[j]=new PointF(213+(float)(Math.Cos(angle)*radius),25+(float)(Math.Sin(angle)*radius));}
 g.DrawPolygon(cog,points);g.DrawEllipse(cog,210,22,6,6);}
 Lens(g,235,9,32,32,16,fixedPlace?150:38);
 using(var pinPen=new Pen(fixedPlace?A(255,0x82ffdd):Color.White,1.6f)){
 pinPen.StartCap=pinPen.EndCap=LineCap.Round;
 g.DrawLine(pinPen,246,18,256,18);
 g.DrawLines(pinPen,new Point[]{new Point(248,18),new Point(248,23),new Point(245,27),new Point(257,27),new Point(254,23),new Point(254,18)});
 g.DrawLine(pinPen,251,27,251,33);}
 Lens(g,273,9,32,32,16,38);
 using(var p=new Pen(Color.White,1.7f)){p.EndCap=LineCap.Round;g.DrawEllipse(p,282,18,11,11);g.DrawLine(p,292,28,297,33);}
 g.Restore(header);
 Lens(g,280.5f,11.5f,27,27,13.5f,55);
 using(var tint=new SolidBrush(A(90,0xd83152)))g.FillEllipse(tint,281,12,26,26);
 using(var cross=new Pen(Color.White,1.9f)){cross.StartCap=cross.EndCap=LineCap.Round;
 g.DrawLine(cross,289.5f,20.5f,298.5f,29.5f);g.DrawLine(cross,298.5f,20.5f,289.5f,29.5f);}
 g.TranslateTransform(0,3);Lens(g,37,50,32,32,16,64);
 using(var b=new LinearGradientBrush(new Rectangle(38,51,30,30),Color.White,A(230,0xcde4fc),70f))g.FillEllipse(b,39,52,28,28);
 using(var ink=new SolidBrush(A(255,0x212a39))){
 if(playing){foreach(int cx in new[]{48,55})using(var bar=Round(cx,60,3.6f,12,1.6f))g.FillPath(ink,bar);}
 else g.FillPolygon(ink,new[]{new Point(49,59),new Point(49,73),new Point(60,66)});}
 foreach(int d in new[]{-1,1}){int cx=53+d*33;if(flash==d)Lens(g,cx-14,52,28,28,14,155);g.FillPolygon(Brushes.White,new[]{new Point(cx-5*d,60),new Point(cx-5*d,72),new Point(cx+4*d,66)});g.FillRectangle(Brushes.White,cx+5*d-1,60,2,12);}
 g.TranslateTransform(0,-3);CacheLayer(big);}
 }
 if(expanded){
 PaintRatings(g);
 LabelGlass(g,duration>0?Stamp(elapsed)+" / "+Stamp(duration):"— / —",108,48,112,11,true,235);
 LabelGlass(g,vol<0?"—":"%"+vol,253,48,52,11,true,235);
 using(var stroke=new Pen(A(220,0xffffff),1.3f)){
 g.FillPolygon(Brushes.White,new[]{new Point(233,56),new Point(236,56),new Point(241,52),new Point(241,63),new Point(236,59),new Point(233,59)});
 g.DrawArc(stroke,239,54,6,7,-55,110);g.DrawArc(stroke,237,51,11,13,-49,98);}
 using(var line=new Pen(A(53,0xffffff),1))g.DrawLine(line,222,53,222,82);
 Slider(g,110,211,duration>0?elapsed/duration:0,canSeek);
 Slider(g,233,300,Math.Max(0,vol)/100.0,vol>=0);}
 if(game){using(var p=new Pen(A(255,0x92ffe2),1.7f)){g.DrawArc(p,173,16,8,10,180,180);g.DrawRectangle(p,171,21,12,10);g.DrawLine(p,177,25,177,27);}}
 using(var output=Graphics.FromImage(bmp)){output.InterpolationMode=InterpolationMode.HighQualityBicubic;output.PixelOffsetMode=PixelOffsetMode.Half;output.DrawImage(big,0,0,w,h);}
 }return bmp;}
}
