using System;
using System.Diagnostics;
using System.IO;
using Microsoft.Win32;
internal static class MusicLaunch {
    internal static ProcessStartInfo Find() {
        string dir=Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        if(!String.IsNullOrEmpty(dir)){
            string path=Path.Combine(dir,"Spotify","Spotify.exe");
            if(File.Exists(path))return new ProcessStartInfo(path){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(path)};
        }
        var local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if(!String.IsNullOrEmpty(local)){
            var alias=Path.Combine(local,@"Microsoft\WindowsApps\Spotify.exe");
            if(File.Exists(alias))return new ProcessStartInfo(alias){UseShellExecute=false};
        }
        using(var key=Registry.ClassesRoot.OpenSubKey("spotify")){
            if(key!=null && key.GetValue("URL Protocol")!=null)
                return new ProcessStartInfo("spotify:"){UseShellExecute=true};
        }
        return null;
    }
}
