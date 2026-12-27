using System;
using System.IO;
using System.Text.RegularExpressions;

internal static partial class SafeInstall {
    static void RemoveOwned(string file) {
        if (!File.Exists(file)) return;
        CheckPath(file);
        File.Delete(file);
    }

    internal static void Cleanup(string dir, string legacy, string legacyName, string activeIcon, bool replacing) {
        CheckPath(dir);
        if (replacing) {
            foreach (string name in new[]{"pending.update","pending.exe","previous.exe","update-check"})
                RemoveOwned(Path.Combine(dir,name));
        }
        if (activeIcon != null) {
            foreach (string file in Directory.GetFiles(dir,"SpotifyOverlay-*.ico")) {
                if (String.Equals(activeIcon,file,StringComparison.OrdinalIgnoreCase)) continue;
                if (Regex.IsMatch(Path.GetFileName(file),@"\ASpotifyOverlay-[0-9A-Fa-f]{12}\.ico\z"))
                    RemoveOwned(file);
            }
        }
        if (!Directory.Exists(legacy)) return;
        CheckPath(legacy);
        RemoveOwned(Path.Combine(legacy,legacyName+".exe"));
        if (legacyName=="SpotifyMini") {
            foreach (string file in Directory.GetFiles(legacy,"SpotifyMini-*.ico"))
                if (Regex.IsMatch(Path.GetFileName(file),@"\ASpotifyMini-[0-9A-Fa-f]{12}\.ico\z"))
                    RemoveOwned(file);
        }
        if (Directory.GetFileSystemEntries(legacy).Length==0) Directory.Delete(legacy,false);
    }
}
