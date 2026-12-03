using System;
using System.Drawing;
using System.Windows.Forms;
partial class App {
 System.Windows.Forms.Timer windowMotion;
 readonly System.Diagnostics.Stopwatch windowClock=new System.Diagnostics.Stopwatch();
 Point windowHome,windowOrigin,windowEnd;
 double windowFrom;
 bool windowHiding;
 static double MotionCurve(double t){t=Math.Max(0,Math.Min(1,t));return t*t*t*(t*(t*6-15)+10);}
 static Point ClampMotion(Rectangle work,Size size,Point p,int margin){
  return new Point(Math.Max(work.Left+margin,Math.Min(p.X,Math.Max(work.Left+margin,work.Right-size.Width-margin))),Math.Max(work.Top+margin,Math.Min(p.Y,Math.Max(work.Top+margin,work.Bottom-size.Height-margin))));
 }
 void InitWindowMotion(){
  windowMotion=new System.Windows.Forms.Timer{Interval=15};windowMotion.Tick+=(s,e)=>WindowMotionTick();
  FormClosed+=(s,e)=>{windowMotion.Stop();windowMotion.Dispose();};
 }
 void ShowWindowMotion(){
  if(windowMotion==null||previewRendering||!SystemInformation.IsMenuAnimationEnabled){Opacity=1;ShowInTaskbar=true;Show();Activate();return;}
  if(Visible&&!windowHiding&&Opacity>.98){ShowInTaskbar=true;Activate();return;}
  windowMotion.Stop();windowHiding=false;ShowInTaskbar=true;
  var work=Screen.FromPoint(Cursor.Position).WorkingArea;
  windowHome=ClampMotion(work,Size,Location,10);
  if(!work.IntersectsWith(Bounds))windowHome=ClampMotion(work,Size,new Point(work.Left+(work.Width-Width)/2,work.Top+(work.Height-Height)/2),10);
  windowOrigin=ClampMotion(work,Size,new Point(windowHome.X,windowHome.Y+13),10);windowEnd=windowHome;windowFrom=.06;
  Location=windowOrigin;Opacity=windowFrom;Show();Activate();windowClock.Restart();windowMotion.Start();
 }
 void HideWindowMotion(){
  if(windowMotion==null||!Visible||Opacity<.01||previewRendering||!SystemInformation.IsMenuAnimationEnabled){if(windowMotion!=null)windowMotion.Stop();Hide();ShowInTaskbar=false;return;}
  if(windowMotion.Enabled&&windowHiding)return;
  windowMotion.Stop();windowHiding=true;windowHome=Location;windowOrigin=Location;windowFrom=Opacity;
  windowEnd=ClampMotion(Screen.FromControl(this).WorkingArea,Size,new Point(Location.X,Location.Y+10),8);
  windowClock.Restart();windowMotion.Start();
 }
 void WindowMotionTick(){
  double t=Math.Min(1,windowClock.Elapsed.TotalMilliseconds/(windowHiding?170:270));double k=MotionCurve(t);
  Location=new Point((int)Math.Round(windowOrigin.X+(windowEnd.X-windowOrigin.X)*k),(int)Math.Round(windowOrigin.Y+(windowEnd.Y-windowOrigin.Y)*k));
  Opacity=Math.Max(.01,Math.Min(1,windowFrom+((windowHiding?0:1)-windowFrom)*k));
  if(t<1)return;windowMotion.Stop();
  if(windowHiding){Hide();ShowInTaskbar=false;Location=windowHome;Opacity=0;windowHiding=false;}
  else{Location=windowHome;Opacity=1;}
 }
}
