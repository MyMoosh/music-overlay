using System;
using System.IO;
using System.Security.Cryptography;
public class Checks {
    class Interrupted : MemoryStream {
        bool sent; public override int Read(byte[] buffer,int offset,int count) {
            if(!sent){sent=true;buffer[offset]=1;return 1;}
            throw new IOException();
        }
    }
    static void Check(bool ok, string name) {
        if (!ok) throw new Exception(name);
        Console.WriteLine("PASS " + name);
    }
    public static void Run() {
        Check(ChromeInstall.Matches("music.youtube.com","Install YouTube Music"),"Chrome install button");
        Check(ChromeInstall.Matches("https://music.youtube.com/","YouTube Music uygulamasını yükle"),"Turkish Chrome");
        Check(!ChromeInstall.Matches("music.youtube.com.example.org","Install YouTube Music"),"reject unrelated domain");
        Check(!ChromeInstall.Matches("music.youtube.com","Install"),"ignore confirmation");
        string dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try {
            string file = Path.Combine(dir,"sample.txt");
            byte[] bytes = {1,2,3};
            string hash;
            using(var sha = SHA256.Create()) hash = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
            SafeInstall.Write(new MemoryStream(bytes),file,hash);
            Check(File.ReadAllBytes(file).Length == 3,"first install");
            File.WriteAllText(file,"old");
            try { SafeInstall.Write(new MemoryStream(new byte[]{4}),file,hash); throw new Exception(); }
            catch(InvalidDataException) {}
            Check(File.ReadAllText(file)=="old","corruption");
            try { SafeInstall.Write(new Interrupted(),file,hash); throw new Exception(); }
            catch(IOException) {}
            Check(File.ReadAllText(file)=="old" && Directory.GetFiles(dir).Length==1,"interruption and cleanup");
            SafeInstall.Write(new MemoryStream(bytes),file,hash);
            Check(File.ReadAllBytes(file)[2]==3,"replacement");
            string legacy=Path.Combine(dir,"SpotifyMini");
            Directory.CreateDirectory(legacy);
            string currentIcon=Path.Combine(dir,"SpotifyOverlay-0123456789AB.ico");
            string[] obsolete={"pending.exe","pending.update","update-check","previous.exe","SpotifyOverlay-ABCDEF012345.ico","SpotifyMini/SpotifyMini.exe","SpotifyMini/SpotifyMini-0123456789AB.ico"};
            string[] keep={"appearance.txt","SpotifyMini/appearance.txt","SpotifyOverlay-notmine.ico","SpotifyOverlay-0123456789AB.ico","SpotifyOverlay.exe","custom.txt"};
            foreach(string name in obsolete) File.WriteAllText(Path.Combine(dir,name),"old");
            foreach(string name in keep) File.WriteAllText(Path.Combine(dir,name),"keep");
            SafeInstall.Cleanup(dir,legacy,"SpotifyMini",currentIcon,true);
            foreach(string name in obsolete)Check(!File.Exists(Path.Combine(dir,name)),"removed "+name);
            foreach(string name in keep)Check(File.ReadAllText(Path.Combine(dir,name))=="keep","preserved "+name);
            SafeInstall.Cleanup(dir,legacy,"SpotifyMini",currentIcon,true);
            File.WriteAllText(Path.Combine(dir,"previous.exe"),"unrelated");
            SafeInstall.Cleanup(dir,Path.Combine(dir,"MusicMini"),"MusicMini",null,false);
            Check(File.Exists(Path.Combine(dir,"previous.exe")),"first install preserves existing files");
            string chrome=Path.Combine(dir,@"Google\Chrome\Application");
            Directory.CreateDirectory(chrome);
            File.WriteAllText(Path.Combine(chrome,"chrome_proxy.exe"),"dummy");
            File.WriteAllText(Path.Combine(dir,"YouTube Music.lnk"),"dummy");
            Check(MusicLaunch.Resolve(dir,dir)==null,"ignore shortcut");
            string app=@"Web Applications\_crx_cinhimbnkkaeohfgghhklpknlkffjgod";
            Directory.CreateDirectory(Path.Combine(dir,"Profile 1 --extra",app));
            Directory.CreateDirectory(Path.Combine(dir,"Default",app+"x"));
            Check(MusicLaunch.Resolve(dir,dir)==null,"reject unexpected profile and id");
            Directory.CreateDirectory(Path.Combine(dir,"Profile 12",app));
            Directory.CreateDirectory(Path.Combine(dir,"Default"));
            Check(MusicLaunch.Resolve(dir,dir).Arguments.Contains("Profile 12"),"secondary Chrome profile");
            Directory.CreateDirectory(Path.Combine(dir,"Profile 1",app));
            var launch=MusicLaunch.Resolve(dir,dir);
            Check(!launch.UseShellExecute && launch.Arguments=="--profile-directory=\"Profile 1\" --app-id=cinhimbnkkaeohfgghhklpknlkffjgod","fixed arguments");
        } finally { Directory.Delete(dir,true); }
    }
}
