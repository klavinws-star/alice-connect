using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
partial class App {
 sealed partial class MusicWidget {
  // A continuous low-resolution light field; UI and artwork are composed at native pixel density.
  static readonly float[] gauss=GaussianTable();[ThreadStatic] static byte[] fieldBytes;[ThreadStatic] static float[] fieldY1,fieldY2,fieldY3;
  static float[] GaussianTable(){var a=new float[1025];for(int i=0;i<a.Length;i++)a[i]=(float)Math.Exp(-i*8.0/1024);return a;}
  static float G(float x){int i=(int)(x*x*128);return i>=1024?0:gauss[i];}
  static float Sat(float x){return Math.Max(0,Math.Min(1,x));}
  static float Band(float[] b,int i){return b==null||i>=b.Length?0:b[i];}
  static void PaintFluidField(Graphics g,Size size,Color top,Color bottom,Color accent,Color secondary,bool light,int mode,float level,float hit,float[] bands,double phase,int intensity,float beatAge){
   int w=Math.Max(64,Math.Min(168,size.Width/2)),h=Math.Max(32,Math.Min(96,size.Height/2));
   float strength=Sat(level*1.45f+hit*.38f)*intensity/100f;
   float bass=(Band(bands,0)+Band(bands,1)+Band(bands,2)+Band(bands,3))*.25f;
   float middle=(Band(bands,8)+Band(bands,10)+Band(bands,12))*.333f;
   float high=(Band(bands,16)+Band(bands,20)+Band(bands,23))*.333f;
   Color rim=light?Color.White:Mix(accent,Color.White,.45f);float p=(float)(phase%(2*Math.PI*100));
   if(fieldY1==null||fieldY1.Length<w){fieldY1=new float[w];fieldY2=new float[w];fieldY3=new float[w];}float[] cy1=fieldY1,cy2=fieldY2,cy3=fieldY3;
   for(int x=0;x<w;x++){
    float u=x/(float)(w-1),f=u*22;int bin=(int)f;float b=Band(bands,bin)+(Band(bands,bin+1)-Band(bands,bin))*(f-bin);
    cy1[x]=.27f+(float)Math.Sin(u*4.4+p*.40f)*(.18f+bass*.18f)+b*.075f;
    cy2[x]=.68f+(float)Math.Sin(u*4.8-p*.30f+1.9f)*(.15f+middle*.14f)-b*.065f;
    cy3[x]=.49f+(float)Math.Sin(u*3.1+p*.22f+3.1f)*.24f;
   }
   float x1=.29f+(float)Math.Sin(p*.36f)*.16f,y1=.29f+(float)Math.Cos(p*.30f)*.18f;
   float x2=.76f+(float)Math.Cos(p*.26f)*.15f,y2=.72f+(float)Math.Sin(p*.31f)*.20f;
   float x3=.62f+(float)Math.Sin(p*.23f+1.7f)*.19f,y3=.16f+(float)Math.Cos(p*.35f+2.1f)*.17f;
   using(var bmp=new Bitmap(w,h,PixelFormat.Format32bppPArgb)){
    var rect=new Rectangle(0,0,w,h);var d=bmp.LockBits(rect,ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
    try{
     int stride=Math.Abs(d.Stride),count=stride*h;if(fieldBytes==null||fieldBytes.Length<count)fieldBytes=new byte[count];byte[] bytes=fieldBytes;
     for(int y=0;y<h;y++){float v=y/(float)(h-1);
      for(int x=0;x<w;x++){
       float u=x/(float)(w-1),t=Sat(.20f*u+.80f*v),a=0,b=0,c=0;
       float r=top.R+(bottom.R-top.R)*t,gg=top.G+(bottom.G-top.G)*t,bb=top.B+(bottom.B-top.B)*t;
       if(mode==2){
        float width=.11f+bass*.14f+hit*.055f;
        a=G((v-cy1[x])/width)*(.45f+.55f*G((u-.65f)/.66f));
        b=G((v-cy2[x])/(.13f+middle*.12f))*.78f;
        c=G((v-cy3[x])/(.045f+high*.06f))*hit*.55f;
       }else if(mode==3){
        float dx=(u-.72f)*1.6f,dy=v-.46f,rad=(float)Math.Sqrt(dx*dx+dy*dy);
        float age=Math.Max(0,Math.Min(3,beatAge));
        float ring=G((rad-(.08f+age*1.12f))/(.035f+age*.04f));
        a=ring*Sat(1-age*1.10f)*(.40f+hit*.60f);
        b=G(rad/(.50f+bass*.18f))*(.22f+hit*.78f);c=G(rad/.24f)*hit*.48f;
       }else if(mode==5){
        float spread=.40f+bass*.21f+hit*.08f;
        a=G((u-x1)/spread)*G((v-y1)/(.43f+bass*.19f));
        b=G((u-x2)/(.45f+middle*.18f))*G((v-y2)/.64f);
        c=G((u-x3)/(.27f+high*.12f))*G((v-y3)/.33f)*.65f;
       }else if(mode==6||mode==7){
        a=G((u-x3)/(.68f+bass*.12f))*G((v-y3)/.69f);
        b=G((u-x1)/.64f)*G((v-.90f)/.53f)*.65f;
        c=G((u-.79f)/.45f)*G((v-.34f)/.53f)*hit*.55f;
       }else if(mode==8){
        float center=.5f+(float)Math.Sin(u*6.28-p*.37)*(.17f+bass*.15f);a=G((v-center)/(.10f+middle*.12f));b=G((v-center-.20f)/(.07f+high*.10f))*.75f;c=G((v-center+.09f)/.035f)*hit*.6f;
       }else if(mode==9){
        a=G((u-.48f)/(.22f+bass*.50f+hit*.16f))*G((v-.52f)/(.28f+bass*.60f));b=G((u-.83f)/.38f)*G((v-.2f)/.45f)*.6f;c=G((u-.48f)/(.14f+hit*.22f))*G((v-.52f)/(.19f+hit*.22f))*hit;
       }else if(mode==10){
        float dx=(u-.68f)*1.45f,dy=v-.5f,rad=(float)Math.Sqrt(dx*dx+dy*dy),angle=(float)Math.Atan2(dy,dx);float orbit=.33f+(float)Math.Sin(angle*3+p*.22)*(.03f+middle*.07f);a=G((rad-orbit)/(.035f+bass*.05f));b=G((rad-orbit-.16f)/.06f)*.7f;c=G((rad-orbit+.08f)/.026f)*hit;
       }else if(mode==11){
        a=G((u-.86f)/(.38f+bass*.12f))*G((v-.95f)/(.27f+hit*.16f))*.38f;
       }else{
        a=G((u-.76f)/.70f)*G((v-.69f)/.72f)*.65f;
        b=G((u-.15f)/.48f)*G((v-.24f)/.55f)*.40f;
       }
       float gain=strength*(light?.37f:.61f);
       a=Sat(a*gain);b=Sat(b*gain*.75f);c=Sat(c*gain*.72f);
       r+=(accent.R-r)*a;gg+=(accent.G-gg)*a;bb+=(accent.B-bb)*a;
       r+=(secondary.R-r)*b;gg+=(secondary.G-gg)*b;bb+=(secondary.B-bb)*b;

       r+=(rim.R-r)*c;gg+=(rim.G-gg)*c;bb+=(rim.B-bb)*c;
       // Subtle full-window vignette, not a hard dark overlay.
       float shade=light?1:1-.10f*v-.07f*(1-u)*(1-v);
       int k=y*stride+x*4;bytes[k]=(byte)Math.Max(0,Math.Min(255,bb*shade));bytes[k+1]=(byte)Math.Max(0,Math.Min(255,gg*shade));bytes[k+2]=(byte)Math.Max(0,Math.Min(255,r*shade));bytes[k+3]=255;
      }
     }
     Marshal.Copy(bytes,0,d.Scan0,count);
    }finally{bmp.UnlockBits(d);}
    var saved=g.Save();g.InterpolationMode=InterpolationMode.HighQualityBilinear;g.PixelOffsetMode=PixelOffsetMode.Half;g.DrawImage(bmp,new Rectangle(Point.Empty,size));g.Restore(saved);
   }
  }
 }
}
