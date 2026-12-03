using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

partial class App {
 Bitmap wideBackdrop;
 Image wideScene;
 Size wideSize;
 bool wideWithPlayer;
 bool HasWideScene {get{return dark&&!compact;}}
 void PaintWideScene(Graphics g,Point offset){
  Size s=ClientSize;if(s.Width<2||s.Height<2)return;
  if(wideBackdrop==null||wideSize!=s||wideWithPlayer!=playerExpanded){
   if(wideBackdrop!=null)wideBackdrop.Dispose();
   if(wideScene==null)wideScene=SpeakerArt.Load("scene.png");
   wideBackdrop=new Bitmap(s.Width,s.Height,PixelFormat.Format32bppPArgb);
   wideSize=s;wideWithPlayer=playerExpanded;
   using(var canvas=Graphics.FromImage(wideBackdrop)){
    canvas.SmoothingMode=SmoothingMode.AntiAlias;canvas.InterpolationMode=InterpolationMode.HighQualityBicubic;
    Rectangle full=new Rectangle(Point.Empty,s);
    using(var brush=new LinearGradientBrush(full,Color.FromArgb(22,16,34),Color.FromArgb(50,30,73),32f)){
     brush.InterpolationColors=new ColorBlend{Colors=new[]{Color.FromArgb(22,17,34),Color.FromArgb(29,20,43),Color.FromArgb(54,34,77)},Positions=new[]{0f,.54f,1f}};
     canvas.FillRectangle(brush,full);
    }
    // A single, continuous scene. The original photograph keeps its proportions.
    int imageH=(int)Math.Round(s.Height*(playerExpanded?.83:1.04));
    int imageW=(int)Math.Round(imageH*wideScene.Width/(double)wideScene.Height);
    int imageX=(int)Math.Round(s.Width*.76-imageW*.5);
    int imageY=playerExpanded?-(int)(s.Height*.10):-(int)(s.Height*.02);
    using(var layer=new Bitmap(s.Width,s.Height,PixelFormat.Format32bppArgb)){
     using(var cg=Graphics.FromImage(layer)){
      cg.Clear(Color.Transparent);cg.InterpolationMode=InterpolationMode.HighQualityBicubic;
      cg.DrawImage(wideScene,new Rectangle(imageX,imageY,imageW,imageH));
     }
     var data=layer.LockBits(full,ImageLockMode.ReadWrite,PixelFormat.Format32bppArgb);
     try{
      int stride=Math.Abs(data.Stride);byte[] bytes=new byte[stride*s.Height];Marshal.Copy(data.Scan0,bytes,0,bytes.Length);
      double start=s.Width*.39,finish=s.Width*.57;
      for(int y=0;y<s.Height;y++)for(int x=0;x<s.Width;x++){
       double t=Math.Max(0,Math.Min(1,(x-start)/(finish-start)));double a=t*t*(3-2*t);
       if(playerExpanded){double z=Math.Max(0,Math.Min(1,(s.Height*.68-y)/(s.Height*.15)));a*=z*z*(3-2*z);}
       int p=y*stride+x*4+3;bytes[p]=(byte)Math.Round(bytes[p]*a);
      }
      Marshal.Copy(bytes,0,data.Scan0,bytes.Length);
     }finally{layer.UnlockBits(data);}
     canvas.DrawImageUnscaled(layer,0,0);
    }
   }
  }
  g.DrawImageUnscaled(wideBackdrop,-offset.X,-offset.Y);
 }
 void DisposeWideScene(){if(wideBackdrop!=null){wideBackdrop.Dispose();wideBackdrop=null;}if(wideScene!=null){wideScene.Dispose();wideScene=null;}}
 protected override void Dispose(bool disposing){if(disposing)DisposeWideScene();base.Dispose(disposing);}
 void SyncWideScene(){if(art!=null){art.Visible=!compact&&!HasWideScene;art.Invalidate();}Invalidate(true);}
}
