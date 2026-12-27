using System;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading;
using System.Reflection;

[assembly: AssemblyTitle("墨屏 · 微信视频号拦截")]
[assembly: AssemblyProduct("墨屏")]
[assembly: AssemblyCompany("墨屏")]
[assembly: AssemblyDescription("微信视频号黑屏与同步静音工具")]
[assembly: AssemblyVersion("1.1.1.0")]
[assembly: AssemblyFileVersion("1.1.1.0")]
[assembly: AssemblyInformationalVersion("1.1.1")]

namespace MoPing {
internal sealed class Controller : ApplicationContext {
    internal const string Version="1.1.1";
    internal readonly Protection State=new Protection();
    private readonly Watcher watcher=new Watcher();
    private readonly NotifyIcon tray;
    private readonly ContextMenuStrip menu,pauses;
    private readonly Dashboard panel;
    private readonly Icon icon;
    private readonly ToolStripMenuItem pause,resume,sound,pure,start;
    private readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
    private readonly EventWaitHandle openEvent;
    private bool autoStart;
    internal bool Closing {get;private set;}
    internal Controller(bool silent,EventWaitHandle showEvent) {
        openEvent=showEvent;
        State.Plan=Schedule.Parse(Settings.Read("Schedule",""));
        watcher.PureBlack=Settings.PureBlack;
        watcher.Muting=Settings.Read("Mute","1")!="0";
        autoStart=Settings.Startup;
        icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath)??SystemIcons.Application;
        menu=new ContextMenuStrip();
        pauses=new ContextMenuStrip();
        menu.Items.Add("打开墨屏",null,delegate{Open();});
        menu.Items.Add(new ToolStripSeparator());
        pause=new ToolStripMenuItem("暂停拦截");
        resume=new ToolStripMenuItem("恢复拦截",null,delegate{Resume();});
        PauseOptions(pause.DropDownItems);PauseOptions(pauses.Items);
        sound=new ToolStripMenuItem("同步静音",null,delegate{ToggleSound();});
        pure=new ToolStripMenuItem("纯黑模式",null,delegate{TogglePure();});
        start=new ToolStripMenuItem("登录时启动",null,delegate{ToggleStartup();});
        menu.Items.AddRange(new ToolStripItem[]{pause,resume,sound,pure});
        menu.Items.Add("定时拦截…",null,delegate{Open();panel.Page(1);});
        menu.Items.Add(start);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("退出墨屏",null,delegate{Quit();});
        menu.Opening+=delegate{autoStart=Settings.Startup;Sync();};
        tray=new NotifyIcon{Icon=icon,Text="墨屏",ContextMenuStrip=menu,Visible=true};
        tray.MouseClick+=delegate(object sender,MouseEventArgs ev){if(ev.Button==MouseButtons.Left)Open();};
        panel=new Dashboard(this,icon);
        Sync();
        if(!silent)Open();
        timer.Interval=350;
        timer.Tick+=delegate {if(openEvent.WaitOne(0))Open();else Sync();};
        timer.Start();
    }
    private void PauseOptions(ToolStripItemCollection items){
        foreach(int length in new int[]{5,15,30,60}){
            int m=length;
            items.Add("暂停 "+m+" 分钟",null,delegate {State.Pause(m,DateTime.Now);Sync();});
        }
        items.Add(new ToolStripSeparator());
        items.Add("暂停到手动恢复或重启墨屏",null,delegate{State.Pause(0,DateTime.Now);Sync();});
    }
    internal void PauseMenu(Control owner){pauses.Show(owner,new Point(0,owner.Height+3));}
    internal void Resume(){State.Resume(DateTime.Now);Sync();}
    internal bool ApplyPlan(Schedule plan){
        try{Settings.Save("Schedule",plan.Encode());State.SetPlan(plan);Sync();return true;}
        catch(Exception){Error("定时计划");return false;}
    }
    private void Error(string field){
        MessageBox.Show("未能保存"+field+"。请检查当前用户的写入权限。","墨屏",MessageBoxButtons.OK,MessageBoxIcon.Warning);
    }
    private void Sync(){
        if(Closing)return;
        DateTime t=DateTime.Now;
        bool on=State.Active(t);
        watcher.Enable(on);
        bool masked=watcher.Count>0;
        string title=State.Title(t,masked);
        string info=State.Detail(t,masked,watcher.AudioStatus,watcher.Muting);
        string tip="墨屏 · "+title+(on?"":"\n"+info);
        if(tray.Text!=tip)tray.Text=tip;
        pause.Available=on;resume.Available=!on;
        resume.Text=State.Outside(t)&&!State.Manual&&!State.Paused(t)?"立即拦截":"恢复拦截";
        sound.Checked=watcher.Muting;pure.Checked=watcher.PureBlack;start.Checked=autoStart;
        panel.Sync(on,masked,watcher.HasWindow,watcher.Muting,watcher.PureBlack,autoStart,title,info);
    }
    private void Open(){
        if(Closing)return;
        autoStart=Settings.Startup;
        Sync();
        if(panel.WindowState!=FormWindowState.Normal)panel.WindowState=FormWindowState.Normal;
        if(!panel.Visible){panel.RecenterIfNeeded();panel.Show();}
        panel.BringToFront();panel.Activate();Win.SetForegroundWindow(panel.Handle);
    }
    internal void TogglePure(){
        try {Settings.PureBlack=!watcher.PureBlack;watcher.PureBlack=!watcher.PureBlack;}
        catch(Exception){Error("纯黑模式");}
        Sync();
    }
    internal void ToggleSound(){
        try {Settings.Save("Mute",watcher.Muting?"0":"1");watcher.Muting=!watcher.Muting;}
        catch(Exception){Error("同步静音");}
        Sync();
    }
    internal void ToggleStartup(){
        try{Settings.Startup=!Settings.Startup;autoStart=Settings.Startup;}
        catch(Exception){Error("登录启动项");}
        Sync();
    }
    internal void Quit(){if(!Closing){Closing=true;ExitThread();}}
    protected override void ExitThreadCore(){
        Closing=true;
        timer.Stop();watcher.Stop();tray.Visible=false;
        panel.Hide();base.ExitThreadCore();
    }
    protected override void Dispose(bool disposing){
        if(disposing){
            Closing=true;
            timer.Dispose();watcher.Dispose();tray.Visible=false;
            tray.Dispose();menu.Dispose();pauses.Dispose();panel.Dispose();icon.Dispose();
        }
        base.Dispose(disposing);
    }
}
static class Program{
    [STAThread]static void Main(string[] args) {
        bool silent=Array.Exists(args,s=>s=="--tray");
        bool first;
        using(var gate=new Mutex(true,@"Local\MoPing-Channels-72571B9B",out first))
        using(var show=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\MoPing-Open-72571B9B")){
            if(!first){
                if(!silent){
                    using(var current=Process.GetCurrentProcess()){
                        foreach(var proc in Process.GetProcessesByName(current.ProcessName)){
                            using(proc){
                                try{
                                    if(proc.Id!=current.Id && proc.SessionId==current.SessionId &&
                                       String.Equals(proc.MainModule.FileName,Application.ExecutablePath,StringComparison.OrdinalIgnoreCase))
                                       Win.AllowSetForegroundWindow(proc.Id);
                                }catch(Exception){}
                            }
                        }
                    }
                    show.Set();
                }
                return;
            }
            try{
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                using(var controller=new Controller(silent,show))Application.Run(controller);
            }catch(Exception ex){
                MessageBox.Show("墨屏已停止运行。请重新启动程序。若问题持续出现，请记录此错误类型。\n\n"+ex.GetType().Name,"墨屏",MessageBoxButtons.OK,MessageBoxIcon.Warning);
            }finally{gate.ReleaseMutex();}
        }
    }
}
}
