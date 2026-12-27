using System;
using System.Threading;
using System.Collections.Generic;
using System.Windows.Automation;
using System.Drawing;

using System.Diagnostics;

namespace MoPing {
internal sealed class PageMatch {
    internal IntPtr Host,View;
    internal uint Pid;
    internal Rectangle Bounds;
    internal Rectangle Region(){
        Win.Box box;
        if(!Win.GetWindowRect(View,out box))return Rectangle.Empty;
        var area=box.Rect;
        IntPtr w=View;
        for(int i=0; i<12 && w!=Host; i++){
            w=Win.GetAncestor(w,1);
            if(w==IntPtr.Zero || !Win.GetWindowRect(w,out box))return Rectangle.Empty;
            area=Rectangle.Intersect(area,box.Rect);
        }
        return area;
    }
    internal bool SameHost(IntPtr w){
        return Host==w && Win.Pid(View)==Pid && Win.IsWindowVisible(View) && Win.GetAncestor(View,2)==Host;
    }
}

// Only examine the document heading of WeChat's visible browser surfaces.
// Do not inspect the conversation list, the contents of documents or any URLs.
internal sealed class WebViews {
    internal Action Changed;
    internal SynchronizationContext Context;
    static readonly Condition Document=new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Document);
    private readonly Stopwatch clock=Stopwatch.StartNew();
    private readonly Dictionary<IntPtr,State> states=new Dictionary<IntPtr,State>();
    private int pending;
    private long nextSweep;
    private volatile int generation;
    private class State {
        internal volatile PageMatch Page;
        internal long CheckAt;
        internal int InFlight;
        internal long Touched;
    }
    internal void Reset(){generation++;states.Clear();}
    internal void Nudge(IntPtr host){
        State state;
        if(states.TryGetValue(host,out state)){state.CheckAt=0;}
    }
    internal PageMatch Lookup(IntPtr host,bool opening) {
        long now=clock.ElapsedMilliseconds;
        if(now>=nextSweep) {
            var old=new List<IntPtr>();
            foreach(var pair in states)if(pair.Value.Touched+3000<now)old.Add(pair.Key);
            foreach(var w in old)states.Remove(w);
            nextSweep=now+4000;
        }
        State info;
        if(!states.TryGetValue(host,out info)){info=new State();states.Add(host,info);}
        info.Touched=now;
        if(now>=info.CheckAt && info.InFlight==0 && pending<3) {
            info.CheckAt=now+(opening && info.Page==null?65:155);
            int token=generation;
            Interlocked.Increment(ref pending);
            Interlocked.Exchange(ref info.InFlight,1);
            ThreadPool.QueueUserWorkItem(delegate {
                try{
                    if(token==generation){
                        PageMatch result=FindPage(host);
                        if(token==generation){
                            bool updated=(result==null)!=(info.Page==null);
                            info.Page=result;
                            var ctx=Context;
                            if(updated && ctx!=null)
                                ctx.Post(delegate{if(token==generation && Changed!=null)Changed();},null);
                        }
                    }
                } catch (Exception) { info.Page=null; }
                finally{
                    Interlocked.Exchange(ref info.InFlight,0);
                    Interlocked.Decrement(ref pending);
                }
            });
        }
        var page=info.Page;
        if(page!=null && page.SameHost(host)) return page;
        return null;
    }
    internal static bool Browser(string cls){
        return cls.StartsWith("Chrome_WidgetWin_",StringComparison.Ordinal) || cls=="Chrome_RenderWidgetHostHWND";
    }
    private static PageMatch FindPage(IntPtr host){
        if(!Win.Visible(host) || !Rules.WeChat(Win.ProcessFile(Win.Pid(host))))return null;
        var render=new List<IntPtr>();var widgets=new List<IntPtr>();
        Win.EnumCallback add=delegate(IntPtr w,IntPtr unused){
            if(!Win.IsWindowVisible(w))return true;
            string cls=Win.ClassName(w);
            Win.Box box;
            if(!Win.GetWindowRect(w,out box)||box.R-box.L<80||box.B-box.T<70)return true;
            if(cls=="Chrome_RenderWidgetHostHWND")render.Add(w);
            else if(Browser(cls))widgets.Add(w);
            return true;
        };
        add(host,IntPtr.Zero);Win.EnumChildWindows(host,add,IntPtr.Zero);
        if(render.Count==0 && widgets.Count==0)return null;
        widgets.AddRange(render);
        foreach(IntPtr h in widgets){
            uint pid=Win.Pid(h);
            string file=Win.ProcessFile(pid);
            if(!Rules.WeChat(file))continue;
            try{
                var a=AutomationElement.FromHandle(h);
                if(a==null)continue;
                var doc=a.FindFirst(TreeScope.Subtree,Document);
                if(doc==null || !Rules.Matches(file,doc.Current.Name,"") || doc.Current.IsOffscreen)continue;
                var page=new PageMatch {Host=host,View=h,Pid=pid};
                page.Bounds=page.Region();
                if(page.Bounds.Width<80 || page.Bounds.Height<70)continue;
                if(page.SameHost(host))return page;
            } catch (Exception) {
            }
        }
        return null;
    }
}
}
