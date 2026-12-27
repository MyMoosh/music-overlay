using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Automation;
using System.Collections.Generic;

internal static class ChromeInstall {
    static AutomationElementCollection Windows() {
        return AutomationElement.RootElement.FindAll(TreeScope.Children,
            new PropertyCondition(AutomationElement.ClassNameProperty,"Chrome_WidgetWin_1"));
    }
    internal static bool Matches(string address,string label) {
        return (address=="music.youtube.com" || address=="music.youtube.com/" ||
                address=="https://music.youtube.com" || address=="https://music.youtube.com/") &&
               (label=="Install YouTube Music" || label=="YouTube Music’i yükle" ||
                label=="YouTube Music'i yükle" || label=="YouTube Music uygulamasını yükle");
    }
    static bool Prompt(AutomationElement window,string chrome,System.Threading.CancellationToken token) {
        if(!window.Current.Name.StartsWith("YouTube Music - ",StringComparison.Ordinal)) return false;
        using(var process=Process.GetProcessById(window.Current.ProcessId))
            if(!String.Equals(process.MainModule.FileName,chrome,StringComparison.OrdinalIgnoreCase)) return false;
        var bar=window.FindFirst(TreeScope.Descendants,
            new PropertyCondition(AutomationElement.ClassNameProperty,"OmniboxViewViews"));
        if(bar==null) return false;
        var value=(ValuePattern)bar.GetCurrentPattern(ValuePattern.Pattern);
        foreach(AutomationElement button in window.FindAll(TreeScope.Descendants,
            new PropertyCondition(AutomationElement.ClassNameProperty,"PageActionView"))) {
            if(!button.Current.IsEnabled || button.Current.IsOffscreen ||
               !Matches(value.Current.Value,button.Current.Name)) continue;
            token.ThrowIfCancellationRequested();
            // Only open the prompt. Chrome handles user consent.
            ((InvokePattern)button.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
            return true;
        }
        return false;
    }
    internal static bool Open(System.Threading.CancellationToken token) {
        string chrome=null;
        foreach(var folder in new[]{Environment.SpecialFolder.ProgramFiles,Environment.SpecialFolder.ProgramFilesX86}) {
            var root=Environment.GetFolderPath(folder);
            if(String.IsNullOrEmpty(root)) continue;
            var path=Path.Combine(root,@"Google\Chrome\Application\chrome.exe");
            if(File.Exists(path)){chrome=path;break;}
        }
        if(chrome==null) return false;
        var old=new HashSet<int>();
        foreach(AutomationElement w in Windows()) old.Add(w.Current.NativeWindowHandle);
        token.ThrowIfCancellationRequested();
        using(Process.Start(new ProcessStartInfo(chrome,"--new-window https://music.youtube.com/"){
            UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(chrome)})) {}
        for(int i=0;i<24 && !token.WaitHandle.WaitOne(750);i++) {
            foreach(AutomationElement w in Windows()) {
                try {
                    if(!old.Contains(w.Current.NativeWindowHandle) && Prompt(w,chrome,token)) return true;
                } catch(ElementNotAvailableException) {} catch(InvalidOperationException) {}
            }
        }
        return false;
    }
}
