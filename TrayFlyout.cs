using System;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Runtime.InteropServices;

partial class App {
 TrayFlyout trayFlyout;
 DateTime flyoutDismissed=DateTime.MinValue;
 Point flyoutAnchor;
 bool flyoutOpening;
 static Rectangle FlyoutBounds(Rectangle work,Point anchor,Size size){
 int gap=10;
 int w=Math.Min(size.Width,Math.Max(1,work.Width-2*gap));
 int h=Math.Min(size.Height,Math.Max(1,work.Height-2*gap));
 int x=anchor.X-w/2;
 int y=anchor.Y>=work.Bottom-2?work.Bottom-h-gap:anchor.Y<work.Top?work.Top+gap:anchor.Y-h-16;if(anchor.X<work.Left){x=work.Left+gap;y=anchor.Y-h/2;}else if(anchor.X>=work.Right){x=work.Right-w-gap;y=anchor.Y-h/2;}
 x=Math.Max(work.Left+gap,Math.Min(x,work.Right-w-gap));
 y=Math.Max(work.Top+gap,Math.Min(y,work.Bottom-h-gap));
 return new Rectangle(x,y,w,h);
 }
 static bool TrayTest(){
 var w=new Rectangle(0,0,1920,1040);
 var b=FlyoutBounds(w,new Point(1870,1060),new Size(360,270));
 var other=new Rectangle(-1920,0,1920,1040);
 var c=FlyoutBounds(other,new Point(-30,1050),new Size(360,270));
 return w.Contains(b)&&other.Contains(c)&&b.Bottom==1030&&c.Bottom==1030;
 }
 bool FlyoutVisible{get{return trayFlyout!=null&&!trayFlyout.IsDisposed&&trayFlyout.Visible;}}
 void InitFlyout(){
 FormClosed+=(s,e)=>{if(trayFlyout!=null){trayFlyout.Dispose();trayFlyout=null;}};
 }
 void HideFlyout(){if(FlyoutVisible)trayFlyout.HidePanel();}
 void ToggleFlyout(bool fromIcon=true){
 if(mode!="tray"||IsDisposed||dialogOpen)return;
 if(FlyoutVisible){HideFlyout();return;}
 Point p=Cursor.Position;if(!fromIcon){var w=Screen.FromPoint(p).WorkingArea;p=new Point(w.Right-24,w.Bottom+2); }
 if((DateTime.UtcNow-flyoutDismissed).TotalMilliseconds<220&&Math.Abs(p.X-flyoutAnchor.X)<24&&Math.Abs(p.Y-flyoutAnchor.Y)<24)return;
 ShowFlyout(p);
 }
 async void ShowFlyout(Point anchor){
 if(flyoutOpening||IsDisposed||dialogOpen)return;
 flyoutOpening=true;
 try{
 if(trayFlyout==null||trayFlyout.IsDisposed)trayFlyout=new TrayFlyout(this);
 flyoutAnchor=anchor;
 var screen=Screen.FromPoint(anchor);var w=screen.WorkingArea;var b=screen.Bounds;if(w.Bottom<b.Bottom)anchor.Y=w.Bottom+2;else if(w.Top>b.Top)anchor.Y=w.Top-2;else if(w.Left>b.Left)anchor.X=w.Left-2;else if(w.Right<b.Right)anchor.X=w.Right+2;
 trayFlyout.Location=FlyoutBounds(screen.WorkingArea,anchor,trayFlyout.Size).Location;
 trayFlyout.Sync();
 trayFlyout.ShowPanel(screen.WorkingArea,anchor);
 if(!busy&&!refreshing&&!audioAction){var d=list.SelectedItem as Device;if(d==null)await RefreshList();else await RefreshEndpoint(false);}
 }catch(Exception ex){lastFailure=ex.Message;}finally{flyoutOpening=false;}
 }
 void UpdateFlyout(){if(FlyoutVisible)trayFlyout.Sync();}
 sealed class TrayFlyout:ThemedDialog {
 readonly App app;
 readonly Label header,device,status,volume;
 readonly FlatTrayButton connect,mute,full,media;
 readonly SmoothSlider slider;
 readonly System.Windows.Forms.Timer dismissal,refresh;
 readonly ToolTip tips;
 bool closing,animHiding,nativeCorners; readonly System.Windows.Forms.Timer motion; readonly System.Diagnostics.Stopwatch clock=new System.Diagnostics.Stopwatch(); Point resting,origin,offset; double startAlpha; Action afterHide;
 public TrayFlyout(App a){
 app=a;Text="Alice Connect";FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;StartPosition=FormStartPosition.Manual;AutoScaleMode=AutoScaleMode.Dpi;ClientSize=new Size(370,238);BackColor=FlyoutSurface;ForeColor=Ink;KeyPreview=true;
 tips=new ToolTip{InitialDelay=400,ShowAlways=true};
 header=app.StudioLabel("ALICE CONNECT",20,17,330,20);header.Font=new Font("Segoe UI",8,FontStyle.Bold);header.ForeColor=Muted;
 device=app.StudioLabel("",20,48,210,31);device.Font=new Font("Segoe UI",14,FontStyle.Bold);device.AutoEllipsis=true;
 status=app.StudioLabel("",20,81,210,24);status.Font=new Font("Segoe UI",10);status.AutoEllipsis=true;
 connect=new FlatTrayButton{Location=new Point(240,54),Size=new Size(110,40),Glyph="",Font=new Font("Segoe UI",10)};connect.Click+=async(s,e)=>{var d=app.list.SelectedItem as Device;if(d==null||app.busy||app.audioAction||app.refreshing)return;await app.Change(d.State!="Connected");Sync();};
 mute=new FlatTrayButton{Location=new Point(18,122),Size=new Size(38,36),Glyph="sound",Font=new Font("Segoe UI",10)};mute.AccessibleName=app.T("Выключить или вернуть звук","Mute or restore sound");tips.SetToolTip(mute,mute.AccessibleName);mute.Click+=async(s,e)=>{if(app.busy||app.audioAction||app.refreshing)return;await app.ToggleMute();Sync();};
 slider=new SmoothSlider{Location=new Point(62,124),Size=new Size(230,32),AccessibleName=app.T("Громкость колонки","Speaker volume")};
 volume=app.StudioLabel("—",300,124,50,32);volume.TextAlign=ContentAlignment.MiddleRight;volume.Font=new Font("Segoe UI",10);volume.ForeColor=Muted;
 slider.Scroll+=(s,e)=>{if(app.endpointId==""||app.busy||app.audioAction||app.refreshing)return;try{int n=app.Capped(slider.Value);WindowsAudio.SetVolume(app.endpointId,n);app.volumeValue=n;slider.Value=n;app.volumeSlider.Value=n;app.volumeLabel.Text=app.T("Громкость","Volume")+"  "+n+"%";Sync();}catch(Exception ex){app.lastFailure=ex.Message;}};
 media=new FlatTrayButton{Location=new Point(18,184),Size=new Size(158,36),Glyph="music",Font=new Font("Segoe UI",10)};media.Click+=(s,e)=>HidePanel(()=>app.ShowMedia());
 full=new FlatTrayButton{Location=new Point(186,184),Size=new Size(158,36),Glyph="screen",Font=new Font("Segoe UI",10)};full.Click+=(s,e)=>HidePanel(()=>{app.compact=false;app.SaveExtra("Compact","0");app.OpenWindow();});
 Controls.AddRange(new Control[]{header,device,status,connect,mute,volume,slider,media,full});
 motion=new System.Windows.Forms.Timer{Interval=15};motion.Tick+=(s,e)=>AnimateTick();dismissal=new System.Windows.Forms.Timer{Interval=140};dismissal.Tick+=(s,e)=>{dismissal.Stop();if(!ContainsFocus&&!slider.Capture)HidePanel();};
 refresh=new System.Windows.Forms.Timer{Interval=300};refresh.Tick+=(s,e)=>{if(Visible)Sync();};
 Deactivate+=(s,e)=>{if(Visible&&!animHiding)dismissal.Start();};Activated+=(s,e)=>dismissal.Stop();
 VisibleChanged+=(s,e)=>{if(Visible){refresh.Start();Sync();}else{refresh.Stop();dismissal.Stop();}};
 KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape){HidePanel();e.Handled=true;e.SuppressKeyPress=true;}};
 FormClosing+=(s,e)=>{if(!closing&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;HidePanel();}};
 }
 static Color FlyoutSurface{get{return dark?Color.FromArgb(31,27,42):Color.FromArgb(248,246,252);}}
 protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x80;p.ExStyle&=~0x40000;return p;}}
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);int border=RGB(dark?Color.FromArgb(65,55,83):Color.FromArgb(216,205,232)),round=2;try{nativeCorners=DwmSetWindowAttribute(Handle,33,ref round,4)==0;DwmSetWindowAttribute(Handle,34,ref border,4);}catch{nativeCorners=false;}UpdateCornerRegion();}
 void UpdateCornerRegion(){if(Width<3||Height<3)return;var previous=Region;if(nativeCorners&&(motion==null||!motion.Enabled)){Region=null;}else{using(var p=Round(new RectangleF(0,0,Width,Height),12))Region=new Region(p);}if(previous!=null)previous.Dispose();}
 protected override void OnResize(EventArgs e){base.OnResize(e);if(motion!=null)UpdateCornerRegion();}
 protected override void OnPaintBackground(PaintEventArgs e){e.Graphics.Clear(FlyoutSurface);}
 protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;using(var pen=new Pen(dark?Color.FromArgb(65,55,83):Color.FromArgb(216,205,232))){float y=174f*Height/238f;e.Graphics.DrawLine(pen,20,y,Width-20,y);if(Region!=null)using(var p=Round(new RectangleF(1,1,Width-2,Height-2),11))e.Graphics.DrawPath(pen,p);}}
 public void ShowPanel(Rectangle work,Point anchor){motion.Stop();afterHide=null;animHiding=false;resting=FlyoutBounds(work,anchor,Size).Location;offset=anchor.X<work.Left?new Point(-9,0):anchor.X>=work.Right?new Point(9,0):anchor.Y<work.Top?new Point(0,-9):new Point(0,9);origin=new Point(resting.X+offset.X,resting.Y+offset.Y);Location=origin;Opacity=.12;startAlpha=.12;Show();Activate();resting=FlyoutBounds(work,anchor,Size).Location;origin=new Point(resting.X+offset.X,resting.Y+offset.Y);Location=origin;clock.Restart();motion.Start();UpdateCornerRegion();}
 void AnimateTick(){double t=Math.Min(1,clock.Elapsed.TotalMilliseconds/(animHiding?140:210));double eased=1-Math.Pow(1-t,3);Point end=animHiding?new Point(resting.X+offset.X,resting.Y+offset.Y):resting;Location=new Point((int)Math.Round(origin.X+(end.X-origin.X)*eased),(int)Math.Round(origin.Y+(end.Y-origin.Y)*eased));Opacity=Math.Max(.01,Math.Min(1,startAlpha+((animHiding?0:1)-startAlpha)*eased));if(t<1)return;motion.Stop();if(animHiding){Hide();Opacity=1;Location=resting;animHiding=false;var action=afterHide;afterHide=null;UpdateCornerRegion();if(action!=null)action();}else{Opacity=1;Location=resting;UpdateCornerRegion();}}
 public void HidePanel(){HidePanel(null);} public void HidePanel(Action then){dismissal.Stop();if(!Visible){if(then!=null)then();return;}if(animHiding){if(then!=null&&afterHide==null)afterHide=then;return;}app.flyoutDismissed=DateTime.UtcNow;afterHide=then;animHiding=true;origin=Location;startAlpha=Opacity;clock.Restart();motion.Start();UpdateCornerRegion();}
 public void Sync(){
 if(IsDisposed)return;var d=app.list.SelectedItem as Device;bool connected=d!=null&&d.State=="Connected";bool ready=!app.busy&&!app.audioAction&&!app.dialogOpen&&!app.refreshing;
 BackColor=FlyoutSurface;ForeColor=Ink;header.ForeColor=Muted;device.ForeColor=Ink;status.ForeColor=connected&&!app.busy?Good:Muted;volume.ForeColor=Muted;
 device.Text=d==null?app.T("Нет устройства","No device"):d.Name;
 status.Text=app.busy?app.T("Подключаем…","Connecting…"):connected?app.T("● Подключена","● Connected"):d!=null&&d.State=="Unknown"?app.T("Неизвестно","Unknown"):app.T("○ Не подключена","○ Disconnected");
 connect.Text=connected?app.T("Отключить","Disconnect"):app.T("Подключить","Connect");connect.Enabled=ready&&d!=null&&d.Kind=="Audio";connect.Accent=!connected;
 mute.Glyph=app.volumeValue==0?"muted":"sound";mute.Enabled=ready&&connected&&app.endpointId!="";
 slider.Enabled=ready&&connected&&app.endpointId!="";if(!slider.Capture&&app.volumeValue>=0)slider.Value=app.volumeValue;volume.Text=connected&&app.endpointId!=""&&app.volumeValue>=0?app.volumeValue+"%":"—";
 media.Text=app.T("Медиаплеер","Media player");full.Text=app.T("Полное окно","Full window");foreach(var b in new[]{mute,media,full,connect})b.Invalidate();slider.Invalidate();Invalidate();
 }
 protected override void Dispose(bool disposing){if(disposing){closing=true;if(dismissal!=null)dismissal.Dispose();if(refresh!=null)refresh.Dispose();if(motion!=null)motion.Dispose();if(tips!=null)tips.Dispose();}base.Dispose(disposing);}
 sealed class FlatTrayButton:Button{
 public string Glyph="";public bool Accent;bool hover,down;
 public FlatTrayButton(){FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);}
 protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
 protected override void OnMouseLeave(EventArgs e){hover=false;down=false;Invalidate();base.OnMouseLeave(e);}
 protected override void OnMouseDown(MouseEventArgs e){down=true;Invalidate();base.OnMouseDown(e);}
 protected override void OnMouseUp(MouseEventArgs e){down=false;Invalidate();base.OnMouseUp(e);}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.Clear(FlyoutSurface);g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;Color fill=Accent&&Enabled?Purple:dark?Color.FromArgb(47,40,61):Color.FromArgb(234,229,244);if(hover&&Enabled)fill=ControlPaint.Light(fill,.09f);if(down)fill=ControlPaint.Dark(fill,.06f);using(var path=Round(new RectangleF(1,1,Width-2,Height-2),9))using(var b=new SolidBrush(fill))g.FillPath(b,path);Color ink=Enabled?(Accent?Color.White:Ink):DisabledInk;
 if(Glyph!=""&&Text==""){DrawGlyph(g,Glyph=="muted"?"sound":Glyph,new RectangleF((Width-19)/2f,(Height-19)/2f,19,19),ink);if(Glyph=="muted")using(var p=new Pen(ink,2))g.DrawLine(p,(Width-19)/2f,(Height-19)/2f,(Width+19)/2f,(Height+19)/2f);}
 else if(Glyph!=""){DrawGlyph(g,Glyph,new RectangleF(12,(Height-18)/2f,18,18),ink);TextRenderer.DrawText(g,Text,Font,new Rectangle(36,0,Width-42,Height),ink,TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.EndEllipsis);}
 else TextRenderer.DrawText(g,Text,Font,ClientRectangle,ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
 if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(3,3,Width-6,Height-6));}
 }
 }

}