using System;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;

internal static class MusicLaunch {
    const string AppId = "cinhimbnkkaeohfgghhklpknlkffjgod";

    internal static ProcessStartInfo Find() {
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (String.IsNullOrEmpty(local)) return null;
        string data = Path.Combine(local, @"Google\Chrome\User Data");
        foreach (var folder in new[]{Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86}) {
            string root = Environment.GetFolderPath(folder);
            if (String.IsNullOrEmpty(root)) continue;
            try {
                var result = Resolve(root, data);
                if (result != null) return result;
            } catch (IOException) {} catch (UnauthorizedAccessException) {}
        }
        return null;
    }

    internal static ProcessStartInfo Resolve(string root, string data) {
        string proxy = Path.Combine(root, @"Google\Chrome\Application\chrome_proxy.exe");
        if (!File.Exists(proxy) || !Directory.Exists(data)) return null;
        for (string p = proxy; p != null; p = Path.GetDirectoryName(p))
            if ((File.GetAttributes(p) & FileAttributes.ReparsePoint) != 0) return null;
        var profiles = Directory.GetDirectories(data);
        Array.Sort(profiles, StringComparer.Ordinal);
        foreach (string path in profiles) {
            string profile = Path.GetFileName(path);
            if (!Regex.IsMatch(profile, @"\A(Default|Profile [0-9]{1,9})\z")) continue;
            try {
                if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) continue;
            } catch (IOException) { continue; } catch (UnauthorizedAccessException) { continue; }
            if (!Directory.Exists(Path.Combine(path, "Web Applications", "_crx_" + AppId))) continue;
            return new ProcessStartInfo(proxy, "--profile-directory=\"" + profile + "\" --app-id=" + AppId) {
                UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(proxy)
            };
        }
        return null;
    }
}
