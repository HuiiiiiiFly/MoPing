using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using P=MoPing.PaintKit;

namespace MoPing {
internal static class Art {
    internal static readonly Color Teal=C(0x0b7968),Ink=C(0x132c39),Muted=C(0x576e78),Soft=C(0xe2eae9),
        Accent=C(0x9af1cf),Quiet=C(0xe8f6f0),Background=C(0xf5f8f8);
    internal static Color C(int x){return Color.FromArgb(255,(x>>16)&255,(x>>8)&255,x&255);}
    internal static void Icon(Graphics g,string type,Color c,float x,float y,float size){
        var state=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(size/24f,size/24f);
        using(var p=new Pen(c,1.75f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round})
        using(var b=new SolidBrush(c)){
            switch(type){
                case "sound":
                    g.DrawPolygon(p,new PointF[]{new PointF(3,9),new PointF(7,9),new PointF(12,5),new PointF(12,19),new PointF(7,15),new PointF(3,15)});
                    g.DrawArc(p,11,8,6,8,-63,126);g.DrawArc(p,9,5,12,14,-58,116);break;
                case "screen":
                    using(var rect=P.Path(new RectangleF(2,4,20,14),3))g.DrawPath(p,rect);
                    g.DrawLine(p,9,21,15,21);g.DrawLine(p,12,18,12,21);g.FillRectangle(b,6,8,12,6);break;
                case "clock":
                    g.DrawEllipse(p,3,3,18,18);g.DrawLines(p,new Point[]{new Point(12,7),new Point(12,12),new Point(16,14)});break;
                case "power":g.DrawArc(p,3,3,18,18,-57,294);g.DrawLine(p,12,2,12,11);break;
                case "play":g.FillPolygon(b,new Point[]{new Point(6,3),new Point(20,12),new Point(6,21)});break;
                case "pause":P.Fill(g,c,5,4,5,16,1.5f);P.Fill(g,c,14,4,5,16,1.5f);break;
                case "eye":g.DrawBezier(p,1,12,7,2,17,2,23,12);g.DrawBezier(p,1,12,7,22,17,22,23,12);g.DrawEllipse(p,9,9,6,6);break;
                case "down":g.DrawLines(p,new Point[]{new Point(6,9),new Point(12,15),new Point(18,9)});break;
                case "right":g.DrawLines(p,new Point[]{new Point(9,6),new Point(15,12),new Point(9,18)});break;
                case "back":g.DrawLine(p,3,12,21,12);g.DrawLines(p,new Point[]{new Point(10,5),new Point(3,12),new Point(10,19)});break;
                case "x":g.DrawLine(p,5,5,19,19);g.DrawLine(p,19,5,5,19);break;
                case "min":g.DrawLine(p,4,13,20,13);break;
                case "info":g.DrawEllipse(p,2,2,20,20);g.DrawLine(p,12,11,12,17);g.FillEllipse(b,10.7f,6,2.6f,2.6f);break;
                case "exit":g.DrawLines(p,new Point[]{new Point(12,3),new Point(4,3),new Point(4,21),new Point(12,21)});
                    g.DrawLine(p,10,12,21,12);g.DrawLines(p,new Point[]{new Point(17,8),new Point(21,12),new Point(17,16)});break;
                case "check":g.DrawLines(p,new Point[]{new Point(4,12),new Point(10,18),new Point(20,6)});break;
                case "plus":g.DrawLine(p,12,5,12,19);g.DrawLine(p,5,12,19,12);break;
                case "minus":g.DrawLine(p,4,12,20,12);break;
            }
        }
        g.Restore(state);
    }
}
internal class Tile:Button{
    internal bool Hot,Down,On;
    internal float U=1;
    internal string Kind,Symbol,Note="";
    internal Rectangle Logical;
    internal Tile(string kind,string text,string symbol,EventHandler click){
        Kind=kind;Symbol=symbol;Text=AccessibleName=text;
        FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;BackColor=Art.Background;UseVisualStyleBackColor=false;
        SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.UserPaint|ControlStyles.Opaque,true);
        SetStyle(ControlStyles.SupportsTransparentBackColor,false);
        Cursor=Cursors.Hand;Click+=click;
    }
    internal void Place(float u){
        U=u;
        var r=Logical;
        SetBounds(P.Px(r.Left*u),P.Px(r.Top*u),P.Px(r.Right*u)-P.Px(r.Left*u),P.Px(r.Bottom*u)-P.Px(r.Top*u));
        Invalidate();
    }
    internal void Flag(bool value){
        On=value;AccessibleName=Text+(Note==""?"":"，"+Note)+(Kind=="switch" || Kind=="day" || Kind=="plan"?(On?"，已开启":"，已关闭"):"");
        Invalidate();
    }
    protected override void OnMouseEnter(EventArgs e){Hot=true;Invalidate();base.OnMouseEnter(e);}
    protected override void OnMouseLeave(EventArgs e){Hot=Down=false;Invalidate();base.OnMouseLeave(e);}
    protected override void OnMouseDown(MouseEventArgs e){Down=true;Invalidate();base.OnMouseDown(e);}
    protected override void OnMouseUp(MouseEventArgs e){Down=false;Invalidate();base.OnMouseUp(e);}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;
        var host=Parent as Dashboard;
        if(host!=null)host.PaintBackdrop(g,Bounds);else g.Clear(BackColor);
        P.Prepare(g,U);
        float w=Width/U,h=Height/U,m=h/2;
        Color fg=Art.Ink,sub=Art.Muted,mint=Art.Teal;
        if(Kind=="switch" || Kind=="plan"){
            if(Hot)P.Fill(g,Art.C(Down?0xe8f2f2:0xf5f9f9),0,2,w,h-4,11);
            if(Symbol!=""){
                P.Fill(g,On?Art.Quiet:Art.C(0xf1f4f6),12,m-17,34,34,10);
                Art.Icon(g,Symbol,On?mint:sub,19,m-10,20);
            }
            float x=Symbol==""?13:59;
            P.Label(g,Text,14.5f,fg,x,m-24,w-x-92,25,true);
            P.Label(g,Note,12,sub,x,m+1,w-x-78,22);
            if(Kind=="plan"){
                P.Label(g,On?"已开启":"未开启",12.5f,On?mint:sub,w-90,m-14,58,28,false,true);
                Art.Icon(g,"right",sub,w-31,m-9,18);
            }else{
                P.Fill(g,On?mint:Art.C(0xb4c1c8),w-56,m-11,42,22,11);
                g.FillEllipse(Brushes.White,w-(On?33:53),m-8,16,16);
            }
        } else if(Kind=="icon"){
            if(Hot)P.Fill(g,Symbol=="x"?Art.C(0xf7e2e2):Art.Soft,1,1,w-2,h-2,9);
            Art.Icon(g,Symbol,Symbol=="x"&&Hot?Art.C(0xb83c3c):sub,w/2-9,m-9,18);
        } else if(Kind=="main"){
            P.Fill(g,Down?Art.C(0x68d9b2):Hot?Art.C(0xb7f8df):Art.Accent,0,0,w,h,11);
            Art.Icon(g,On?"pause":"play",fg,On?13:22,m-8,16);
            P.Label(g,Text,14,fg,On?33:44,Down?1:0,w-40,h,true,false);
            if(On)Art.Icon(g,"down",fg,w-27,m-8,16);
        } else if(Kind=="ghost" || Kind=="quit"){
            bool pale=Kind=="ghost";
            var c=pale?Art.C(0xe5f5f1):sub;
            if(Hot)P.Fill(g,pale?Art.C(0x294454):Art.Soft,0,0,w,h,9);
            Art.Icon(g,Symbol,c,9,m-8,16);P.Label(g,Text,12.5f,c,30,0,w-31,h,false);
        }else if(Kind=="step"){
            if(Hot)P.Fill(g,Art.Soft,0,0,w,h,9);
            Art.Icon(g,Symbol,mint,w/2-9,m-9,18);
        }else{
            bool accent=Kind=="save"|| (Kind=="day"&&On);
            P.Fill(g,accent?(Hot?Art.C(0x085d54):mint):Hot?Art.Soft:Art.C(0xebf1f1),0,0,w,h,10);
            P.Label(g,Text,Kind=="small"?12.5f:14,accent?Color.White:fg,0,Down?1:0,w,h,true,true);
        }
        if(Focused && ShowFocusCues){
            using(var pen=new Pen(Color.FromArgb(85,167,208),1.6f))
            using(var path=P.Path(new RectangleF(1,1,w-2,h-2),9))g.DrawPath(pen,path);
        }
    }
}
}
