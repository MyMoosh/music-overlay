using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Automation;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows.Forms;
partial class Mini {
 const string SaveLabels="Add to Liked Songs|Beğenilen Şarkılar'a ekle|Beğenilen Şarkılar’a ekle|Save to Your Library|Kitaplığına kaydet|Zur Lieblingssongs-Liste hinzufügen|Añadir a Canciones que te gustan|Ajouter aux Titres likés|Aggiungi ai brani che ti piacciono";
 const string RemoveLabels="Remove from Liked Songs|Beğenilen Şarkılar'dan kaldır|Beğenilen Şarkılar’dan kaldır|Remove from Your Library|Kitaplığından kaldır";
 const string SavedLabels="Added to Liked Songs|Saved to Your Library|Beğenilen Şarkılar'a eklendi|Beğenilen Şarkılar’a eklendi";
 const string PlaylistLabels="Add to playlist|Edit playlists|Çalma listesine ekle|Çalma listelerini düzenle|Zu Playlist hinzufügen|Añadir a lista|Ajouter à une playlist|Aggiungi alla playlist|Adicionar à playlist";
 const string LikedCheckLabels="Liked Songs|Beğenilen Şarkılar|Lieblingssongs|Canciones que te gustan|Titres likés|Brani che ti piacciono|Músicas Curtidas";
 const string DoneLabels="Done|Bitti|Tamam|Save|Kaydet|Fertig|Listo|Terminé|Fine|Concluído";
 const string CancelLabels="Cancel|İptal|Abbrechen|Cancelar|Annuler|Annulla";
 const string Likes="Beğen|Like|Beğeniyi kaldır|Unlike|Remove like|J'aime|Me gusta|Gefällt mir|Mi piace";
 const string Dislikes="Beğenme|Dislike|Beğenmeyi kaldır|Remove dislike|Je n'aime pas|No me gusta|Gefällt mir nicht|Non mi piace";
 static bool Named(string labels,string name){
 foreach(var s in labels.Split('|'))if(String.Equals(name,s,StringComparison.OrdinalIgnoreCase))return true;
 return false;}
 static int RatingAt(Point p,bool spotify){
 if(p.Y<8||p.Y>42)return 0;
 if(p.X>=177&&p.X<203)return spotify?1:-1;
 return !spotify&&p.X>=151&&p.X<177?1:0;}
 class RatingData {
 public int up=-1,down=-1;
 public bool sent;
 }
 static bool HasSong(AutomationElement group,string song){
 if(group==null||String.IsNullOrWhiteSpace(song))return false;
 string target=song.Trim();
 if((group.Current.Name??"").IndexOf(target,StringComparison.OrdinalIgnoreCase)>=0)return true;
 return group.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.NameProperty,target,PropertyConditionFlags.IgnoreCase))!=null;}
 static bool IsSpotifyRating { get {return SpotifyApp;} }
 static readonly object barCacheLock=new object();
 static IntPtr barCacheHwnd;
 static AutomationElement barCacheElement;
 static AutomationElement GetPlayerBar(IntPtr h,bool forceRefresh=false){
 if(IsSpotifyRating||h==IntPtr.Zero)return null;
 lock(barCacheLock){
  if(!forceRefresh&&barCacheHwnd==h&&barCacheElement!=null){
   try{var _=barCacheElement.Current.ControlType;return barCacheElement;}
   catch{barCacheElement=null;barCacheHwnd=IntPtr.Zero;}
  }
 }
 try{
  var root=AutomationElement.FromHandle(h);
  var bar=root.FindFirst(TreeScope.Descendants,new AndCondition(
   new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.ToolBar),
   new PropertyCondition(AutomationElement.ClassNameProperty,"style-scope ytmusic-app")));
  lock(barCacheLock){barCacheHwnd=h;barCacheElement=bar;}
  return bar;
 }catch{return null;}
 }
 static bool CurrentRatingTitle(AutomationElement root,string song){
 string target=(song??"").Trim();
 if(target.Length==0)return false;
 var bar=root.FindFirst(TreeScope.Descendants,new OrCondition(
  new PropertyCondition(AutomationElement.ClassNameProperty,"title style-scope ytmusic-player-bar"),
  new PropertyCondition(AutomationElement.ClassNameProperty,"title style-scope ytmusic-player-controls")));
 if(bar!=null){
  string actual=(bar.Current.Name??"").Trim();
  if(actual.Length>0&&String.Equals(actual,target,StringComparison.OrdinalIgnoreCase))return true;
 }
 var labels=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.NameProperty,target,PropertyConditionFlags.IgnoreCase));
 foreach(AutomationElement item in labels){
 string css=" "+item.Current.ClassName+" ";
 if(css.Contains(" title ")&&(css.Contains(" ytmusic-player-bar ")||css.Contains(" ytmusic-player-controls ")))return true;}
 return false;}
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool SetLayeredWindowAttributes(IntPtr h,uint key,byte alpha,uint flags);
 static RatingData GetRating(IntPtr h,IntPtr overlayHandle,string song,int action,Func<bool> valid){
 bool skipDirect=action!=0&&h!=IntPtr.Zero&&(!IsWindowVisible(h)||IsIconic(h));
 var data=skipDirect?new RatingData():ReadButtons(h,song,action,valid);
 if(action==0||data.sent||h==IntPtr.Zero)return data;
 if(!IsSpotifyRating&&(action==1?data.up:data.down)>=0)return data;
 // Compact, occluded or hidden player prevents toggles/popovers from rendering in UIA.
 // Temporarily lay out unoccluded with alpha=0 + click-through so nothing flashes on screen and focus is never stolen.
 try{
 uint pid;GetWindowThreadProcessId(h,out pid);
 using(var app=Process.GetProcessById((int)pid))
  if(!String.Equals(app.ProcessName,IsSpotifyRating?"Spotify":"chrome",StringComparison.OrdinalIgnoreCase))return data;
 bool wasHidden=!IsWindowVisible(h),wasIconic=IsIconic(h),wasZoomed=IsZoomed(h);
 BoundsData rect;if(!GetWindowRect(h,out rect))return data;
 int w=rect.r-rect.l,height=rect.b-rect.t;
 int origEx=GetWindowLong(h,-20);
 bool wasTop=(origEx&8)!=0;
 var work=Screen.FromHandle(overlayHandle!=IntPtr.Zero?overlayHandle:h).WorkingArea;
 uint dpi=Math.Max(96u,GetDpiForWindow(h));
 int wide=IsSpotifyRating?Math.Max(w,Math.Min(work.Width,(int)Math.Ceiling(640*dpi/96.0))):Math.Min(work.Width,(int)Math.Ceiling(1100*dpi/96.0));
 int targetH=Math.Max(height,Math.Min(work.Height,(int)Math.Ceiling(520*dpi/96.0)));
 int targetX=wasHidden||wasIconic?work.Left+Math.Max(0,(work.Width-wide)/2):Math.Max(work.Left,Math.Min(rect.l,work.Right-wide));
 int targetY=wasHidden||wasIconic?work.Top+Math.Max(0,(work.Height-targetH)/2):Math.Max(work.Top,Math.Min(rect.t,work.Bottom-targetH));
 if(!valid())return data;
 bool layered=false;
 try{
  SetWindowLong(h,-20,origEx|0x80000|0x20); // WS_EX_LAYERED | WS_EX_TRANSPARENT
  SetLayeredWindowAttributes(h,0,0,2);       // LWA_ALPHA = 0 (completely invisible)
  layered=true;
  if(wasIconic||wasHidden)ShowWindow(h,4);   // SW_SHOWNOACTIVATE
  IntPtr insertAfter=overlayHandle!=IntPtr.Zero?overlayHandle:new IntPtr(-1);
  if(IsSpotifyRating&&!wasHidden&&!wasIconic){
   SetWindowPos(h,insertAfter,0,0,0,0,0x0001|0x0002|0x0010|0x0040); // keep exact pos/size, bring unoccluded invisibly
  }else{
   SetWindowPos(h,insertAfter,targetX,targetY,wide,targetH,0x0010|0x0040); // SWP_NOACTIVATE | SWP_SHOWWINDOW
  }
  for(int i=0;i<10&&valid();i++){
   System.Threading.Thread.Sleep(120);
   data=ReadButtons(h,song,action,valid);
   if(data.sent){
    int expectedUp=data.up,expectedDown=data.down;
    for(int wait=0;wait<5&&valid();wait++){
     System.Threading.Thread.Sleep(100);
     var after=ReadButtons(h,song,0,valid);
     if((action==1&&after.up==expectedUp)||(action==-1&&after.down==expectedDown)){after.sent=true;return after;}
    }
    return data;}
   if(!IsSpotifyRating&&(action==1?data.up:data.down)>=0)break;
  }
 }finally{
  uint current;
  if(GetWindowThreadProcessId(h,out current)!=0&&current==pid){
   if(wasHidden){
    ShowWindow(h,0);
    SetWindowPos(h,new IntPtr(-2),rect.l,rect.t,w,height,0x0010);
   }else if(wasIconic){
    ShowWindow(h,6);
   }else if(wasZoomed){
    ShowWindow(h,3);
   }else if(IsSpotifyRating){
    SetWindowPos(h,wasTop?new IntPtr(-1):new IntPtr(-2),0,0,0,0,0x0001|0x0002|0x0010);
   }else{
    SetWindowPos(h,wasTop?new IntPtr(-1):new IntPtr(-2),rect.l,rect.t,w,height,0x0010);
   }
   if(layered){
    SetLayeredWindowAttributes(h,0,255,2);
    SetWindowLong(h,-20,origEx);
   }
   if(overlayHandle!=IntPtr.Zero)SetWindowPos(overlayHandle,new IntPtr(-1),0,0,0,0,0x13);
  }
 }
 }catch(Exception ex){LogMedia("rating-layout",ex);}
 return data;}
 static bool InvokeNamedButton(AutomationElement root,string labels){
 var buttons=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button));
 foreach(string target in labels.Split('|')){
  foreach(AutomationElement b in buttons){
   string n=b.Current.Name??"";
   object inv;
   if(String.Equals(n,target,StringComparison.OrdinalIgnoreCase)&&b.Current.IsEnabled&&b.TryGetCurrentPattern(InvokePattern.Pattern,out inv)){
    ((InvokePattern)inv).Invoke();return true;
   }
  }
 }
 return false;}
 static AutomationElement FindLikedCheckbox(AutomationElement root){
 var boxes=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.CheckBox));
 foreach(AutomationElement cb in boxes){
  string n=cb.Current.Name??"";
  if(Named(LikedCheckLabels,n))return cb;
 }
 return null;}
 static bool TriggerButton(AutomationElement button){
 object pat;
 if(button.TryGetCurrentPattern(ExpandCollapsePattern.Pattern,out pat)){
  var ec=(ExpandCollapsePattern)pat;
  if(ec.Current.ExpandCollapseState==ExpandCollapseState.Collapsed){ec.Expand();return true;}
  return true;
 }
 if(button.TryGetCurrentPattern(InvokePattern.Pattern,out pat)){((InvokePattern)pat).Invoke();return true;}
 return false;}
 static RatingData ReadButtons(IntPtr h,string song,int action,Func<bool> valid){
 var result=new RatingData();
 if(h==IntPtr.Zero||String.IsNullOrWhiteSpace(song))return result;
 try{
 uint pid;GetWindowThreadProcessId(h,out pid);
 using(var p=Process.GetProcessById((int)pid))
 if(!String.Equals(p.ProcessName,SpotifyApp?"Spotify":"chrome",StringComparison.OrdinalIgnoreCase))return result;
 var root=AutomationElement.FromHandle(h);
 var scope=IsSpotifyRating?root:(GetPlayerBar(h)??root);
 var cache=new CacheRequest();cache.Add(AutomationElement.NameProperty);
 var walker=TreeWalker.ControlViewWalker;
 Func<AutomationElement,bool> scan=targetRoot=>{
  using(cache.Activate()){
  var buttons=targetRoot.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button));
  foreach(AutomationElement button in buttons){
  var name=button.Cached.Name??"";
  if(IsSpotifyRating){
  bool add=Named(SaveLabels,name),remove=Named(RemoveLabels,name),playlist=Named(PlaylistLabels,name),savedLabel=Named(SavedLabels,name);
  if(!add&&!remove&&!playlist&&!savedLabel)continue;
  var parent=walker.GetParent(button);
  var area=parent==null?null:walker.GetParent(parent);
  if(area==null||area.Current.AutomationId=="main"||(!HasSong(parent,song)&&!HasSong(area,song)))continue;
  var bounds=root.Current.BoundingRectangle;var pos=button.Current.BoundingRectangle;
  if(!bounds.IsEmpty&&!pos.IsEmpty&&(pos.Top<bounds.Top+bounds.Height*.65||pos.Left>bounds.Left+bounds.Width*.60))continue;
  string css=button.Current.ClassName??"";
  bool isSaved=remove||savedLabel||(playlist&&css.IndexOf("bright-accent",StringComparison.OrdinalIgnoreCase)>=0);
  result.up=isSaved?1:0;
  if(action==1&&button.Current.IsEnabled&&button.Current.Name==name&&(HasSong(parent,song)||HasSong(area,song))&&valid()){
   if(add||remove){
    if(TriggerButton(button)){result.sent=true;result.up=add?1:0;}
   }else if(TriggerButton(button)){
    AutomationElement cb=null;
    for(int i=0;i<8&&cb==null;i++){System.Threading.Thread.Sleep(70);cb=FindLikedCheckbox(root);}
    if(cb!=null){
     object tp;
     if(cb.TryGetCurrentPattern(TogglePattern.Pattern,out tp)){
      var toggle=(TogglePattern)tp;
      bool wantOn=!isSaved;
      bool isOn=toggle.Current.ToggleState==ToggleState.On;
      if(isOn!=wantOn){toggle.Toggle();System.Threading.Thread.Sleep(150);}
      bool committed=false;
      for(int d=0;d<4&&!committed;d++){
       if(d>0)System.Threading.Thread.Sleep(70);
       committed=InvokeNamedButton(root,DoneLabels);
      }
      if(!committed)InvokeNamedButton(root,CancelLabels);
      if(committed){result.sent=true;result.up=wantOn?1:0;}
     }else{InvokeNamedButton(root,CancelLabels);}
    }else{
     // One-click add without opening popover
     string afterCss=button.Current.ClassName??"";
     bool nowSaved=afterCss.IndexOf("bright-accent",StringComparison.OrdinalIgnoreCase)>=0||Named(SavedLabels,button.Current.Name??"")||Named(RemoveLabels,button.Current.Name??"");
     if(nowSaved!=isSaved){result.sent=true;result.up=nowSaved?1:0;}
    }
   }
  }
  return true;
  }else{
  int dir=Named(Likes,name)?1:Named(Dislikes,name)?-1:0;
  if(dir==0)continue;
  var parent=walker.GetParent(button);
  bool match=false;
  for(int depth=0;depth<3&&parent!=null;depth++){
  var css=" "+parent.Current.ClassName+" ";
  if(css.Contains(" ytmusic-player-bar ")||css.Contains(" ytmusic-player-controls ")){match=true;break;}
  parent=walker.GetParent(parent);}
  if(!match)continue;
  object pattern;
  if(!button.TryGetCurrentPattern(TogglePattern.Pattern,out pattern))continue;
  var toggle=(TogglePattern)pattern;
  int state=toggle.Current.ToggleState==ToggleState.On?1:0;
  if(dir==1)result.up=state;else result.down=state;
  if(action==dir&&button.Current.IsEnabled&&CurrentRatingTitle(targetRoot,song)&&button.Current.Name==name&&valid()){
  toggle.Toggle();result.sent=true;return true;}
  }
  }
  }
  return false;
 };
 if(!scan(scope)&&!IsSpotifyRating&&action!=0&&scope!=root&&result.up<0&&result.down<0)scan(root);
 }catch(Exception ex){LogMedia("rating",ex);}
 return result;}
 RatingData rating=new RatingData();
 string ratedSong="",ratedArtist="",pressedSong,pressedArtist;
 bool ratingBusy;
 int ratingRequest;
 string ratingMessage="";
 async void ReadRating(int action){
 if(!expanded||game||IsDisposed||source.Length==0||ratingBusy||waiting!=null||sending||scrub)return;
 string song=title,by=artist;
 int songRevision=revision;
 int id=++ratingRequest;
 if(action!=0)ratingBusy=true;
 try{
 var h=Locate();
 var self=Handle;
 Func<bool> valid=()=>!IsDisposed&&!game&&song==title&&by==artist&&id==ratingRequest&&(action==0||songRevision==revision);
 var data=await Task.Run(()=>GetRating(h,self,song,action,valid));
 if(!valid())return;
 if(action!=0){
 if(data.sent){
  if((action==1&&data.up<0)||(action==-1&&data.down<0)){
   await Task.Delay(300);
   if(!valid())return;
   var later=await Task.Run(()=>GetRating(h,self,song,0,valid));
   if(later.up>=0||later.down>=0)data=later;
  }
 }else{
 ratingMessage="Oynatıcıdan kontrol et";RenderGlass();await Task.Delay(1600);ratingMessage="";
 }}
 if(!valid())return;
 if(action!=0||data.up>=0||data.down>=0||ratedSong!=song||ratedArtist!=by)rating=data;
 ratedSong=song;ratedArtist=by;
 }catch(Exception ex){LogMedia("rating-read",ex);}
 finally{if(action!=0){ratingBusy=false;if(!IsDisposed)PositionButton();}if(!IsDisposed&&expanded){RenderGlass();if(action!=0&&(title!=song||artist!=by))RatingChanged();}}
 }
 void RatingChanged(){
 if(expanded&&!sending&&(title!=ratedSong||artist!=ratedArtist))ReadRating(0);}
 void PaintRatings(Graphics g){
 bool known=title==ratedSong&&artist==ratedArtist;
 DrawRating(g,SpotifyApp?190:164,1,known?rating.up:-1);
 if(!IsSpotifyRating)DrawRating(g,190,-1,known?rating.down:-1);
 if(ratingMessage.Length>0){
 using(var brush=new SolidBrush(A(250,0x362947)))g.FillRectangle(brush,48,23,157,21);
 LabelGlass(g,ratingMessage,50,24,155,11,true,255);}
 }
 void DrawRating(Graphics g,int x,int dir,int state){
 var transform=g.Save();g.TranslateTransform(x,25);
 Lens(g,-11.5f,-11.5f,23,23,11.5f,state==1?130:38);
 var color=state==1?A(255,SpotifyApp?0x62ffaf:dir==1?0x85ffe0:0xff98ab):A(ratingBusy?110:245,0xffffff);
 using(var path=new GraphicsPath())
 using(var pen=new Pen(color,1.35f))
 using(var fill=new SolidBrush(color)){
 pen.LineJoin=LineJoin.Round;
 if(IsSpotifyRating){
 path.AddBezier(0,6,-12,-2,-4,-10,0,-4);path.AddBezier(0,-4,4,-10,12,-2,0,6);
 }else{
 if(dir<0)g.RotateTransform(180);
 path.AddPolygon(new[]{new PointF(-3,5),new PointF(-3,-1),new PointF(0,-4),new PointF(1,-7),new PointF(2.5f,-6),new PointF(2,-2),new PointF(6,-2),new PointF(6,0),new PointF(4.5f,5)});
 g.DrawLine(pen,-5.5f,-1,-5.5f,5);}
 if(state==1)g.FillPath(fill,path);g.DrawPath(pen,path);
 }
 g.Restore(transform);}
}
