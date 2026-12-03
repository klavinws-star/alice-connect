using System;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
partial class App {
 static class TrayGeometry {
  [StructLayout(LayoutKind.Sequential)] struct RECT {public int Left,Top,Right,Bottom;public Rectangle Bounds{get{return Rectangle.FromLTRB(Left,Top,Right,Bottom);}}}
  [StructLayout(LayoutKind.Sequential)] struct IDENT {public uint cbSize;public IntPtr hWnd;public uint uID;public Guid guidItem;}
  [DllImport("shell32.dll")] static extern int Shell_NotifyIconGetRect(ref IDENT id,out RECT rect);
  [DllImport("user32.dll")] static extern IntPtr FindWindow(string cls,string title);
  [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
  [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd,out RECT rect);
  public static Rectangle Overflow(Rectangle work,Point anchor){
   foreach(string cls in new[]{"TopLevelWindowForOverflowXamlIsland","NotifyIconOverflowWindow"}){
    IntPtr hwnd=FindWindow(cls,null);RECT r;
    if(hwnd==IntPtr.Zero||!GetWindowRect(hwnd,out r))continue;
    Rectangle b=r.Bounds,near=b;near.Inflate(5,5);
    if(b.Width>0&&b.Height>0&&work.IntersectsWith(b)&&(IsWindowVisible(hwnd)||near.Contains(anchor)))return Rectangle.Intersect(work,b);
   }return Rectangle.Empty;
  }
  public static Point IconAnchor(NotifyIcon icon,Point fallback){
   if(icon==null)return fallback;
   // .NET Framework NotifyIcon does not publicly expose its native identifier.
   // Reflection is an optional adapter; mouse coordinates are always the fallback.
   try{
    var t=typeof(NotifyIcon);var flags=BindingFlags.Instance|BindingFlags.NonPublic;
    var native=t.GetField("window",flags).GetValue(icon) as NativeWindow;
    if(native==null||native.Handle==IntPtr.Zero)return fallback;
    var id=new IDENT{cbSize=(uint)Marshal.SizeOf(typeof(IDENT)),hWnd=native.Handle,uID=unchecked((uint)(int)t.GetField("id",flags).GetValue(icon))};
    RECT r;if(Shell_NotifyIconGetRect(ref id,out r)!=0||r.Right<=r.Left||r.Bottom<=r.Top)return fallback;
    Rectangle b=r.Bounds,near=b;near.Inflate(24,24);
    return near.Contains(fallback)?new Point(b.Left+b.Width/2,b.Top+b.Height/2):fallback;
   }catch{return fallback;}
  }
  public static Rectangle Place(Rectangle work,Rectangle obstacle,Point anchor,Size size,int gap){
   int w=Math.Min(size.Width,Math.Max(1,work.Width-2*gap)),h=Math.Min(size.Height,Math.Max(1,work.Height-2*gap));
   int left=work.Left+gap,top=work.Top+gap,right=Math.Max(left,work.Right-w-gap),bottom=Math.Max(top,work.Bottom-h-gap);
   Func<int,int,Rectangle> make=(x,y)=>new Rectangle(Math.Max(left,Math.Min(right,x)),Math.Max(top,Math.Min(bottom,y)),w,h);
   var best=Rectangle.Empty;double bestScore=double.PositiveInfinity;
   // Adjacent candidates, not an entire reserved horizontal strip.
   Rectangle o=obstacle; if(!o.IsEmpty)o.Inflate(gap,gap);
   var candidates=new System.Collections.Generic.List<Rectangle>();
   candidates.Add(make(anchor.X-w/2,anchor.Y-h-gap));candidates.Add(make(anchor.X-w/2,anchor.Y+gap));
   candidates.Add(make(anchor.X-w-gap,anchor.Y-h/2));candidates.Add(make(anchor.X+gap,anchor.Y-h/2));
   if(!o.IsEmpty){candidates.Add(make(o.Left-w,anchor.Y-h/2));candidates.Add(make(o.Right,anchor.Y-h/2));candidates.Add(make(anchor.X-w/2,o.Top-h));candidates.Add(make(anchor.X-w/2,o.Bottom));candidates.Add(make(o.Left-w,work.Bottom-h-gap));candidates.Add(make(o.Right,work.Bottom-h-gap));}
   // A click on a taskbar edge prefers opening inward, not sideways across the work area.
   foreach(var b in candidates){
    if(!o.IsEmpty&&b.IntersectsWith(o))continue;
    double dx=anchor.X-Math.Max(b.Left,Math.Min(b.Right,anchor.X)),dy=anchor.Y-Math.Max(b.Top,Math.Min(b.Bottom,anchor.Y));
    double score=dx*dx+dy*dy+.03*Math.Pow(b.Left+b.Width*.5-anchor.X,2);
    if(score<bestScore){bestScore=score;best=b;}
   }
   if(!best.IsEmpty)return best;
   // Very small working areas: prefer the smallest overlap instead of forcing an offscreen window.
   foreach(var b in candidates){var i=Rectangle.Intersect(b,o);double score=(double)i.Width*i.Height;if(score<bestScore){bestScore=score;best=b;}}
   return best;
  }
  public static Rectangle SafeWork(Rectangle work,Point anchor){return work;}
 }
}
