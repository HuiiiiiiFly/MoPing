using System;
using System.Drawing;
using System.Windows.Forms;

namespace MoPing {
internal sealed class Shade : Form {
    internal readonly uint Pid; internal uint MediaPid;
    internal readonly IntPtr Target;
    private readonly ActionButton close;
    private float unit;
    private bool pure;
    internal readonly bool Embedded;
    protected override bool ShowWithoutActivation {get{return true;}}
    protected override CreateParams CreateParams {
        get {var p=base.CreateParams;p.ExStyle|=0x08000080;return p;} // NOACTIVATE, TOOLWINDOW
    }
    protected override void WndProc(ref Message m) {
        if(m.Msg==0x21){m.Result=new IntPtr(3);return;}
        base.WndProc(ref m);
    }
    internal Shade(IntPtr w,uint pid,bool embedded){
        Embedded=embedded;
        Pid=pid;Target=w;
        AutoScaleMode=AutoScaleMode.None;
        FormBorderStyle=FormBorderStyle.None;
        StartPosition=FormStartPosition.Manual;
        Text="墨屏 · 已遮挡视频号";BackColor=Color.Black;
        ShowInTaskbar=false;ShowIcon=false;DoubleBuffered=true;
        close=new ActionButton("关闭视频号",delegate {RequestClose();}) {
            Normal=Color.FromArgb(32,34,36), Active=Color.FromArgb(47,50,53),
            TextColor=Color.FromArgb(231,235,237),SizePx=14,Radius=19};
        Controls.Add(close);
        int square=1;
        Win.DwmSetWindowAttribute(Handle,33,ref square,4);
    }
    internal void Mode(bool value){pure=value;if(Visible)Arrange();Invalidate();}
    internal void RequestClose(){
        if(Embedded || pure || Win.Pid(Target)!=Pid || !Win.Visible(Target)) return;
        if(!Rules.Matches(Win.ProcessFile(Pid),Win.Caption(Target),Win.ClassName(Target)))return;
        Win.PostMessage(Target,0x10,IntPtr.Zero,IntPtr.Zero);
    }
    private void Arrange(){
        float u=unit=Math.Max(1,Win.GetDpiForWindow(Target)/96f);
        int height=(int)(ClientSize.Height/u),width=(int)(ClientSize.Width/u);
        close.Visible=width>=110 && height>=46 && !Embedded && !pure;
        int bw=Math.Min(136,Math.Max(100,width-10));
        int y=height>=220?height/2+40:height>=108?height/2+2:height/2-19;
        close.At(u,(width-bw)/2,y,bw,38);
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);
        if(unit<=0 || pure)return;
        var g=e.Graphics;PaintKit.Prepare(g,unit);
        float width=ClientSize.Width/unit,height=ClientSize.Height/unit,m=height/2;
        if(width<110 || height<108)return;
        if(Embedded && height>=220)m+=19;
        if(height>=220)PaintKit.Moon(g,width/2-17,m-75,34,Color.FromArgb(136,183,169));
        if(width>=144) PaintKit.Label(g,"视频号已遮挡",16,Color.FromArgb(181,187,190),0,m-33,width,28,true,true);
        if(height>=220 && width>=210 && Embedded)PaintKit.Label(g,"点击微信左侧的聊天图标即可退出",12,Color.FromArgb(137,145,151),0,m+1,width,24,false,true);
    }
    // On focus change, immediately lower the mask with its source window.
    internal void Place(Rectangle r){
        bool first=!Visible;
        if(first){Bounds=r;Arrange();Show();}
        bool focused=Win.GetForegroundWindow()==Target;
        bool top=focused || Win.Top(Target);
        if(Win.Top(Handle)!=top)
            Win.SetWindowPos(Handle,new IntPtr(top?-1:-2),0,0,0,0,0x13);
        IntPtr prev=Win.GetWindow(Target,3);
        Win.Box box;
        bool changed=!Win.GetWindowRect(Handle,out box) || box.Rect!=r;
        if(focused && !Win.Top(Target)){
            if(changed)Win.SetWindowPos(Handle,new IntPtr(-1),r.X,r.Y,r.Width,r.Height,0x210);
        } else if(prev!=Handle || changed){
            uint flags=0x10|0x200; // NOACTIVATE | NOOWNERZORDER
            if(prev==Handle) flags|=4;
            else if(prev==IntPtr.Zero || (!top && Win.Top(prev)))prev=top?new IntPtr(-1):IntPtr.Zero;
            if(!changed) flags|=3;
            Win.SetWindowPos(Handle,prev,r.X,r.Y,r.Width,r.Height,flags);
        }
        if(first || changed || Math.Abs(unit-Math.Max(1,Win.GetDpiForWindow(Target)/96f))>.01f)Arrange();
        if(first)Update();
    }
}
}
