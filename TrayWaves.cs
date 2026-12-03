using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Threading.Tasks;
partial class App {
 sealed partial class TrayFlyout {
 System.Windows.Forms.Timer waveTimer;
 MusicSignal signal;
 string signalEndpoint="";
 DateTime retryAt;
 bool openingSignal;
 int signalGeneration;
 float waveTarget,waveLevel,waveHit;readonly float[] trayBands=new float[24];
 double wavePhase;
 Bitmap effectFrame;
 Size effectSize;
 bool effectDark,frameDirty=true;
 Color effectAccent;
 readonly System.Diagnostics.Stopwatch waveClock=new System.Diagnostics.Stopwatch();
 void StopWaves(){
  ++signalGeneration;var old=signal;signal=null;signalEndpoint="";waveTarget=waveLevel=waveHit=0;Array.Clear(trayBands,0,trayBands.Length);frameDirty=true;
  if(old!=null)Task.Run(()=>{try{SharedMusicSignal.Release(old);}catch{}});
 }
 void DisposeWaves(){StopWaves();if(effectFrame!=null){effectFrame.Dispose();effectFrame=null;}}
 void InitWaves(){
  waveTimer=new System.Windows.Forms.Timer{Interval=40};
  waveTimer.Tick+=async(s,e)=>{
   if(!Visible||IsDisposed||Disposing||motion.Enabled)return;
   double dt=Math.Min(.05,Math.Max(.001,waveClock.Elapsed.TotalSeconds));waveClock.Restart();
   var d=app.list.SelectedItem as Device;
   string id=app.AudioAvailable?app.endpointId:"";
   if(signal!=null&&(id!=signalEndpoint||signal.Stopped))StopWaves();
   if(signal==null&&!openingSignal&&!string.IsNullOrEmpty(id)&&!previewRendering&&DateTime.UtcNow>=retryAt){
    retryAt=DateTime.UtcNow.AddSeconds(3);openingSignal=true;int gen=signalGeneration;
    try{var capture=await Task.Run(()=>SharedMusicSignal.Acquire(id));if(IsDisposed||Disposing||!Visible||gen!=signalGeneration||app.endpointId!=id)await Task.Run(()=>SharedMusicSignal.Release(capture));else{signal=capture;signalEndpoint=id;}}
    catch(Exception ex){if(!IsDisposed)app.lastFailure="WASAPI: "+ex.Message;}finally{openingSignal=false;}
   }
   if(IsDisposed||Disposing||!Visible||motion.Enabled)return;
   float level=0,hit=0;if(signal!=null)signal.Read(out level,out hit,trayBands);
   waveTarget=level;float previous=waveLevel;
   waveLevel+=(level-waveLevel)*(float)(1-Math.Exp(-dt*(level>waveLevel?32:8)));
   waveHit=Math.Max(hit,waveHit*(float)Math.Exp(-dt*9));
   wavePhase+=dt*(.65+waveLevel*2.7+waveHit*2);
   if(waveLevel>.003f||waveHit>.003f||previous>.003f){RefreshSpectrumOnly();}
  };
  VisibleChanged+=(s,e)=>{if(Visible&&!previewRendering){retryAt=DateTime.MinValue;waveClock.Restart();waveTimer.Start();}else{waveTimer.Stop();StopWaves();}};
 }
 public void PaintSpectrum(Graphics g,Rectangle bounds){
  if(waveLevel<.004f)return;
  var state=g.Save();
  try{g.SmoothingMode=SmoothingMode.AntiAlias;
   for(int i=0;i<7;i++){
    float h=2+Math.Min(bounds.Height-2,(trayBands[i*3]+trayBands[i*3+1]+trayBands[i*3+2])/3*(bounds.Height-2));
    float x=bounds.X+i*7,y=bounds.Bottom-h;
    using(var p=Round(new RectangleF(x,y,3.8f,h),1.9f))
    using(var b=new LinearGradientBrush(new RectangleF(x,y,4,h),dark?Color.FromArgb(239,200,255):Purple,Color.FromArgb(155,113,225),90f))g.FillPath(b,p);
   }
  }finally{g.Restore(state);}
 }
 void DrawAurora(Graphics g){
  
  g.SmoothingMode=SmoothingMode.AntiAlias;
  float w=Width,h=Height, strength=Math.Min(1,.17f+waveLevel*2.1f+waveHit*.7f);
  // Translucent folded ribbons, concentrated behind the volume strip.
  for(int k=0;k<3;k++){
   var pts=new PointF[65];var bottom=new PointF[65];
   float amp=7+strength*16,center=h*(.32f+k*.045f);
   for(int i=0;i<pts.Length;i++){
    double t=i/(double)(pts.Length-1),envelope=Math.Sin(Math.PI*t);
    float y=(float)(center+Math.Sin(t*5.7+wavePhase+k*.95)*amp*envelope+Math.Cos(t*10-wavePhase*.52+k)*5*strength);
    pts[i]=new PointF((float)(w*t),y);
    bottom[i]=new PointF((float)(w*t),y+(float)(envelope*(12+strength*28)*(1+.23*Math.Cos(t*7-wavePhase))));
   }
   using(var p=new GraphicsPath()){
    p.AddCurve(pts,.45f);Array.Reverse(bottom);p.AddCurve(bottom,.45f);p.CloseFigure();
    Color tone=k==1?Color.FromArgb(218,139,220):Color.FromArgb(156,112,246);
    if(!dark)tone=Color.FromArgb(134,94,189);
    int alpha=(int)((dark?32:22)*strength);
    using(var b=new LinearGradientBrush(new RectangleF(0,0,w,h),Color.FromArgb(alpha/5,tone),Color.FromArgb(alpha,tone),16f)){var blend=new ColorBlend(4);blend.Colors=new[]{Color.FromArgb(0,tone),Color.FromArgb(alpha,tone),Color.FromArgb(alpha/2,tone),Color.FromArgb(0,tone)};blend.Positions=new[]{0f,.35f,.72f,1f};b.InterpolationColors=blend;g.FillPath(b,p);}
   }
   using(var pen=new Pen(Color.FromArgb((int)(strength*(dark?47:32)),dark?Color.FromArgb(213,169,255):Purple),1.15f))g.DrawCurve(pen,pts,.45f);
  }
  for(int i=0;i<5;i++){
   double t=(i*.123+wavePhase*.023)%1;
   float x=(float)(w*t),y=(float)(h*(.30+.12*Math.Sin(i*2.7))+Math.Sin(wavePhase+i)*13*strength);
   float r=1+strength*1.6f;
   using(var b=new SolidBrush(Color.FromArgb((int)(strength*55),dark?Color.FromArgb(231,188,255):Purple)))g.FillEllipse(b,x-r,y-r,r*2,r*2);
  }
 }
 void PaintCachedGradient(Graphics g,Point offset){
  if(Width<1||Height<1)return;
  if(effectFrame==null||effectSize!=Size||effectDark!=dark||effectAccent!=Purple){
   if(effectFrame!=null)effectFrame.Dispose();effectFrame=new Bitmap(Width,Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);effectSize=Size;effectDark=dark;effectAccent=Purple;frameDirty=true;
  }
  if(frameDirty){
   using(var c=Graphics.FromImage(effectFrame)){
    var rect=new Rectangle(0,0,Width,Height);
    using(var b=new LinearGradientBrush(rect,dark?Color.FromArgb(55,37,83):Color.FromArgb(252,248,255),dark?Color.FromArgb(21,17,32):Color.FromArgb(227,211,247),58f)){
     b.InterpolationColors=new ColorBlend{Colors=new[]{dark?Color.FromArgb(39,30,58):Color.FromArgb(252,248,255),dark?Color.FromArgb(29,25,43):Color.FromArgb(245,237,254),dark?Color.FromArgb(22,20,33):Color.FromArgb(227,211,247)},Positions=new[]{0f,.51f,1f}};c.FillRectangle(b,rect);
    }
   }frameDirty=false;
  }
  g.DrawImageUnscaled(effectFrame,-offset.X,-offset.Y);
 }
 }
}
