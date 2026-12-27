using System;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using System.Windows.Forms;
namespace MoPing {
internal static class Settings {
    private const string Key=@"Software\MoPing";
    private const string Start=@"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string Entry="MoPingChannels";
    private static string Command {get{return "\""+Application.ExecutablePath+"\" --tray";}}
    internal static string Read(string name,string fallback){
        try{return Registry.GetValue(@"HKEY_CURRENT_USER\"+Key,name,fallback) as string??fallback;}
        catch{return fallback;}
    }
    internal static void Save(string name,string data){
        using(var k=Registry.CurrentUser.CreateSubKey(Key))k.SetValue(name,data,RegistryValueKind.String);
    }
    internal static bool PureBlack {
        get {
            try {return Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\"+Key,"PureBlack",0))==1;}
            catch{return false;}
        }
        set {
            using(var k=Registry.CurrentUser.CreateSubKey(Key))
                k.SetValue("PureBlack",value?1:0,RegistryValueKind.DWord);
        }
    }
    private static bool Installed {
        get {
            string folder=Registry.GetValue(@"HKEY_CURRENT_USER\Software\MoPing\Installation","Location","") as string;
            return !String.IsNullOrEmpty(folder) && String.Equals(Path.Combine(folder,"墨屏.exe"),Application.ExecutablePath,StringComparison.OrdinalIgnoreCase);
        }
    }
    private static string LoginLink {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"MoPing-143DCD1F.lnk");}}
    private static void AddLoginLink(){
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic link=null;
        try{
            link=shell.CreateShortcut(LoginLink);
            link.TargetPath=Application.ExecutablePath;
            link.WorkingDirectory=Application.StartupPath;
            link.Arguments="--tray";link.Description="墨屏";link.Save();
        }finally{
            if(link!=null)Marshal.FinalReleaseComObject(link);
            Marshal.FinalReleaseComObject(shell);
        }
    }
    internal static bool Startup {
        get {
            try {
                if(Installed)return File.Exists(LoginLink);
                using(var k=Registry.CurrentUser.OpenSubKey(Start))
                    return k!=null && String.Equals(k.GetValue(Entry) as string,Command,StringComparison.OrdinalIgnoreCase);
            }catch{return false;}
        }
        set {
            if(Installed){
                if(value)AddLoginLink();else File.Delete(LoginLink);
                return;
            }
            using(var k=Registry.CurrentUser.CreateSubKey(Start)){
                if(value)k.SetValue(Entry,Command,RegistryValueKind.String);
                else if(Startup)k.DeleteValue(Entry,false);
            }
        }
    }
}
}
