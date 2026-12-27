using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MoPing {
internal static class PaintKit {
    public static readonly Color Ink=Color.FromArgb(19,35,44), Mint=Color.FromArgb(113,232,191),
      Grey=Color.FromArgb(88,108,117), Paper=Color.FromArgb(245,248,248);
    internal static int Px(double n) {return (int)Math.Round(n);}
    internal static GraphicsPath Path(RectangleF b,float r){
        var p=new GraphicsPath();
        r=Math.Max(0,Math.Min(r,Math.Min(b.Width,b.Height)/2));
        if(r==0){p.AddRectangle(b);return p;}
        p.AddArc(b.X,b.Y,2*r,2*r,180,90);
        p.AddArc(b.Right-2*r,b.Y,2*r,2*r,270,90);
        p.AddArc(b.Right-2*r,b.Bottom-2*r,2*r,2*r,0,90);
        p.AddArc(b.X,b.Bottom-2*r,2*r,2*r,90,90);p.CloseFigure();
        return p;
    }
    internal static void Fill(Graphics g,Color c,float x,float y,float w,float h,float radius){
        using(var p=Path(new RectangleF(x,y,w,h),radius))
        using(var b=new SolidBrush(c))g.FillPath(b,p);
    }
    internal static void Label(Graphics g,string text,float size,Color c,float x,float y,float w,float h,bool bold=false,bool center=false){
        using(var font=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
        using(var b=new SolidBrush(c))
        using(var format=new StringFormat(StringFormatFlags.NoWrap)){
            format.Alignment=center?StringAlignment.Center:StringAlignment.Near;
            format.LineAlignment=StringAlignment.Center;
            format.Trimming=StringTrimming.EllipsisCharacter;
            g.DrawString(text,font,b,new RectangleF(x,y,w,h),format);
        }
    }
    internal static void Star(Graphics g,Brush brush,float x,float y,float r){
        using(var p=new GraphicsPath()){
            p.AddBezier(x,y-r,x+r*.18f,y-r*.24f,x+r*.24f,y-r*.18f,x+r,y);
            p.AddBezier(x+r,y,x+r*.24f,y+r*.18f,x+r*.18f,y+r*.24f,x,y+r);
            p.AddBezier(x,y+r,x-r*.18f,y+r*.24f,x-r*.24f,y+r*.18f,x-r,y);
            p.AddBezier(x-r,y,x-r*.24f,y-r*.18f,x-r*.18f,y-r*.24f,x,y-r);
            g.FillPath(brush,p);
        }
    }
    internal static void Moon(Graphics g,float x,float y,float size,Color color){
        var st=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(size/100f,size/100f);
        using(var b=new SolidBrush(color))
        using(var p=new GraphicsPath()){
            p.AddBezier(45,5,20,6,2,26,3,52);
            p.AddBezier(3,52,4,78,25,97,51,96);
            p.AddBezier(51,96,72,95,89,81,94,62);
            p.AddBezier(94,62,65,76,34,58,34,32);
            p.AddBezier(34,32,34,21,38,12,45,5);
            g.FillPath(b,p);Star(g,b,73,25,20);
        }
        g.Restore(st);
    }
    internal static void Prepare(Graphics g,float scale){
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        g.ScaleTransform(scale,scale);
    }
}
internal sealed class ActionButton : Button {
    private bool over,down;
    internal Color Normal,Active,TextColor;
    internal int Radius=9;
    internal float SizePx=14;
    internal float Unit=1;


    public ActionButton(string name,EventHandler action){
        Text=AccessibleName=name; Click+=action; UseVisualStyleBackColor=false;
        FlatStyle=FlatStyle.Flat; FlatAppearance.BorderSize=0;
        SetStyle(ControlStyles.Opaque|ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);
        BackColor=Color.Black; Cursor=Cursors.Hand;
        Normal=PaintKit.Ink; Active=PaintKit.Grey; TextColor=Color.White;
    }
    protected override void OnMouseEnter(EventArgs e){over=true;Invalidate();base.OnMouseEnter(e);}
    protected override void OnMouseLeave(EventArgs e){over=down=false;Invalidate();base.OnMouseLeave(e);}
    protected override void OnMouseDown(MouseEventArgs e){down=true;Invalidate();base.OnMouseDown(e);}
    protected override void OnMouseUp(MouseEventArgs e){down=false;Invalidate();base.OnMouseUp(e);}
    protected override bool ShowFocusCues {get {return base.ShowFocusCues;}}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.Clear(BackColor);PaintKit.Prepare(g,Unit);
        float w=Width/Unit,h=Height/Unit;
        var c=over?Active:Normal;
        PaintKit.Fill(g,c,0,0,w,h,Radius);
        PaintKit.Label(g,Text,SizePx,TextColor,0,down?1:0,w,h,true,true);
        if(Focused && ShowFocusCues){
            using(var pen=new Pen(Color.FromArgb(88,165,215),1.3f))
            using(var p=PaintKit.Path(new RectangleF(1,1,w-2,h-2),Radius))g.DrawPath(pen,p);
        }
    }
    internal void At(float u,int x,int y,int width,int height) {
        Unit=u;SetBounds(PaintKit.Px(u*x),PaintKit.Px(u*y),PaintKit.Px(u*width),PaintKit.Px(u*height));
        Invalidate();
    }
}
}
