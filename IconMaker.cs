using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Collections.Generic;
using MoPing;
class IconMaker{
    public static void Main(){
        int[] sizes={16,20,24,32,40,48,64,96,128,256};
        var layers=new List<byte[]>();
        using(var output=new BinaryWriter(File.Create("Moon.ico"))){
            output.Write((short)0);output.Write((short)1);output.Write((short)sizes.Length);
            int offset=6+16*sizes.Length;
            foreach (int size in sizes){
                using(var bmp=new Bitmap(size,size,PixelFormat.Format32bppArgb))
                using(var g=Graphics.FromImage(bmp))
                using(var ms=new MemoryStream()){
                    PaintKit.Prepare(g,size/100f);
                    PaintKit.Fill(g,PaintKit.Ink,0,0,100,100,24);
                    PaintKit.Moon(g,13,11,76,PaintKit.Mint);
                    bmp.Save(ms,ImageFormat.Png);
                    byte[] data=ms.ToArray();
                    output.Write((byte)size);output.Write((byte)size);output.Write((short)0);
                    output.Write((short)1);output.Write((short)32);output.Write(data.Length);output.Write(offset);
                    offset+=data.Length;layers.Add(data);
                }
            }
            foreach(var b in layers)output.Write(b);
        }
    }
}
