using System;
using System.Text;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.IO;
using System.Windows.Forms;

namespace MoPing {
internal static class Win {
    internal delegate bool EnumCallback(IntPtr w, IntPtr p);
    internal delegate void EventCallback(IntPtr hook, uint evt, IntPtr w, int obj, int child, uint thread, uint when);
    [StructLayout(LayoutKind.Sequential)]
    internal struct Box { internal int L,T,R,B; internal Rectangle Rect { get { return Rectangle.FromLTRB(L,T,R,B); } } }
    [DllImport("user32.dll")] internal static extern bool EnumWindows(EnumCallback call, IntPtr p);
    [DllImport("user32.dll")] internal static extern bool EnumChildWindows(IntPtr parent, EnumCallback visit, IntPtr data);
    [DllImport("user32.dll")] internal static extern IntPtr GetAncestor(IntPtr w,uint flags);
    [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr w);
    [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr w);
    [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr w, out Box rect);
    [DllImport("user32.dll")] internal static extern IntPtr GetWindow(IntPtr w, uint cmd);
    [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr w, out uint id);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern int GetWindowText(IntPtr w, StringBuilder s, int n);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern int GetClassName(IntPtr w, StringBuilder s, int n);
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")] internal static extern int Style(IntPtr w,int index);
    [DllImport("user32.dll")] internal static extern bool SetWindowPos(IntPtr w, IntPtr insert, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] internal static extern bool PostMessage(IntPtr w, int m, IntPtr a, IntPtr b);
    [DllImport("user32.dll")] internal static extern IntPtr SetWinEventHook(uint first,uint last, IntPtr mod,EventCallback callback,uint pid,uint thread,uint flags);
    [DllImport("user32.dll")] internal static extern bool UnhookWinEvent(IntPtr hook);
    [DllImport("user32.dll")] internal static extern uint GetDpiForWindow(IntPtr w);
    [DllImport("user32.dll")] internal static extern bool SetForegroundWindow(IntPtr w);
    [DllImport("user32.dll")] internal static extern bool AllowSetForegroundWindow(int pid);
    [DllImport("dwmapi.dll")] internal static extern int DwmGetWindowAttribute(IntPtr w, int attr,out int val,int size);
    [DllImport("dwmapi.dll")] internal static extern int DwmSetWindowAttribute(IntPtr w, int attr,ref int val,int size);
    [DllImport("kernel32.dll")] internal static extern IntPtr OpenProcess(uint access,bool inherit,uint pid);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] internal static extern bool QueryFullProcessImageName(IntPtr proc,int flags,StringBuilder name,ref int size);
    [DllImport("kernel32.dll")] internal static extern bool CloseHandle(IntPtr handle);
    internal static uint Pid(IntPtr w) { uint id; GetWindowThreadProcessId(w,out id); return id; }
    internal static string Caption(IntPtr w) {var b=new StringBuilder(512); GetWindowText(w,b,b.Capacity); return b.ToString().Trim(); }
    internal static string ClassName(IntPtr w) {var b=new StringBuilder(192); GetClassName(w,b,b.Capacity); return b.ToString(); }
    internal static bool Top(IntPtr w) {return (Style(w,-20)&8)!=0;}
    internal static string ProcessFile(uint pid) {
        var handle=OpenProcess(0x1000,false,pid);
        if(handle==IntPtr.Zero) return "";
        try {
            var b=new StringBuilder(2048); int n=b.Capacity;
            if(!QueryFullProcessImageName(handle,0,b,ref n)) return "";
            return Path.GetFileName(b.ToString()).ToLowerInvariant();
        } finally {CloseHandle(handle);}
    }
    internal static bool Visible(IntPtr w) {
        int cloaked;
        return IsWindowVisible(w) && !IsIconic(w) && (DwmGetWindowAttribute(w,14,out cloaked,4)!=0 || cloaked==0);
    }
}
internal static class Rules {
    internal static bool WeChat(string name) {
        return name=="weixin.exe" || name=="wechat.exe" || name=="wechatappex.exe" || name=="weixinappex.exe";
    }
    internal static bool Matches(string file,string title,string cls) {
        if (!WeChat(file)) return false;
        if (cls=="WeChatMainWndForPC" || cls=="WeChatLoginWndForPC" || cls=="#32770") return false;
        switch (title.Trim().ToLowerInvariant()) {
            case "视频号": case "微信视频号": case "微信 - 视频号": case "视频号 - 微信":
            case "視頻號": case "微信視頻號": case "影片號": case "微信影片號":
            case "channels": case "wechat channels": case "weixin channels":
            case "channels - wechat": case "wechat - channels": return true;
        }
        return false;
    }
}

