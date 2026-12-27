using System;
using Microsoft.Win32;
using System.Globalization;

namespace MoPing {
internal sealed class Schedule {
    internal bool Armed;
    internal int Days=31, From=9*60, To=18*60;
    internal Schedule Copy(){return (Schedule)MemberwiseClone();}
    internal static string Time(int t){return (t/60).ToString("00")+":"+(t%60).ToString("00");}
    internal static int Day(DateTime d){return ((int)d.DayOfWeek+6)%7;}
    internal bool Has(DateTime date){return (Days&(1<<Day(date)))!=0;}
    internal string DayText {
        get{
            if(Days==127)return "每天"; if(Days==31)return "周一至周五";if(Days==96)return "周末";
            string s="";for(int i=0;i<7;i++)if((Days&(1<<i))!=0)s+="一二三四五六日"[i];
            return s==""?"未选日期":"周"+s;
        }
    }
    internal string Summary {get{return DayText+"  "+Time(From)+" – "+(From>=To?"次日 ":"")+Time(To);}}
    internal string Encode(){return (Armed?"1":"0")+","+Days+","+From+","+To;}
    internal static Schedule Parse(string value){
        string[] a=(value??"").Split(','); int days,start,end;
        if(a.Length!=4 || (a[0]!="0" && a[0]!="1") || !Int32.TryParse(a[1],out days) || !Int32.TryParse(a[2],out start)
         || !Int32.TryParse(a[3],out end) || days<=0 || days>127 || start<0 || start>=1440 || end<0 || end>=1440 || start==end)
            return new Schedule();
        return new Schedule{Armed=a[0]=="1",Days=days,From=start,To=end};
    }
    internal bool Active(DateTime now){
        if(!Armed)return true;
        int minute=now.Hour*60+now.Minute;
        if(From<To)return Has(now)&&minute>=From&&minute<To;
        return (minute>=From&&Has(now)) || (minute<To&&Has(now.AddDays(-1)));
    }
    internal DateTime Next(DateTime now){
        if(!Armed)return DateTime.MaxValue;
        DateTime best=DateTime.MaxValue;
        for(int i=-1;i<=7;i++){
            DateTime day=now.Date.AddDays(i);
            if(!Has(day))continue;
            DateTime a=day.AddMinutes(From), b=day.AddMinutes(To+(To<From?1440:0));
            if(a>now && a<best)best=a;
            if(b>now && b<best)best=b;
        }
        return best;
    }
    internal string NextText(DateTime now){
        DateTime t=Next(now);
        int d=(t.Date-now.Date).Days;
        string prefix=d==0?"今天":d==1?"明天":"周"+"一二三四五六日"[Day(t)];
        return prefix+" "+t.ToString("HH:mm")+(Active(now)?" 结束拦截":" 自动开启");
    }
}
internal sealed class Protection {
    internal Schedule Plan=new Schedule();
    internal DateTime Until=DateTime.MinValue;
    internal DateTime OverrideEnd=DateTime.MinValue;
    internal bool Manual;
    internal bool Paused(DateTime now){return now<Until;}
    internal bool Outside(DateTime now){return Plan.Armed && !Plan.Active(now) && now>=OverrideEnd;}
    internal bool Active(DateTime now){return !Manual && !Paused(now) && !Outside(now);}
    internal void Resume(DateTime now){
        Manual=false;Until=DateTime.MinValue;
        OverrideEnd=Plan.Active(now)?DateTime.MinValue:Plan.Next(now);
    }
    internal void Pause(int minutes,DateTime now){
        Manual=minutes<=0;Until=Manual?DateTime.MinValue:now.AddMinutes(minutes);
    }
    internal void SetPlan(Schedule value){Plan=value;Until=OverrideEnd=DateTime.MinValue;Manual=false;}
    internal string Title(DateTime t,bool covered){
        if(Manual || Paused(t))return "拦截已暂停";
        if(Outside(t))return "等待定时开启";
        return covered?"视频号已遮挡":"拦截已开启";
    }
    internal string Detail(DateTime t,bool covered,int audio,bool mute){
        if(Manual)return "手动恢复或下次启动时开启";
        if(Paused(t))return "剩余 "+Math.Ceiling((Until-t).TotalMinutes)+" 分钟，随后恢复"+(Plan.Armed?"计划":"拦截");
        if(covered){
            if(!mute)return "正在遮挡画面，保留原声";
            if(audio==2)return "已将视频号所在的音频会话静音";
            return audio==3?"当前音频会话不可用":"正在等待视频号音频";
        }
        if(t<OverrideEnd)return "临时开启，随后按计划拦截";
        if(Plan.Armed)return Plan.NextText(t);
        return mute?"打开视频号时自动黑屏并静音":"打开视频号时自动遮挡画面";
    }
}
}
