using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Threading;
using System.IO;

namespace MoPing {
internal static class WindowTest {
    [DllImport("gdi32.dll",SetLastError=true)]
    private static extern bool BitBlt(IntPtr destination,int x,int y,int width,int height,IntPtr source,int sx,int sy,uint rop);
    private static int bad=0;
    // Inspect only our own live controls after their normal WM_PAINT passes.
    private static void Sample(Dashboard f,string name,bool check){
        using(var bmp=new Bitmap(f.Width,f.Height,PixelFormat.Format24bppRgb)){
            using(var target=Graphics.FromImage(bmp)){
                Copy(f,target,Point.Empty);
                foreach(Control c in f.Controls)if(c.Visible)Copy(c,target,c.Location);
            }
            bmp.Save(name+".png",ImageFormat.Png);
            if(!check)return;
            int blacks=0,wrong=0;
            for(int y=0;y<bmp.Height;y++)for(int x=0;x<bmp.Width;x++){
                int rgb=bmp.GetPixel(x,y).ToArgb()&0xffffff;
                if(rgb==0 && y>bmp.Height*.45 && y<bmp.Height*.89)blacks++;
                if(rgb==0x9af1cf && ((y<bmp.Height*.11 && x>bmp.Width*.65) || y>bmp.Height*.91 || (x>bmp.Width*.38 && y>bmp.Height*.3 && y<bmp.Height*.39)))wrong++;
            }
            if(blacks+wrong>0)bad++;
            Console.WriteLine(name+" "+bmp.Width+"x"+bmp.Height+" black pixels on card="+blacks+" stray mint pixels="+wrong);
        }
    }
    private static void Copy(Control c,Graphics target,Point pos){
        using(var source=c.CreateGraphics()){
            IntPtr src=source.GetHdc(),dst=target.GetHdc();
            try{
                if(!BitBlt(dst,pos.X,pos.Y,c.Width,c.Height,src,0,0,0x00CC0020))throw new Exception("Cannot read client area");
            } finally {source.ReleaseHdc(src);target.ReleaseHdc(dst);}
        }
    }
    [STAThread]static int Main(){
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        using(var ev=new EventWaitHandle(false,EventResetMode.AutoReset))
        using(var controller=new Controller(true,ev)){
            var flags=BindingFlags.Instance|BindingFlags.NonPublic;
            typeof(Controller).GetMethod("Sync",flags).Invoke(controller,null);
            var f=(Dashboard)typeof(Controller).GetField("panel",flags).GetValue(controller);
            var fit=typeof(Dashboard).GetMethod("Fit",flags);
            var t=new System.Windows.Forms.Timer{Interval=170};
            int i=0;
            f.Shown+=delegate{t.Start();};
            t.Tick+=delegate{
                switch(i++){
                    case 0:Sample(f,"home",true);foreach(Control c in f.Controls)c.Invalidate();break;
                    case 1:Sample(f,"refresh",true);f.Page(1);break;
                    case 2:Sample(f,"schedule",false);f.Page(2);break;
                    case 3:Sample(f,"help",false);f.Page(0);break;
                    case 4:Sample(f,"returned",true);fit.Invoke(f,new object[]{1.25f});break;
                    case 5:Sample(f,"dpi125",true);fit.Invoke(f,new object[]{1f});break;
                    case 6:Sample(f,"dpi100",true);f.Hide();f.Show();break;
                    case 7:Sample(f,"reshow",true);t.Stop();controller.Quit();break;
                }
            };
            f.Show();Application.Run(controller);
            t.Dispose();
        }
        return bad;
    }
}
}
