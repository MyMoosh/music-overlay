using System;
using System.Drawing;
using System.IO;
using Windows.Media.Control;
using S=Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
partial class Mini {
 static bool MatchesApp(string raw,bool spotify){
 string id=(raw??"").Trim().ToLowerInvariant();
 if(spotify)return id=="spotify"||id=="spotify.exe"||id.StartsWith("spotifypc.")||
 id.StartsWith("spotifyab.spotifymusic_")||id.EndsWith(@"\spotify.exe");
 return id.Contains("cinhimbnkkaeohfgghhklpknlkffjgod")||
 id.EndsWith("_crx_cinhimbnkkghhklpknlkffjgod")||id.Contains("youtubemusic")||id=="youtube music";
 }
 static int Priority(bool active,bool retained){return (active?2:0)+(retained?1:0);}
 static void LogMedia(string stage,Exception ex){
 try{
 string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),ApplicationName);
 Directory.CreateDirectory(dir);
 string path=Path.Combine(dir,"media.log");
 string line=DateTime.UtcNow.ToString("s")+"Z "+stage+" "+ex.GetType().Name+" "+ex.HResult.ToString("X8")+Environment.NewLine;
 if(File.Exists(path)&&new FileInfo(path).Length+line.Length+3>32768)File.WriteAllText(path,line);
 else File.AppendAllText(path,line);
 }catch{}
 }
 void SessionsUpdated(GlobalSystemMediaTransportControlsSessionManager sender,SessionsChangedEventArgs args){if(sender==manager)Post(SelectMusic);}
 void CurrentUpdated(GlobalSystemMediaTransportControlsSessionManager sender,CurrentSessionChangedEventArgs args){if(sender==manager)Post(SelectMusic);}
 void DisconnectMedia(){
    ++revision;
    var old=manager;manager=null;
    var target=session;session=null;
    if(old!=null){
       try{old.SessionsChanged-=SessionsUpdated;}catch{}
       try{old.CurrentSessionChanged-=CurrentUpdated;}catch{}
    }
    if(target!=null){
       try{target.MediaPropertiesChanged-=Info;}catch{}
       try{target.PlaybackInfoChanged-=State;}catch{}
       try{target.TimelinePropertiesChanged-=TimelineChanged;}catch{}
    }
 }
 async System.Threading.Tasks.Task RetryConnection(){
    if(!connecting){
       DisconnectMedia();
       if(source.Length>0)HoldTrack();
       var connection=ConnectMedia();
       await System.Threading.Tasks.Task.WhenAny(connection,System.Threading.Tasks.Task.Delay(1800));
    }
    if(!IsDisposed&&session==null)await TryFallbackTrack();
 }
 bool connecting;
 async System.Threading.Tasks.Task ConnectMedia(){
 if(connecting||IsDisposed)return;
 connecting=true;
 try{
 for(int delay=500;!IsDisposed;delay=Math.Min(delay*2,30000)){
 try{
 var m=await RunOp(GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
 if(IsDisposed)return;
 manager=m;
 m.SessionsChanged+=SessionsUpdated;
 m.CurrentSessionChanged+=CurrentUpdated;
 SelectMusic();
 if(manager!=null)return;
 }catch(Exception ex){DisconnectMedia();LogMedia("connect",ex);}
 await System.Threading.Tasks.Task.Delay(delay);
 }
 }finally{connecting=false;}
 }
 async void SelectMusic(){
 if(IsDisposed||manager==null)return;
 S next=null;int best=-1;
 try{
 foreach(var s in manager.GetSessions()){
 try{
 if(!MatchesApp(s.SourceAppUserModelId,SpotifyApp))continue;
 bool active=false;
 try{active=s.GetPlaybackInfo().PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;}
 catch(Exception ex){LogMedia("status",ex);}
 int score=Priority(active,s==session);
 if(score>best){best=score;next=s;}
 }catch(Exception ex){LogMedia("candidate",ex);}
 }
 if(next==null&&session==null&&source.Length==0)return;
 if(session!=next){
 if(session!=null){
 try{session.MediaPropertiesChanged-=Info;session.PlaybackInfoChanged-=State;session.TimelinePropertiesChanged-=TimelineChanged;}catch(Exception ex){LogMedia("detach",ex);}
 }
 session=next;
 if(session!=null){session.MediaPropertiesChanged+=Info;session.PlaybackInfoChanged+=State;session.TimelinePropertiesChanged+=TimelineChanged;}
 }
 RefreshSong();Playback();
 }catch(Exception ex){
 LogMedia("sessions",ex);DisconnectMedia();
 }
 if(manager==null)await ConnectMedia();
 }
 void TimelineChanged(S s,TimelinePropertiesChangedEventArgs a){
 Post(()=>{if(!IsDisposed&&expanded&&!scrub&&session==s){UpdateTime();RenderGlass();}});
 }
 async System.Threading.Tasks.Task<GlobalSystemMediaTransportControlsSessionMediaProperties> ReadMetadata(int version){
 foreach(int delay in new[]{0,70,160,350,800,1600}){
 if(delay!=0)await System.Threading.Tasks.Task.Delay(delay);
 if(IsDisposed||version!=revision||session==null)return null;
 try{
 var data=await RunOp(session.TryGetMediaPropertiesAsync());
 if(data!=null&&!String.IsNullOrWhiteSpace(data.Title))return data;
 }catch(Exception ex){LogMedia("metadata",ex);}
 }
 return null;
 }
 async System.Threading.Tasks.Task<bool> TryCover(GlobalSystemMediaTransportControlsSessionMediaProperties data,int i){
 try{
 var thumbnail=data.Thumbnail;if(thumbnail==null)return false;
 using(var stream=await RunOp(thumbnail.OpenReadAsync()))
 using(var reader=new Windows.Storage.Streams.DataReader(stream)){
 if(i!=revision||IsDisposed||stream.Size==0||stream.Size>5000000)return false;
 uint size=(uint)stream.Size;
 while(reader.UnconsumedBufferLength<size){
 if(await RunOp(reader.LoadAsync(size-reader.UnconsumedBufferLength))==0||i!=revision||IsDisposed)return false;}
 var bytes=new byte[size];reader.ReadBytes(bytes);
 if(ApplyCover(DecodeCover(bytes))){RenderGlass();return true;}
 }}catch(Exception ex){LogMedia("artwork",ex);}return false;}
 static Bitmap DecodeCover(byte[] bytes){
 using(var st=new MemoryStream(bytes)){
 try{using(var img=Image.FromStream(st))return new Bitmap(img,96,96);}
 catch(ArgumentException){
 st.Position=0;
 var image=new System.Windows.Media.Imaging.BitmapImage();
 image.BeginInit();image.CacheOption=System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
 image.DecodePixelWidth=96;image.DecodePixelHeight=96;image.StreamSource=st;image.EndInit();
 var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();
 encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(image));
 using(var png=new MemoryStream()){
 encoder.Save(png);png.Position=0;
 using(var img=Image.FromStream(png))return new Bitmap(img,96,96);}
 }}}
}
