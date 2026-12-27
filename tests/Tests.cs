using System;
using System.Diagnostics;
using System.IO;
using System.Media;
using System.Threading;

namespace MoPing{
internal static class Tests {
    static int total=0;
    static void Assert(bool pass,string what){
        if(!pass)throw new Exception("FAIL: "+what);
        total++;Console.WriteLine("PASS "+what);
    }
    static void TestPlan(){
        var mon=new DateTime(2026,12,21);
        var fri=mon.AddDays(4);
        var p=new Protection();
        Assert(p.Active(mon) && p.Active(fri.AddDays(1)), "no schedule");
        p.SetPlan(Schedule.Parse("1,31,540,1080"));
        Assert(!p.Active(mon.AddHours(8.99)) && p.Active(mon.AddHours(9)) && !p.Active(mon.AddHours(18)), "inclusive start, exclusive end");
        Assert(!p.Active(fri.AddDays(1).AddHours(12)) && p.Plan.Next(fri.AddHours(18))==mon.AddDays(7).AddHours(9),"weekend skip");
        p.SetPlan(Schedule.Parse("1,16,1320,120"));
        Assert(p.Active(fri.AddHours(22)) && p.Active(fri.AddHours(25)) && !p.Active(fri.AddHours(26)), "overnight");
        Assert(!p.Active(fri.AddHours(1)) && p.Plan.Next(fri.AddHours(23))==fri.AddHours(26),"start-day semantics");
        p.Resume(mon);
        Assert(p.Active(mon.AddMinutes(2)) && p.Active(fri.AddHours(23)) && !p.Active(fri.AddHours(26)), "manual override");
        p.Pause(15,fri.AddHours(22));
        Assert(!p.Active(fri.AddMinutes(1334))&&p.Active(fri.AddMinutes(1335)),"timed pause");
        p.Pause(0,fri);Assert(!p.Active(fri.AddHours(23)),"manual pause");
        p.Resume(fri.AddHours(23));Assert(p.Active(fri.AddHours(23)),"resume");
        Assert(!Schedule.Parse("1,0,0,0").Armed && !Schedule.Parse("bad").Armed && !Schedule.Parse("1,3,-1,64").Armed,"invalid plan fallback");
        var s=Schedule.Parse("1,127,0,1435");Assert(s.Encode()=="1,127,0,1435"&&s.Active(mon),"settings round trip");
        Assert(!Rules.Matches("chrome.exe","视频号","Chrome_WidgetWin_0")&&!Rules.Matches("weixin.exe","有关视频号的文档","Qt")&&!Rules.Matches("wechat.exe","视频号","WeChatMainWndForPC"),"false positives");
        Assert(Rules.Matches("weixin.exe","视频号","Qt")&&Rules.Matches("wechatappex.exe","Channels","Chrome_WidgetWin_0"),"standalone titles");
        Assert(!AudioGuard.CanMute("weixin.exe")&&!AudioGuard.CanMute("wechat.exe")&&!AudioGuard.CanMute("chrome.exe"),"main process isolation");
    }
    static uint id=(uint)Process.GetCurrentProcess().Id;
    static bool? Mute(bool? set){
        bool? found=null;
        Mixer.Visit(delegate(uint pid,int state,string file,Mixer.Session session,Mixer.Volume volume){
            if(pid!=id)return;
            Guid source=Guid.Empty;
            if(set.HasValue)volume.SetMute(set.Value,ref source);
            bool v;
            if(volume.GetMute(out v)==0)found=v;
        });
        return found;
    }
    static bool WaitFor(bool value){
        for(int i=0;i<45;i++){if(Mute(null)==value)return true;Thread.Sleep(50);}
        return false;
    }
    static void TestAudio(){
        using(var ms=new MemoryStream()){
            var w=new BinaryWriter(ms);
            w.Write(0x46464952);w.Write(32036);w.Write(0x45564157);w.Write(0x20746D66);w.Write(16);
            w.Write((short)1);w.Write((short)1);w.Write(16000);w.Write(32000);w.Write((short)2);w.Write((short)16);
            w.Write(0x61746164);w.Write(32000);w.Write(new byte[32000]);w.Flush();ms.Position=0;
            using(var player=new SoundPlayer(ms)){
                player.Load();player.PlayLooping();
                Thread.Sleep(600);
                var before=Mute(null);
                Assert(before.HasValue,"silent fixture available");
                try{
                    Mute(false);
                    using(var guard=new AudioGuard()){
                        guard.Set(new uint[]{id});Assert(WaitFor(true),"mute");
                        guard.Set(new uint[0]);Assert(WaitFor(false),"restore after hide");
                        Mute(true);guard.Set(new uint[]{id});Thread.Sleep(250);
                        guard.Set(new uint[0]);Thread.Sleep(250);Assert(Mute(null)==true,"leave pre-muted session muted");
                        Mute(false);guard.Set(new uint[]{id});Assert(WaitFor(true),"mute again");
                    }
                    Assert(WaitFor(false),"restore on exit");
                }finally{Mute(before);player.Stop();}
            }
        }
    }
    [MTAThread]static int Main(string[] args){
        try{TestPlan();if(args.Length>0)TestAudio();Console.WriteLine(total+" checks passed");return 0;}
        catch(Exception ex){Console.Error.WriteLine(ex.Message);return 1;}
    }
}
}
