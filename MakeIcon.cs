using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
class MakeIcon{
 static byte[] Frame(Image src,int n,string png){using(var b=new Bitmap(n,n,PixelFormat.Format32bppArgb))using(var g=Graphics.FromImage(b)){g.Clear(Color.Transparent);g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;int pad=Math.Max(1,n/32);g.DrawImage(src,new Rectangle(pad,pad,n-2*pad,n-2*pad),new Rectangle(90,90,1074,1074),GraphicsUnit.Pixel);if(png!=null)b.Save(png,ImageFormat.Png);using(var ms=new MemoryStream()){b.Save(ms,ImageFormat.Png);return ms.ToArray();}}}
 static void Main(string[] args){using(var src=Image.FromFile(Path.Combine(args[0],"icon-source.png"))){int[] sizes={16,20,24,32,40,48,64,128,256};byte[][] frames=new byte[sizes.Length][];for(int i=0;i<sizes.Length;i++)frames[i]=Frame(src,sizes[i],sizes[i]==256?Path.Combine(args[0],"app-icon.png"):null);using(var w=new BinaryWriter(File.Create(Path.Combine(args[0],"app.ico")))){w.Write((ushort)0);w.Write((ushort)1);w.Write((ushort)sizes.Length);int off=6+16*sizes.Length;for(int i=0;i<sizes.Length;i++){w.Write((byte)(sizes[i]==256?0:sizes[i]));w.Write((byte)(sizes[i]==256?0:sizes[i]));w.Write((byte)0);w.Write((byte)0);w.Write((ushort)1);w.Write((ushort)32);w.Write(frames[i].Length);w.Write(off);off+=frames[i].Length;}foreach(var f in frames)w.Write(f);}}}
}