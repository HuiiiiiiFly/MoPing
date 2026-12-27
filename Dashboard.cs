using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using P=MoPing.PaintKit;

namespace MoPing {
internal sealed class Dashboard:Form {
    internal const int W=484,H=592;
    private const int Home=0, Edit=1, Info=2, Demo=3;
    private readonly Controller app;
    private readonly List<Tile> tiles=new List<Tile>();
    private readonly ToolTip tips=new ToolTip{InitialDelay=400,ReshowDelay=120,AutoPopDelay=5000};
    private Tile main,sound,black,start,plan,armed;
    private readonly Tile[] days=new Tile[7];
    private int page;
    private bool ready,layout,on,covered,found,muted,plain,startup;
    private string heading="",detail="",note="",error="";
    private Bitmap dark,light,surface;
    private bool surfaceDirty=true;
    private float u=1;
    private Schedule draft;
    private readonly Timer demoTimer=new Timer();
    [DllImport("user32.dll")]static extern bool ReleaseCapture();
    [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr w,int m,IntPtr a,IntPtr b);
    internal Dashboard(Controller owner,Icon icon){
        app=owner;
        AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;
        StartPosition=FormStartPosition.Manual;MaximizeBox=false;DoubleBuffered=true;
        Text="墨屏 · 微信视频号拦截";Icon=icon;BackColor=Art.Background;
        KeyPreview=true;AccessibleName=Text;
        demoTimer.Interval=4000;demoTimer.Tick+=delegate{Page(Home);};
        ready=true;
        int curve=2;Win.DwmSetWindowAttribute(Handle,33,ref curve,4);
        Fit(Win.GetDpiForWindow(Handle)/96f);
        var work=Screen.FromPoint(Cursor.Position).WorkingArea;
        Location=new Point(work.Left+(work.Width-Width)/2,work.Top+(work.Height-Height)/2);
        Page(Home);
    }
    private void Fit(float ratio){
        if(!ready || layout)return;
        layout=true;
        try{
            var area=Screen.FromHandle(Handle).WorkingArea;
            u=Math.Max(.7f,Math.Min(ratio,Math.Min((area.Height-16f)/H,(area.Width-16f)/W)));
            ClientSize=new Size(P.Px(W*u),P.Px(H*u));
            foreach(var t in tiles)t.Place(u);
            if(dark!=null){dark.Dispose();dark=null;}
            if(light!=null){light.Dispose();light=null;}
            RedrawSurface();
        }finally{layout=false;}
    }
    internal void RecenterIfNeeded(){
        var area=Screen.FromControl(this).WorkingArea;
        Fit(Win.GetDpiForWindow(Handle)/96f);
        if(!area.Contains(Bounds))Location=new Point(area.Left+(area.Width-Width)/2,area.Top+(area.Height-Height)/2);
    }
    protected override void WndProc(ref Message m){
        base.WndProc(ref m);
        if(!ready || IsDisposed || Disposing)return;
        if(m.Msg==0x02e0)Fit((m.WParam.ToInt32()&65535)/96f);
        if(m.Msg==0x7e)RecenterIfNeeded();
    }
    protected override void OnMouseDown(MouseEventArgs e){
        if(page==Demo){Page(Home);return;}
        if(e.Button==MouseButtons.Left && e.Y<65*u){
            ReleaseCapture();SendMessage(Handle,0xa1,(IntPtr)2,IntPtr.Zero);
        }
        base.OnMouseDown(e);
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
        if(key==Keys.Escape || (page==Demo && (key==Keys.Enter || key==Keys.Space))){
            if(page==Home)Hide();else Page(Home);return true;
        }
        if(key==Keys.F1){Page(Info);return true;}
        return base.ProcessCmdKey(ref msg,key);
    }
    private Tile Add(string kind,string label,string icon,int x,int y,int width,int height,Action action){
        var button=new Tile(kind,label,icon,delegate{action();});
        button.Logical=new Rectangle(x,y,width,height);button.Place(u);
        button.TabIndex=tiles.Count;tiles.Add(button);Controls.Add(button);
        if(kind=="icon" || kind=="step")tips.SetToolTip(button,label);
        return button;
    }
    private void Caption(){
        if(page!=Home)Add("icon","返回","back",20,16,36,36,delegate{Page(Home);});
        else Add("icon","帮助与关于","info",353,16,34,34,delegate{Page(Info);});
        Add("icon","最小化到托盘","min",393,16,34,34,Hide);
        Add("icon","收起到托盘","x",433,16,34,34,Hide);
    }
    internal void Page(int index){
        SuspendLayout();
        surfaceDirty=true;
        demoTimer.Stop();tips.RemoveAll();
        foreach(var t in tiles)t.Dispose();
        tiles.Clear();page=index;error="";
        main=sound=black=start=plan=armed=null;
        if(index==Home){
            main=Add("main","暂停拦截","",46,181,125,39,delegate{
                if(on)app.PauseMenu(main);else app.Resume();
            });
            tips.SetToolTip(Add("ghost","预览黑屏","eye",182,181,99,39,delegate{Page(Demo);}),"在面板中预览 4 秒，不会打开微信。单击即可返回。");
            sound=Add("switch","同步静音","sound",30,261,424,68,app.ToggleSound);
            sound.Note="黑屏时静音，离开后恢复原状态";
            tips.SetToolTip(sound,"共用该音频会话的小程序也可能暂时静音。离开后恢复原状态。");
            black=Add("switch","纯黑模式","screen",30,329,424,68,app.TogglePure);
            black.Note="隐藏黑屏上的提示文字和按钮";
            plan=Add("plan","定时拦截","clock",30,397,424,68,delegate{Page(Edit);});
            start=Add("switch","登录时启动","power",30,465,424,68,app.ToggleStartup);
            start.Note="登录 Windows 后自动在托盘运行";
            Add("quit","退出墨屏","exit",367,545,97,36,app.Quit);
            Caption();
        } else if(index==Edit){
            draft=app.State.Plan.Copy();
            armed=Add("switch","启用定时拦截","",30,69,424,68,delegate{draft.Armed=!draft.Armed;PaintDraft();});
            armed.Note="关闭后，墨屏将在运行期间持续拦截";
            for(int i=0;i<7;i++){
                int n=i;
                days[i]=Add("day","一二三四五六日"[i].ToString(),"",42+i*58,207,52,40,delegate{draft.Days^=1<<n;draft.Armed=true;PaintDraft();});
            }
            Add("small","工作日","",42,260,82,32,delegate{draft.Days=31;draft.Armed=true;PaintDraft();});
            Add("small","周末","",132,260,70,32,delegate{draft.Days=96;draft.Armed=true;PaintDraft();});
            Add("small","每天","",210,260,70,32,delegate{draft.Days=127;draft.Armed=true;PaintDraft();});
            for(int j=0;j<2;j++)for(int i=0;i<2;i++){
                int row=j,col=i;
                int x=156+i*148, y=362+j*61;
                string name=(j==0?"开始":"结束")+(i==0?"小时":"分钟");
                Add("step",name+"减少","minus",x,y,33,36,delegate{Step(row,col,-1);});
                Add("step",name+"增加","plus",x+100,y,33,36,delegate{Step(row,col,1);});
            }
            Add("secondary","取消","",22,526,118,44,delegate{Page(Home);});
            Add("save","保存计划","",150,526,312,44,Save);
            Caption();PaintDraft();
        } else if(index==Info){
            Add("save","返回主界面","",22,526,440,44,delegate{Page(Home);});
            Caption();
        } else {
            demoTimer.Start();AccessibleDescription="黑屏预览，单击或按 Esc 返回，4 秒后自动退出";
        }
        ResumeLayout(false);
        if(index==Home)Bind();
        RedrawSurface();
    }
    private void Step(int row,int col,int delta){
        int v=row==0?draft.From:draft.To;
        int h=v/60,m=v%60;
        if(col==0)h=(h+delta+24)%24;else m=(m+delta*5+60)%60;
        if(row==0)draft.From=h*60+m;else draft.To=h*60+m;
        draft.Armed=true;PaintDraft();
    }
    private void PaintDraft(){
        error="";armed.Flag(draft.Armed);
        for(int i=0;i<7;i++){days[i].Flag((draft.Days&(1<<i))!=0);days[i].AccessibleName="星期"+days[i].AccessibleName;}
        RedrawSurface();
    }
    private void Save(){
        if(draft.Armed && draft.Days==0)error="请至少选择一天。";
        else if(draft.Armed && draft.From==draft.To)error="起止时间不能相同。全天拦截可关闭定时功能。";
        else{
            if(!draft.Armed && (draft.Days==0||draft.From==draft.To)){draft=app.State.Plan.Copy();draft.Armed=false;}
            if(app.ApplyPlan(draft))Page(Home);
        }
        RedrawSurface();
    }
    internal void Sync(bool running,bool isCovered,bool hasWindow,bool mute,bool pure,bool login,string title,string description){
        string summary=app.State.Plan.Armed?app.State.Plan.Summary:"全天拦截，可按星期和时段设置";
        if(on==running&&covered==isCovered&&found==hasWindow&&muted==mute&&plain==pure&&startup==login&&heading==title&&detail==description&&note==summary)return;
        on=running;covered=isCovered;found=hasWindow;muted=mute;plain=pure;startup=login;heading=title;detail=description;note=summary;
        if(page==Home)Bind();
    }
    private void Bind(){
        main.Text=main.AccessibleName=on?"暂停拦截":heading=="等待定时开启"?"立即拦截":"恢复拦截";
        main.Flag(on);sound.Flag(muted);black.Flag(plain);start.Flag(startup);plan.Note=note;plan.Flag(app.State.Plan.Armed);
        AccessibleDescription=heading+"。"+detail;RedrawSurface();
    }
    private void Card(Graphics g,int y,int h){
        P.Fill(g,Art.C(0xe1e9e9),22,y,440,h,18);P.Fill(g,Color.White,22.8f,y+.8f,438.4f,h-1.6f,17.3f);
    }
    private void Line(Graphics g,int y,int x){P.Fill(g,Art.Soft,x,y,442-x,.8f,0);}
    private void HomePaint(Graphics g){
        P.Fill(g,Art.Ink,23,16,36,36,11);P.Moon(g,29,21,25,Art.Accent);
        P.Label(g,"墨屏",20,Art.Ink,68,12,68,43,true);
        P.Fill(g,Art.C(0xc7d5d6),123,26,1,16,0);
        P.Label(g,"微信视频号拦截",13,Art.Muted,137,16,170,36);
        if(on&&dark==null)dark=Landscape.Create(u,true);
        if(!on&&light==null)light=Landscape.Create(u,false);
        var st=g.Save();
        using(var mask=P.Path(new RectangleF(22,68,440,176),19))g.SetClip(mask,CombineMode.Intersect);
        g.DrawImage(on?dark:light,new RectangleF(22,68,440,176));g.Restore(st);
        P.Fill(g,on?Art.Accent:Art.C(0xffcc92),47,109,9,9,5);
        P.Label(g,heading,25,Color.White,63,90,272,46,true);
        P.Label(g,detail,13,Art.C(0xd0e1e6),45,134,313,28);
        Card(g,260,274);Line(g,329,89);Line(g,397,89);Line(g,465,89);
        P.Fill(g,on&&found?Art.Teal:Art.C(0x85999f),28,559,7,7,4);
        string status=on?(covered?"正在遮挡视频号":found?"已检测到微信窗口":"等待微信窗口"):"当前未拦截";
        P.Label(g,status+"   ·   仅在本机运行",12,Art.Muted,44,545,296,36);
    }
    private void DrawPlan(Graphics g){
        P.Label(g,"定时拦截",19,Art.Ink,66,12,310,43,true);
        Card(g,68,70);Card(g,151,158);Card(g,322,185);
        P.Label(g,"重复日期",15,Art.Ink,42,164,190,32,true);
        P.Label(g,"按开始日期计算",12,Art.Muted,328,164,132,32);
        P.Label(g,"拦截时段",15,Art.Ink,42,329,110,33,true);
        P.Label(g,"小时",12,Art.Muted,156,329,133,33,false,true);
        P.Label(g,"分钟",12,Art.Muted,304,329,133,33,false,true);
        for(int j=0;j<2;j++){
            int t=j==0?draft.From:draft.To,y=362+j*61;
            P.Label(g,j==0?"开始":draft.From<draft.To?"结束":"次日结束",14,Art.Muted,42,y,98,36);
            P.Label(g,(t/60).ToString("00"),20,Art.Ink,189,y,67,36,true,true);
            P.Label(g,(t%60).ToString("00"),20,Art.Ink,337,y,67,36,true,true);
            P.Label(g,":",17,Art.Muted,288,y-2,17,36,true,true);
        }
        Line(g,410,42);
        string msg=error!=""?error:draft.Armed?draft.Summary:"定时已关闭，保存后将恢复全天拦截";
        P.Label(g,msg,12.5f,error!=""?Art.C(0xaf3c39):Art.Teal,42,464,398,34,true);
    }
    private void DrawHelp(Graphics g){
        P.Label(g,"帮助与关于",19,Art.Ink,66,12,310,43,true);
        Card(g,68,439);
        P.Fill(g,Art.Ink,43,90,48,48,13);P.Moon(g,50,97,35,Art.Accent);
        P.Label(g,"墨屏   v"+Controller.Version,18,Art.Ink,104,84,310,33,true);
        P.Label(g,"适用于 Windows 电脑端微信",13,Art.Muted,104,114,320,25);
        Line(g,156,43);
        string[,] help={
            {"怎样离开黑屏？","点击微信左侧的聊天图标。单独的视频号窗口可以用","Alt + F4 关闭。按 Esc 可以收起墨屏面板。"},
            {"为什么小程序也可能变静音？","微信可能让视频号与小程序共用音频会话。离开后恢复","原有状态。若需要保留声音，可以关闭「同步静音」。"},
            {"拦截范围","检测微信窗口和内嵌页面标题。页面加载时可能短暂露出","画面或声音。聊天视频、直播和小窗不保证全部覆盖。"},
            {"隐私与后台运行","本机处理，无需联网，不保存聊天或观看记录。关闭面板","后仍在托盘运行。右键月亮图标可以暂停或退出。"}
        };
        for(int i=0;i<4;i++){
            int y=167+i*83;
            P.Label(g,help[i,0],14,Art.Ink,43,y,401,26,true);
            P.Label(g,help[i,1],12.8f,Art.Muted,43,y+27,401,22);
            P.Label(g,help[i,2],12.8f,Art.Muted,43,y+48,401,22);
        }
    }
    private void RedrawSurface(){
        surfaceDirty=true;
        Invalidate(true);
    }
    // Controls and form paint from the same opaque, physical-pixel backdrop.
    // This works even when Windows invalidates only one child window.
    internal void PaintBackdrop(Graphics target,Rectangle source){
        target.Clear(BackColor);
        if(!ready || layout || ClientSize.Width<1 || ClientSize.Height<1)return;
        if(surface==null || surface.Size!=ClientSize){
            if(surface!=null)surface.Dispose();
            surface=new Bitmap(ClientSize.Width,ClientSize.Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            surfaceDirty=true;
        }
        if(surfaceDirty){
            using(var layer=Graphics.FromImage(surface)){
                layer.Clear(BackColor);
                DrawSurface(layer);
            }
            surfaceDirty=false;
        }
        target.DrawImage(surface,new Rectangle(Point.Empty,source.Size),source,GraphicsUnit.Pixel);
    }
    protected override void OnPaint(PaintEventArgs e){
        PaintBackdrop(e.Graphics,ClientRectangle);
    }
    private void DrawSurface(Graphics g){
        P.Prepare(g,u);
        if(page==Demo){
            g.Clear(Color.Black);
            if(!plain){
                P.Moon(g,220,212,44,Art.Accent);
                P.Label(g,"视频号已遮挡",19,Art.C(0xe5eeed),0,275,W,37,true,true);
                P.Label(g,"点击任意位置返回，或等待 4 秒",13,Art.C(0xa4b1b5),0,317,W,29,false,true);
            }
            return;
        }
        if(page==Home)HomePaint(g);else if(page==Edit)DrawPlan(g);else DrawHelp(g);
        using(var p=new Pen(Art.C(0xd0dcdc),1/u))g.DrawRectangle(p,0,0,(Width-1)/u,(Height-1)/u);
    }
    protected override void OnFormClosing(FormClosingEventArgs e){
        if(e.CloseReason==CloseReason.UserClosing&&!app.Closing){e.Cancel=true;Hide();}
        else if(!app.Closing)app.Quit();
        base.OnFormClosing(e);
    }
    protected override void Dispose(bool disposing){
        ready=false;
        if(disposing){if(surface!=null)surface.Dispose();if(dark!=null)dark.Dispose();if(light!=null)light.Dispose();demoTimer.Dispose();tips.Dispose();}
        base.Dispose(disposing);
    }
}
}
