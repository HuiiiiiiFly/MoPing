using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using P=MoPing.PaintKit;
namespace MoPing {
// The night landscape is rendered at the actual monitor scale and reused until it changes.
internal static class Landscape {
    private static Color Hex(int rgb){return Color.FromArgb(255,(rgb>>16)&255,(rgb>>8)&255,rgb&255);}
    private static PointF Pt(float x,float y){return new PointF(x,y);}
    private static void Ridge(Graphics g,int color,params PointF[] points){
        using(var path=new GraphicsPath())
        using(var b=new SolidBrush(Hex(color))){
            path.AddCurve(points,.25f);
            path.AddLine(points[points.Length-1],Pt(450,182));path.AddLine(Pt(450,182),Pt(0,182));
            path.CloseFigure();g.FillPath(b,path);
        }
    }
    private static void Tree(Graphics g,Brush b,float x,float y,float h,Random random){
        float w=h*.18f;
        g.FillRectangle(b,x-h*.015f,y-h*.83f,h*.03f,h*.83f);
        for(int i=0;i<8;i++){
            float baseY=y-h+h*(.19f+i*.098f), radius=w*(.26f+.11f*i);
            for(int d=-1;d<=1;d+=2){
                float r=d*radius*(float)(.75+random.NextDouble()*.5);
                g.FillPolygon(b,new PointF[]{ Pt(x,baseY-h*(.19f+.012f*i)),
                    Pt(x+r*.55f,baseY-h*.065f),Pt(x+r*.45f,baseY-h*.07f),
                    Pt(x+r,baseY),Pt(x+r*.40f,baseY-h*.025f),Pt(x,baseY+h*.013f)});
            }
        }
    }
    internal static Bitmap Create(float u,bool on){
        int w=P.Px(440*u),h=P.Px(176*u);
        var img=new Bitmap(w,h,PixelFormat.Format32bppPArgb);
        using(var g=Graphics.FromImage(img)){
            P.Prepare(g,u);
            var rnd=new Random(421);
            using(var bg=new LinearGradientBrush(new RectangleF(0,-1,440,180),Hex(on?0x10243a:0x292f48),Hex(on?0x64b9b3:0xac919e),90f))g.FillRectangle(bg,0,0,441,178);
            using(var path=new GraphicsPath()){
                path.AddEllipse(221,-64,300,300);
                using(var light=new PathGradientBrush(path)){
                    light.CenterColor=Color.FromArgb(123,Hex(on?0x8fe5dc:0xf7c1aa));light.SurroundColors=new[]{Color.Transparent};
                    g.FillPath(light,path);
                }
            }
            for(int i=0;i<69;i++){
                float x=rnd.Next(85,438),y=rnd.Next(4,93),r=(float)(rnd.NextDouble()*1.35+.4);
                using(var b=new SolidBrush(Color.FromArgb(65+rnd.Next(145),Color.White)))g.FillEllipse(b,x,y,r,r);
            }
            using(var b=new SolidBrush(Color.FromArgb(195,Color.White))){
                P.Star(g,b,276,31,2.6f);P.Star(g,b,396,22,2);P.Star(g,b,317,60,1.9f);
            }
            for(int j=0;j<14;j++){
                float r=20+j*1.45f;
                using(var b=new SolidBrush(Color.FromArgb(7,Hex(0xd6fff3))))g.FillEllipse(b,359-r,47-r,2*r,2*r);
            }
            using(var moon=new SolidBrush(Hex(on?0xe2fff2:0xffebcf)))g.FillEllipse(moon,339,27,40,40);
            using(var pen=new Pen(Color.FromArgb(75,Color.White),.65f)) {
                g.DrawLine(pen,305,73,371,73);g.DrawLine(pen,350,76,388,76);g.DrawLine(pen,331,71,356,71);
            }
            Ridge(g,on?0x529399:0x877d92,Pt(0,98),Pt(220,103),Pt(271,80),Pt(290,87),Pt(312,76),Pt(326,82),Pt(339,89),Pt(354,96),Pt(382,82),Pt(400,78),Pt(417,65),Pt(445,77));
            Ridge(g,on?0x306975:0x565972,Pt(0,118),Pt(213,90),Pt(244,79),Pt(269,89),Pt(280,87),Pt(308,97),Pt(339,104),Pt(365,100),Pt(381,95),Pt(404,88),Pt(422,73),Pt(447,68));
            Ridge(g,on?0x204959:0x3b4761,Pt(0,112),Pt(213,69),Pt(235,65),Pt(254,81),Pt(273,94),Pt(298,101),Pt(329,110),Pt(370,107),Pt(396,96),Pt(412,82),Pt(449,72));
            using(var water=new LinearGradientBrush(new RectangleF(0,108,440,70),Hex(on?0x72b6b3:0xa59aaa),Hex(on?0x184153:0x303955),90f))g.FillRectangle(water,0,109,441,70);
            for(int i=0;i<150;i++){
                int y=rnd.Next(110,172),x=200+rnd.Next(234);
                using(var pen=new Pen(Color.FromArgb(rnd.Next(18,70),i%2==0?Color.White:Hex(0x132b42)),.6f))g.DrawLine(pen,x,y,x+rnd.Next(4,29),y);
            }
            for(int i=0;i<39;i++){
                int y=110+rnd.Next(52),l=rnd.Next(1,16);
                float x=359+(float)(rnd.NextDouble()-.5)*(y-87)*.52f;
                using(var pen=new Pen(Color.FromArgb(rnd.Next(58,157),Hex(0xedffee)),.78f))g.DrawLine(pen,x-l/2f,y,x+l/2f,y);
            }
            Ridge(g,0x123243,Pt(0,83),Pt(187,90),Pt(240,102),Pt(271,114),Pt(308,124),Pt(337,128),Pt(290,131),Pt(266,140),Pt(279,154),Pt(350,180),Pt(442,180));
            Ridge(g,0x102f3e,Pt(0,182),Pt(275,182),Pt(363,160),Pt(387,139),Pt(405,124),Pt(382,123),Pt(367,120),Pt(393,112),Pt(411,101),Pt(445,94));
            using(var b=new SolidBrush(Hex(0x102f3e)))for(int i=0;i<38;i++){
                float x=rnd.Next(386,445);Tree(g,b,x,119-(x-386)*.42f,rnd.Next(5,19),rnd);
            }
            Ridge(g,0x0c2332,Pt(0,166),Pt(260,187),Pt(332,174),Pt(376,158),Pt(414,146),Pt(448,135));
            using(var b=new SolidBrush(Hex(0x0c2332))){
                for(int i=0;i<35;i++){
                    float x=rnd.Next(371,445);Tree(g,b,x,166-(x-371)*.42f,rnd.Next(6,26),rnd);
                }
                Tree(g,b,397,158,48,rnd);Tree(g,b,416,152,70,rnd);Tree(g,b,430,151,51,rnd);
                Tree(g,b,256,129,33,rnd);Tree(g,b,269,134,24,rnd);
            }
            using(var dim=new LinearGradientBrush(new RectangleF(0,0,340,176),Hex(0x112738),Color.Transparent,0f)){
                dim.WrapMode=WrapMode.TileFlipX;dim.InterpolationColors=new ColorBlend{Colors=new[]{Hex(0x102637),Hex(0x102637),Color.FromArgb(225,Hex(0x102637)),Color.FromArgb(0,Hex(0x102637))},Positions=new[]{0f,.37f,.58f,1f}};
                g.FillRectangle(dim,0,0,340,177);
            }
        }
        return img;
    }
}
}
