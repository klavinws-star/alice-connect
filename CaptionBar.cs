using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

partial class App {
 const int CaptionHeight=34;
 CaptionBar captionBar;
 bool captionShifted;
 void InitCaption(){
  captionBar=new CaptionBar(this){Bounds=new Rectangle(0,0,ClientSize.Width,CaptionHeight)};
  Controls.Add(captionBar);captionBar.BringToFront();
 }
 void ResetCaptionOffset(){
  if(!captionShifted)return;
  foreach(Control c in Controls)if(c!=captionBar)c.Top-=CaptionHeight;
  captionShifted=false;
 }
 void FitCaption(Size target){
  if(captionBar==null){ClientSize=target;return;}
  foreach(Control c in Controls)if(c!=captionBar)c.Top+=CaptionHeight;
  captionShifted=true;
  ClientSize=new Size(target.Width,target.Height+CaptionHeight);
  captionBar.Bounds=new Rectangle(0,0,ClientSize.Width,CaptionHeight);
  captionBar.BringToFront();captionBar.Invalidate(true);
 }
 [DllImport("user32.dll")] static extern bool ReleaseCapture();
 [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hwnd,int message,IntPtr wp,IntPtr lp);
 sealed class CaptionBar:Control{
  readonly App app;
  readonly Image icon;
  readonly CaptionKey minimize,close;
  public CaptionBar(App owner){
   app=owner;icon=SpeakerArt.Load("brand.png");
   SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);
   TabStop=false;
   minimize=new CaptionKey(this,false){AccessibleName=app.T("Свернуть","Minimize")};
   close=new CaptionKey(this,true){AccessibleName=app.T("Закрыть","Close")};
   minimize.Click+=(s,e)=>{if(app.mode=="tray")app.HideToTray();else app.WindowState=FormWindowState.Minimized;};
   close.Click+=(s,e)=>app.Close();
   Controls.AddRange(new Control[]{minimize,close});
  }
  protected override void OnResize(EventArgs e){base.OnResize(e);if(minimize==null)return;minimize.Bounds=new Rectangle(Width-88,0,44,Height);close.Bounds=new Rectangle(Width-44,0,44,Height);}
  protected override void OnPaintBackground(PaintEventArgs e){PaintPart(e.Graphics,Point.Empty,ClientRectangle);}
  void PaintPart(Graphics g,Point offset,Rectangle bounds){
   PaintBackdrop(g,app,offset);

  }
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
   g.DrawImage(icon,new Rectangle(13,8,18,18));
   using(var f=new Font("Segoe UI",9.5f,FontStyle.Regular))TextRenderer.DrawText(g,"Alice Connect",f,new Rectangle(40,0,Math.Max(1,Width-140),Height),Ink,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
  }
  protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left){ReleaseCapture();SendMessage(app.Handle,0xA1,new IntPtr(2),IntPtr.Zero);}}
  protected override void Dispose(bool d){if(d)icon.Dispose();base.Dispose(d);}
  sealed class CaptionKey:Button{
   readonly CaptionBar bar;readonly bool exit;bool hover,pressed;
   public CaptionKey(CaptionBar parent,bool isClose){bar=parent;exit=isClose;FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Default;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.Opaque,true);TabStop=false;}
   protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
   protected override void OnMouseLeave(EventArgs e){hover=false;pressed=false;Invalidate();base.OnMouseLeave(e);}
   protected override void OnMouseDown(MouseEventArgs e){pressed=true;Invalidate();base.OnMouseDown(e);}
   protected override void OnMouseUp(MouseEventArgs e){pressed=false;Invalidate();base.OnMouseUp(e);}
   protected override void OnPaintBackground(PaintEventArgs e){}
   protected override void OnPaint(PaintEventArgs e){
    var g=e.Graphics;bar.PaintPart(g,Location,ClientRectangle);g.SmoothingMode=SmoothingMode.AntiAlias;
    if(hover||pressed)using(var b=new SolidBrush(exit?Color.FromArgb(pressed?200:165,172,49,74):Color.FromArgb(pressed?75:40,150,124,192)))using(var p=Round(new RectangleF(4,4,Width-8,Height-8),7))g.FillPath(b,p);
    float x=Width/2f,y=Height/2f;
    using(var pen=new Pen(exit&&(hover||pressed)?Color.White:Ink,1.35f)){pen.StartCap=pen.EndCap=LineCap.Round;if(exit){g.DrawLine(pen,x-4.5f,y-4.5f,x+4.5f,y+4.5f);g.DrawLine(pen,x+4.5f,y-4.5f,x-4.5f,y+4.5f);}else g.DrawLine(pen,x-5,y+2,x+5,y+2);}
   }
  }
 }
}
