using System;
using System.IO;
using System.Reflection;
class UpdateChecks {
 static Type app;
 static object Run(string name,params object[] args){
 return app.GetMethod(name,BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,args);}
 static void Check(bool result,string label){
 if(!result)throw new Exception(label);
 Console.WriteLine("PASS "+label);}
 static void Main(string[] args){
 var dir=Path.GetFullPath(args[0]);
 foreach(string id in new[]{"SpotifyOverlay","YouTubeMusicOverlay"}){
 string file=Path.Combine(dir,id+".exe");
 app=Assembly.LoadFile(file).GetType("Mini");
 var version=app.Assembly.GetName().Version;
 var old=new Version(1,3,1,0);
 string note=File.ReadAllText(Path.Combine(dir,id+".update"));
 object[] parameters={note,old,null};
 Check(version.Equals(Run("Verify",parameters)),id+" signature");
 var bytes=File.ReadAllBytes(file);
 Check(parameters[2].Equals(Run("Digest",bytes)),id+" hash");
 bytes[0]^=1;
 Check(!parameters[2].Equals(Run("Digest",bytes)),id+" modified payload");
 Check(Run("Verify",note,version,null)==null,"same release");
 Check(Run("Verify",note,new Version(99,0,0,0),null)==null,"downgrade");
 Check(Run("Verify",note.Replace(version.ToString(),"4.9.9.0"),old,null)==null,"forged version");
 string other=id=="SpotifyOverlay"?"YouTubeMusicOverlay":"SpotifyOverlay";
 Check(Run("Verify",File.ReadAllText(Path.Combine(dir,other+".update")),old,null)==null,"wrong product");
 var now=DateTime.UtcNow;
 Check(!(bool)Run("Due",now,now.AddMinutes(-30))&&(bool)Run("Due",now,now.AddHours(-1)),"periodic schedule");
 try{Run("Limited",new MemoryStream(new byte[20]),10);throw new Exception("size");}
 catch(TargetInvocationException ex){Check(ex.InnerException is InvalidDataException,"size cap");}
 string temp=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"))).FullName;
 string live=Path.Combine(temp,"test.bin"), backup=Path.Combine(temp,"backup.bin");
 try{
 app.GetField("InstallDir",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,temp);
 File.WriteAllText(live,"old");
 Run("StoreUpdate",live,new byte[]{42},backup);
 Check(File.ReadAllBytes(live)[0]==42&&File.ReadAllText(backup)=="old","atomic replacement");
 File.Replace(backup,live,null);
 Check(File.ReadAllText(live)=="old","restore backup");
 }finally{File.Delete(live);File.Delete(backup);Directory.Delete(temp);}
 }
 }
}
