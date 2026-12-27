using System;
using System.IO;
using System.Net;
using System.Text;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Windows.Forms;
[assembly:System.Reflection.AssemblyVersion("1.5.1.0")]
partial class Mini {
 const string ReleaseKey="<RSAKeyValue><Modulus>0vZMNQwzjkHO0EG6xeH6yZaD8Gd3mpiIOxC5c1XUbTnbYu3u3dOek7CkhWkAsdEj0cFxv5ycTRuMNlhRL2z9lggF9G5n1of7uZOWGvWv11bNGl9GgXqGnDn2Bbs5ouaeA5UHZ+OE8uiSCD63tIgjNE2zw98gYssEKr2ePD2VL4yr19unHt3nmqMYfiwx4C2Wam0RuUaw1GKUUsekPwpGSIYdMa8gz+M1zPrRWKkGS2PHW4iS/Bv6IpIBNMtGNsQjFIwuALUqT2qawKQ1OlpnvuB0xerQ7DdMG9h69xSwSfqkggRM4bk/mDEWZOJED6ppOUKQf7XVZN/nBPY49IxArma3bOx4u3pn4GmhegRgELBQzV/kI3D6xsp/YHL9iy7HxRUyxXJfCvGnDf0yBksz+wvkEFsYW+8U0ISLq5E+DVlYnfSuSIsE/k3y8ikf09sjfjU9qXCiOxk7ui0FYEceVWYSK3BwV5uJAhxjGQxm+1yOCF2EhX1UkbsPs4LtfqPF</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>";
 const string Feed="https://github.com/MyMoosh/music-overlay/releases/latest/download/";
 static readonly string InstallDir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs",ApplicationName);
 static readonly string Installed=Path.Combine(InstallDir,ApplicationName+".exe");
 static readonly string Pending=Path.Combine(InstallDir,"pending.exe");
 static readonly string Manifest=Path.Combine(InstallDir,"pending.update");
 static readonly string Previous=Path.Combine(InstallDir,"previous.exe");
 static readonly Version Current=typeof(Mini).Assembly.GetName().Version;
 static bool AtPath(string path){return String.Equals(Application.ExecutablePath,path,StringComparison.OrdinalIgnoreCase);}
 static bool SafeFolder(){
 for(var dir=new DirectoryInfo(InstallDir);dir!=null;dir=dir.Parent)
 if((dir.Attributes&FileAttributes.ReparsePoint)!=0)return false;
 return true;}
 static string Digest(byte[] data){
 using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(data)).Replace("-","");}
 static Version Verify(string note,Version current,out string hash){
 hash=null;
 if(note==null||note.Length>2048)return null;
 var parts=note.Trim().Split('|');
 Version version;
 if(parts.Length!=4||parts[0]!=ApplicationName||!Version.TryParse(parts[1],out version)||
 version.Revision<0||version<=current||parts[2].Length!=64)return null;
 try{
 using(var rsa=new RSACryptoServiceProvider(new CspParameters(24))){
 rsa.PersistKeyInCsp=false;
 rsa.FromXmlString(ReleaseKey);
 if(!rsa.VerifyData(Encoding.ASCII.GetBytes(String.Join("|",parts,0,3)),"SHA256",Convert.FromBase64String(parts[3])))return null;
 }
 hash=parts[2];return version;
 }catch(CryptographicException){return null;}catch(FormatException){return null;}
 }
 static byte[] Limited(Stream stream,int max){
 using(var output=new MemoryStream()){
 var buffer=new byte[16384];int n;
 while((n=stream.Read(buffer,0,buffer.Length))>0){
 if(output.Length+n>max)throw new InvalidDataException();
 output.Write(buffer,0,n);}
 return output.ToArray();}}
 static byte[] Fetch(string suffix,int max){
 var req=(HttpWebRequest)WebRequest.Create(Feed+ApplicationName+suffix);
 req.UserAgent="MusicOverlay/"+Current;req.Timeout=15000;req.ReadWriteTimeout=15000;
 req.MaximumAutomaticRedirections=4;
 using(var response=(HttpWebResponse)req.GetResponse()){
 if(response.ResponseUri.Scheme!="https"||response.StatusCode!=HttpStatusCode.OK)throw new InvalidDataException();
 using(var stream=response.GetResponseStream())return Limited(stream,max);}}
 static void StoreUpdate(string path,byte[] bytes,string backup){
 string temp=Path.Combine(InstallDir,Guid.NewGuid().ToString("N")+".tmp");
 using(var file=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
 file.Write(bytes,0,bytes.Length);file.Flush(true);}
 try{
 if(File.Exists(path)){
 if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException();
 File.Replace(temp,path,backup);
 }else File.Move(temp,path);
 }finally{if(File.Exists(temp))File.Delete(temp);}}
 static bool Due(DateTime now,DateTime last){return now<last||now-last>=TimeSpan.FromHours(1);}
 static bool DownloadUpdate(bool onStartup){
 if(!SafeFolder())return false;
 var stamp=Path.Combine(InstallDir,"update-check");
 if(!onStartup&&!Due(DateTime.UtcNow,File.GetLastWriteTimeUtc(stamp)))return false;
 StoreUpdate(stamp,new byte[0],null);
 ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
 var note=Fetch(".update",2048);
 string hash;
 var target=Verify(Encoding.ASCII.GetString(note),Current,out hash);
 if(target==null)return false;
 if(File.Exists(Pending)&&File.Exists(Manifest)){
  string stagedHash;
  try{
   if(Verify(ReadNote(),Current,out stagedHash)==target&&stagedHash==hash){
    using(var file=File.OpenRead(Pending))if(Digest(Limited(file,8388608))==hash)return true;
   }
  }catch{}
 }
 var data=Fetch(".exe",8388608);
 if(Digest(data)!=hash)throw new InvalidDataException();
 StoreUpdate(Pending,data,null);StoreUpdate(Manifest,note,null);
 return true;
 }
 static bool GameInFront(){
 var h=GetForegroundWindow();BoundsData r;
 if(h==IntPtr.Zero||h==GetShellWindow()||h==GetDesktopWindow()||IsIconic(h))return false;
 var origin=System.Drawing.Point.Empty;
 return GetClientRect(h,out r)&&ClientToScreen(h,ref origin)&&CoversDisplay(Screen.FromHandle(h).Bounds,origin,r.r,r.b);}
 async void ScheduleUpdates(bool silent=false){
 if(!AtPath(Installed))return;
 await Task.Delay(3000);
 bool startup=true;
 while(!IsDisposed){
 try{
 if(game||GameInFront()){await Task.Delay(60000);continue;}
 bool checkNow=startup;
 bool ready=await Task.Run(()=>DownloadUpdate(checkNow));
 startup=false;
 if(ready&&!IsDisposed&&!game&&!GameInFront()&&StartUpdate(silent)){Close();return;}
 }catch(Exception ex){LogMedia("update-check",ex);startup=false;}
 await Task.Delay(3600000);
 }}
 static Process LaunchUpdate(string exe,string args){
 return Process.Start(new ProcessStartInfo(exe,args){UseShellExecute=false,WorkingDirectory=InstallDir});}
 static string ReadNote(){
 using(var file=File.OpenRead(Manifest))return Encoding.ASCII.GetString(Limited(file,2048));}
 static bool StartUpdate(bool silent){
 if(!AtPath(Installed)||!File.Exists(Manifest)||!File.Exists(Pending))return false;
 try{
 if(!SafeFolder()||GameInFront())return false;
 string hash;
 if(Verify(ReadNote(),Current,out hash)==null)return false;
 using(var file=File.OpenRead(Pending)){
 if(Digest(Limited(file,8388608))!=hash||GameInFront())return false;
 using(var p=LaunchUpdate(Pending,"--apply-update "+Process.GetCurrentProcess().Id+(silent?" --background":"")))return p!=null;}
 }catch(Exception ex){LogMedia("update-start",ex);return false;}}
 static void ApplyUpdate(string[] args){
 if(!AtPath(Pending))return;
 bool replaced=false;
 string mode=Array.IndexOf(args,"--background")>=0?" --background":"";
 try{
 int pid;
 if(args.Length<2||!Int32.TryParse(args[1],out pid)||!SafeFolder())return;
 try{using(var parent=Process.GetProcessById(pid)){if(!parent.WaitForExit(10000))return;}}
 catch(ArgumentException){}
 var old=System.Reflection.AssemblyName.GetAssemblyName(Installed).Version;
 string hash;
 if(Verify(ReadNote(),old,out hash)!=Current)throw new InvalidDataException();
 byte[] data;
 using(var file=File.OpenRead(Pending))data=Limited(file,8388608);
 if(Digest(data)!=hash||GameInFront())throw new InvalidDataException();
 if(File.Exists(Previous))File.Delete(Previous);
 string signalName="Local\\MusicOverlayReady."+Guid.NewGuid().ToString("N");
 using(var signal=new EventWaitHandle(false,EventResetMode.ManualReset,signalName)){
 StoreUpdate(Installed,data,Previous);replaced=true;
 File.Delete(Manifest);
 using(var child=LaunchUpdate(Installed,"--updated "+signalName+mode)){
 for(int i=0;i<120;i++){
 if(signal.WaitOne(250))return;
 if(child.HasExited)throw new InvalidOperationException();}
 // An unresponsive process may still own the executable. Never terminate it.
 if(!child.HasExited){LogMedia("update-timeout",new TimeoutException());return;}
 throw new InvalidOperationException();
 }}
 }catch(Exception ex){
 LogMedia("update-apply",ex);
 try{
 if(replaced)File.Replace(Previous,Installed,null);
 LaunchUpdate(Installed,"--skip-update"+mode);
 }catch(Exception error){LogMedia("update-restore",error);}
 }}
 static void UpdateReady(string[] args){
 if(args.Length<2||args[0]!="--updated"||!args[1].StartsWith("Local\\MusicOverlayReady.",StringComparison.Ordinal))return;
 try{using(var signal=EventWaitHandle.OpenExisting(args[1]))signal.Set();}
 catch(Exception ex){LogMedia("update-ready",ex);}}
}
