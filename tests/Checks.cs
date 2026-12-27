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
            string chrome=Path.Combine(dir,@"Google\Chrome\Application");
            Directory.CreateDirectory(chrome);
            File.WriteAllText(Path.Combine(chrome,"chrome_proxy.exe"),"dummy");
            File.WriteAllText(Path.Combine(dir,"YouTube Music.lnk"),"dummy");
            Check(MusicLaunch.Resolve(dir,dir)==null,"ignore shortcut");
            string app=@"Web Applications\_crx_cinhimbnkkaeohfgghhklpknlkffjgod";
            Directory.CreateDirectory(Path.Combine(dir,"Profile 1 --extra",app));
            Directory.CreateDirectory(Path.Combine(dir,"Default",app+"x"));
            Check(MusicLaunch.Resolve(dir,dir)==null,"reject unexpected profile and id");
            Directory.CreateDirectory(Path.Combine(dir,"Profile 1",app));
            var launch=MusicLaunch.Resolve(dir,dir);
            Check(!launch.UseShellExecute && launch.Arguments=="--profile-directory=\"Profile 1\" --app-id=cinhimbnkkaeohfgghhklpknlkffjgod","fixed arguments");
        } finally { Directory.Delete(dir,true); }
    }
}