// All callbacks run on our own UI thread. Nothing is loaded into WeChat.
internal sealed class Watcher : IDisposable {
    private readonly WebViews web=new WebViews();
    private AudioGuard audio;
    private bool mute;
    private static readonly uint[] None=new uint[0];
    internal bool Muting {get{return mute;}set{mute=value;RefreshAudio();}}
    internal int AudioStatus {get{return audio==null?0:audio.Status;}}
    internal bool HasWindow {get;private set;}
    private void RefreshAudio(){
        if(!enabled || !mute || active.Count==0){if(audio!=null)audio.Set(None);return;}
        var ids=new HashSet<uint>();
        foreach(var shade in active.Values)if(shade.MediaPid!=0)ids.Add(shade.MediaPid);
        if(ids.Count!=0 && audio==null)audio=new AudioGuard();
        if(audio!=null){var arr=new uint[ids.Count];ids.CopyTo(arr);audio.Set(arr);}
    }
    private readonly Timer timer=new Timer();
    private readonly Dictionary<IntPtr,Shade> active = new Dictionary<IntPtr,Shade>();
    private readonly Dictionary<uint,string> files = new Dictionary<uint,string>();
    private readonly List<IntPtr> hooks = new List<IntPtr>();
    private readonly Win.EventCallback callback;
    private readonly uint self=(uint)Process.GetCurrentProcess().Id;
    private readonly Stopwatch clock=Stopwatch.StartNew();
    private long refresh;
    private long openingUntil;
    private bool busy,enabled,pure;
    internal bool Enabled {get {return enabled;} }
    internal bool PureBlack {get {return pure;} set {pure=value; foreach(var s in active.Values) s.Mode(value);}}
    internal int Count { get {return active.Count;} }
    internal Watcher(){
        callback=Changed;
        timer.Interval=350;
        timer.Tick+=delegate {Scan();};
    }
    private void Hook(uint evt){
        IntPtr h=Win.SetWinEventHook(evt,evt,IntPtr.Zero,callback,0,0,2);
        if(h!=IntPtr.Zero) hooks.Add(h);
    }
    internal void Enable(bool on){
        if(enabled==on) return;
        enabled=on;
        if(on){
            web.Changed=Scan;
            web.Context=System.Threading.SynchronizationContext.Current as WindowsFormsSynchronizationContext;
            Hook(3); Hook(0x8002); Hook(0x800C); Hook(0x800B);
            Hook(0x8001); Hook(0x8003); Hook(0x0016); Hook(0x0017);
            Scan(); timer.Start();
        } else {
            timer.Stop();
            foreach (var h in hooks) Win.UnhookWinEvent(h);
            hooks.Clear();
            foreach(var s in active.Values) s.Dispose();
            active.Clear(); files.Clear(); web.Reset(); HasWindow=false; RefreshAudio();
        }
    }
    private string FileOf(uint id) {
        string f;
        if(id==0 || id==self) return "";
        if(!files.TryGetValue(id,out f)){f=Win.ProcessFile(id);files[id]=f;}
        return f;
    }
    private void Changed(IntPtr h,uint e,IntPtr w,int obj,int child,uint thread,uint when){
        if(!enabled || busy || w==IntPtr.Zero || obj!=0 || child!=0) return;
        if(e==3 && active.Count!=0){Scan();return;}
        bool known=active.ContainsKey(w);
        if(!known && (e==0x800B || e==0x8001 || e==0x8003 || e==0x0016)) return;
        if(!known && !Rules.WeChat(FileOf(Win.Pid(w)))) return;
        if(!known && (Win.Style(w,-16)&0x40000000)!=0) {
            if(e!=0x8002 && e!=0x800C)return;
            if(!WebViews.Browser(Win.ClassName(w)))return;
            w=Win.GetAncestor(w,2);
            if(w==IntPtr.Zero)return;
            openingUntil=clock.ElapsedMilliseconds+1000;
            if(timer.Interval>75)timer.Interval=75;
            web.Nudge(w);
        }
        busy=true;
        try { Visit(w); RefreshAudio(); } finally {busy=false;}
    }
    internal void Scan(){
        if(!enabled || busy) return;
        busy=true;
        try {
            if(clock.ElapsedMilliseconds>=refresh){files.Clear();refresh=clock.ElapsedMilliseconds+5000;}
            HasWindow=false;var pending=new HashSet<IntPtr>(active.Keys);
            Win.EnumWindows(delegate(IntPtr w,IntPtr p){
                if(Win.IsWindowVisible(w) && !Win.IsIconic(w)){
                    pending.Remove(w); Visit(w);
                }
                return true;
            },IntPtr.Zero);
            foreach(var w in pending) Remove(w);
            RefreshAudio();
            int interval=active.Count>0?85:clock.ElapsedMilliseconds<openingUntil?75:HasWindow?180:850;
            if(timer.Interval!=interval) timer.Interval=interval;
        } finally {busy=false;}
    }
    private void Remove(IntPtr w) {
        Shade old;
        if(active.TryGetValue(w,out old)){active.Remove(w);old.Dispose();}
    }
    private void Visit(IntPtr w){
        Shade shade;
        active.TryGetValue(w,out shade);
        uint pid=Win.Pid(w);
        if(shade!=null && shade.Pid!=pid){ Remove(w); shade=null; }
        string file=FileOf(pid);
        if(!Rules.WeChat(file)) {if(shade!=null)Remove(w);return;}
        string title=Win.Caption(w),cls=Win.ClassName(w);
        bool match=Rules.Matches(file,title,cls);
        Win.Box box;
        if(!Win.Visible(w) || !Win.GetWindowRect(w,out box) || box.R-box.L<24 || box.B-box.T<24){
            if(shade!=null) Remove(w);
            return;
        }
        HasWindow=true; PageMatch page=null;
        Rectangle bounds=box.Rect;
        if(!match && (WebViews.Browser(cls) || cls.StartsWith("Qt") || cls=="WeChatMainWndForPC")){
            page=web.Lookup(w,clock.ElapsedMilliseconds<openingUntil);
            if(page!=null){
                bounds=page.Region();
                match=bounds.Width>=80 && bounds.Height>=70;
            }
        }
        if(!match){ if(shade!=null)Remove(w);return; }
        if(shade!=null && shade.Embedded!=(page!=null)){Remove(w);shade=null;}
        if(shade==null) {
            if(!Rules.WeChat(Win.ProcessFile(pid))) return;
            shade=new Shade(w,pid,page!=null); active.Add(w,shade);
            shade.Mode(pure);
        }
        uint media=page==null?pid:page.Pid;
        if(!AudioGuard.CanMute(FileOf(media))){
            media=0;
            Win.EnumChildWindows(page==null?w:page.View,delegate(IntPtr c,IntPtr ignore){
                if(Win.IsWindowVisible(c) && WebViews.Browser(Win.ClassName(c)) && AudioGuard.CanMute(FileOf(Win.Pid(c)))){
                    media=Win.Pid(c);return false;
                }
                return true;
            },IntPtr.Zero);
        }
        shade.MediaPid=media;
        shade.Place(bounds);
    }
    internal void Stop(){Enable(false);}
    public void Dispose(){Stop();timer.Dispose();if(audio!=null)audio.Dispose();}
}
}
