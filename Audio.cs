using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Threading;
using System.IO;

namespace MoPing {
internal static class Mixer {
    // The only writable Core Audio interface is per-session ISimpleAudioVolume.
    [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDevices {}
    [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Devices {
        [PreserveSig]int EnumAudioEndpoints(int flow,uint states,out Endpoints devices);
    }
    [ComImport,Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Endpoints {
        [PreserveSig]int GetCount(out uint count);
        [PreserveSig]int Item(uint i,out Device device);
    }
    [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Device{
        [PreserveSig]int Activate(ref Guid iid,uint context,IntPtr args,[MarshalAs(UnmanagedType.IUnknown)]out object instance);
    }
    [ComImport,Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Manager{
        void GetAudioSessionControl();void GetSimpleAudioVolume();
        [PreserveSig]int GetSessionEnumerator(out Sessions list);
    }
    [ComImport,Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Sessions {
        [PreserveSig]int GetCount(out int n);
        [PreserveSig]int GetSession(int i,[MarshalAs(UnmanagedType.IUnknown)]out object item);
    }
    [ComImport,Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface Session{
        [PreserveSig]int GetState(out int state);
        void GetDisplayName();void SetDisplayName();void GetIconPath();void SetIconPath();
        void GetGroupingParam();void SetGroupingParam();void RegisterAudioSessionNotification();void UnregisterAudioSessionNotification();
        void GetSessionIdentifier();
        [PreserveSig]int GetSessionInstanceIdentifier([MarshalAs(UnmanagedType.LPWStr)]out string id);
        [PreserveSig]int GetProcessId(out uint pid);
        [PreserveSig]int IsSystemSoundsSession();
    }
    [ComImport,Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface Volume{
        void SetMasterVolume();
        [PreserveSig]int GetMasterVolume(out float level);
        [PreserveSig]int SetMute([MarshalAs(UnmanagedType.Bool)]bool mute,ref Guid ctx);
        [PreserveSig]int GetMute([MarshalAs(UnmanagedType.Bool)]out bool mute);
    }
    internal static void Release(object o){if(o!=null && Marshal.IsComObject(o))Marshal.ReleaseComObject(o);}
    internal delegate void Visitor(uint pid, int state, string file, Session control, Volume volume);
    internal static bool Visit(Visitor action){
        Devices sys=null;Endpoints ends=null;
        try{
            sys=(Devices)new MMDevices();
            uint count;
            if(sys.EnumAudioEndpoints(0,1,out ends)<0 || ends.GetCount(out count)<0)return false;
            for(uint i=0;i<count;i++){
                Device device=null;object manager=null;Sessions list=null;
                try{
                    Guid iid=typeof(Manager).GUID;
                    if(ends.Item(i,out device)<0 || device.Activate(ref iid,23,IntPtr.Zero,out manager)<0)continue;
                    int n;
                    if(((Manager)manager).GetSessionEnumerator(out list)<0 || list.GetCount(out n)<0)continue;
                    for(int s=0;s<n;s++){
                        object raw=null;
                        try {
                            if(list.GetSession(s,out raw)<0)continue;
                            var control=(Session)raw;
                            int state;uint pid;
                            if(control.GetProcessId(out pid)!=0 || pid==0 || control.GetState(out state)<0 || state==2)continue;
                            string file=Win.ProcessFile(pid);
                            if(file!="")action(pid,state,file,control,(Volume)raw);
                        }catch(COMException){}catch(InvalidCastException){}
                        finally{Release(raw);}
                    }
                }catch(COMException){}catch(InvalidCastException){}
                finally{Release(list);Release(manager);Release(device);}
            }
            return true;
        }catch(COMException){return false;}
        finally{Release(ends);Release(sys);}
    }
}
}
namespace MoPing {
// Own all COM references on one MTA thread. Only restore sessions that we changed.
internal sealed class AudioGuard : IDisposable {
    private static Guid token=new Guid("C80FF093-6068-4B3A-92E8-5D574137E65C");
    private readonly AutoResetEvent wake=new AutoResetEvent(false);
    private readonly Thread worker;
    private volatile uint[] targets=new uint[0];
    private volatile bool stopping;
    internal volatile int Status; // 0 off, 1 waiting, 2 muted, 3 unavailable
    private class Lease {
        internal uint Pid;
        internal IntPtr Pointer;
        internal bool Restore(){
            object obj=null;
            try{
                obj=Marshal.GetObjectForIUnknown(Pointer);
                bool muted;
                var vol=(Mixer.Volume)obj;
                if(vol.GetMute(out muted)<0)return false;
                return !muted || vol.SetMute(false,ref token)>=0;
            }catch(Exception){return false;}
            finally{Mixer.Release(obj);}
        }
        internal void Drop(){if(Pointer!=IntPtr.Zero)Marshal.Release(Pointer);Pointer=IntPtr.Zero;}
    }
    private readonly Dictionary<string,Lease> held=new Dictionary<string,Lease>();
    internal AudioGuard(){
        worker=new Thread(Run){IsBackground=true,Name="MoPing Audio"};
        worker.SetApartmentState(ApartmentState.MTA);worker.Start();
    }
    internal void Set(uint[] ids){
        uint[] old=targets;
        if(old.Length==ids.Length && Array.TrueForAll(ids,p=>Array.IndexOf(old,p)>=0))return;
        targets=ids;
        wake.Set();
    }
    private void RestoreMissing(uint[] ids){
        if(held.Count==0)return;
        foreach(string key in new List<string>(held.Keys)){
            var lease=held[key];
            if(Array.IndexOf(ids,lease.Pid)>=0)continue;
            if(!lease.Restore()){
                Thread.Sleep(45);
                lease.Restore();
            }
            lease.Drop();held.Remove(key);
        }
    }
    private void Apply(uint[] ids){
        RestoreMissing(ids);
        if(ids.Length==0){Status=0;return;}
        bool found=false,error=false;
        bool ready=Mixer.Visit(delegate(uint pid,int state,string file,Mixer.Session session,Mixer.Volume vol){
            if(Array.IndexOf(ids,pid)<0 || !CanMute(file) || stopping || ids!=targets)return;
            string key;bool muted;
            if(session.GetSessionInstanceIdentifier(out key)<0 || String.IsNullOrEmpty(key) || vol.GetMute(out muted)<0){error=true;return;}
            if(!muted){
                if(!held.ContainsKey(key)){
                    IntPtr ptr=Marshal.GetIUnknownForObject(vol);
                    held[key]=new Lease{Pid=pid,Pointer=ptr};
                }
                if(vol.SetMute(true,ref token)<0){
                    error=true;held[key].Drop();held.Remove(key);return;
                }
            }
            found=true;
        });
        Status=!ready || error ?3:found?2:1;
    }
    internal static bool CanMute(string file){return file=="wechatappex.exe" || file=="weixinappex.exe";}
    private void Run(){
        try{
            while(!stopping){
                uint[] ids=targets;
                try{Apply(ids);}catch(Exception){Status=3;}
                if(!stopping)wake.WaitOne(ids.Length==0?Timeout.Infinite:Status==2?420:135);
            }
        } finally { RestoreMissing(new uint[0]);Status=0; }
    }
    public void Dispose(){
        if(stopping)return;
        stopping=true;wake.Set();
        if(worker.Join(2400))wake.Dispose();
    }
}
}
