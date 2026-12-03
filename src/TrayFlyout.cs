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
 static Rectangle FlyoutBounds(Rectangle work,Point anchor,Size size){return TrayGeometry.Place(work,Rectangle.Empty,anchor,size,8);}
 static bool TrayTest(){var w=new Rectangle(0,0,1920,1040);var o=new Rectangle(1600,900,300,140);var b=TrayGeometry.Place(w,o,new Point(1780,950),new Size(360,270),8);var n=new Rectangle(-1920,0,1920,1040);var c=FlyoutBounds(n,new Point(-30,1050),new Size(360,270));return w.Contains(b)&&!b.IntersectsWith(o)&&n.Contains(c)&&c.Bottom==1032;}
 bool FlyoutVisible{get{return trayFlyout!=null&&!trayFlyout.IsDisposed&&trayFlyout.Visible;}}
 void InitFlyout(){
 FormClosed+=(s,e)=>{if(trayFlyout!=null){trayFlyout.Dispose();trayFlyout=null;}};
 }
 void HideFlyout(){if(FlyoutVisible)trayFlyout.HidePanel();}
 void ToggleFlyout(bool fromIcon=true){
 if(mode!="tray"||IsDisposed||dialogOpen)return;
 if(FlyoutVisible){HideFlyout();return;}
 Point p=fromIcon?TrayGeometry.IconAnchor(tray,Cursor.Position):Cursor.Position;if(!fromIcon){var w=Screen.FromPoint(p).WorkingArea;p=new Point(w.Right-24,w.Bottom+2); }
 
 ShowFlyout(p);
 }
 async void ShowFlyout(Point anchor){
 if(flyoutOpening||IsDisposed||dialogOpen)return;
 flyoutOpening=true;
 try{
 if(trayFlyout==null||trayFlyout.IsDisposed)trayFlyout=new TrayFlyout(this);
 flyoutAnchor=anchor;var screen=Screen.FromPoint(anchor);var w=screen.WorkingArea;
 trayFlyout.Sync();trayFlyout.ShowPanel(w,anchor);
 if(!busy&&!refreshing&&!audioAction){var d=list.SelectedItem as Device;if(d==null)await RefreshList();else await RefreshEndpoint(false);}
 }catch(Exception ex){lastFailure=ex.Message;}finally{flyoutOpening=false;}
 }
 void UpdateFlyout(){if(FlyoutVisible)trayFlyout.Sync();}
 sealed partial class TrayFlyout:ThemedDialog {
 readonly App app;
 readonly Label header,device,status,volume;
 readonly FlatTrayButton connect,mute,full; readonly InlinePlayer player;
 readonly SmoothSlider slider;
 readonly System.Windows.Forms.Timer dismissal,refresh;
 readonly ToolTip tips;
 bool closing,animHiding; readonly System.Windows.Forms.Timer motion; readonly System.Diagnostics.Stopwatch clock=new System.Diagnostics.Stopwatch(); Point resting,origin,offset; Rectangle motionWork; Size cornerSize; bool nativeRounded; double startAlpha; Action afterHide;
 public TrayFlyout(App a){
 app=a;Text="Alice Connect";FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;StartPosition=FormStartPosition.Manual;AutoScaleMode=AutoScaleMode.Dpi;ClientSize=new Size(300,244);BackColor=FlyoutSurface;ForeColor=Ink;KeyPreview=true;
 tips=new ToolTip{InitialDelay=400,ShowAlways=true};
 header=app.StudioLabel("Alice Connect",39,9,180,22);header.Font=new Font("Segoe UI Semibold",10);header.ForeColor=Muted;
 device=app.StudioLabel("",16,38,172,26);device.Font=new Font("Segoe UI Semibold",12);device.AutoEllipsis=true;
 status=app.StudioLabel("",16,62,172,20);status.Font=new Font("Segoe UI",10);status.AutoEllipsis=true;
 connect=new FlatTrayButton{Location=new Point(188,43),Size=new Size(96,32),Glyph="",Font=new Font("Segoe UI",10)};connect.Click+=async(s,e)=>{var d=app.list.SelectedItem as Device;if(d==null||app.busy||app.audioAction)return;await app.Change(d.State!="Connected");Sync();};
 mute=new FlatTrayButton{Location=new Point(12,178),Size=new Size(30,30),Glyph="sound",Font=new Font("Segoe UI",10)};mute.AccessibleName=app.T("Выключить или вернуть звук","Mute or restore sound");tips.SetToolTip(mute,mute.AccessibleName);mute.Click+=async(s,e)=>{if(app.busy||app.audioAction)return;await app.ToggleMute();Sync();};
 slider=new SmoothSlider{Location=new Point(45,178),Size=new Size(195,30),AccessibleName=app.T("Громкость колонки","Speaker volume")};
 volume=app.StudioLabel("—",240,178,44,30);volume.TextAlign=ContentAlignment.MiddleRight;volume.Font=new Font("Segoe UI",10);volume.ForeColor=Muted;
 slider.Scroll+=(s,e)=>app.RequestVolume(slider.Value);
 player=new InlinePlayer(app){Location=new Point(16,93),Size=new Size(268,80)};
 full=new FlatTrayButton{Location=new Point(16,211),Size=new Size(268,26),Glyph="screen",Font=new Font("Segoe UI",10)};full.Click+=(s,e)=>HidePanel(()=>{app.compact=false;app.SaveExtra("Compact","0");app.OpenWindow();});
 var widget=new FlatTrayButton{Location=new Point(226,6),Size=new Size(28,28),Glyph="music"};widget.AccessibleName=app.T("Музыкальный виджет","Music widget");tips.SetToolTip(widget,widget.AccessibleName);widget.Click+=(s,e)=>HidePanel(()=>app.ShowMusicWidget());header.Width=180;var dismiss=new FlatTrayButton{Location=new Point(260,6),Size=new Size(28,28),Glyph="close",AccessibleName=app.T("Скрыть панель","Hide panel")};dismiss.Click+=(s,e)=>HidePanel();Controls.AddRange(new Control[]{header,device,status,connect,mute,volume,slider,player,full,widget,dismiss});
 motion=new System.Windows.Forms.Timer{Interval=15};motion.Tick+=(s,e)=>AnimateTick();dismissal=new System.Windows.Forms.Timer{Interval=80};dismissal.Tick+=(s,e)=>CheckOutsideClick();
 refresh=new System.Windows.Forms.Timer{Interval=750};refresh.Tick+=(s,e)=>{if(Visible&&!animHiding){Sync();if(!motion.Enabled)KeepAboveTaskbar();}};
 
 VisibleChanged+=(s,e)=>{if(Visible){outsideArmed=false;outsideAutoHide=ReadPref("TrayAutoHide","0")=="1";dismissal.Start();refresh.Start();Sync();player.RefreshMedia(app.lastMedia);}else{refresh.Stop();dismissal.Stop();}app.UpdateInlinePolling();};
 KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape){HidePanel();e.Handled=true;e.SuppressKeyPress=true;}};
 FormClosing+=(s,e)=>{if(!closing&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;HidePanel();}};
 }
 bool outsideArmed,outsideAutoHide;
 void CheckOutsideClick(){if(!Visible||animHiding)return;if(!motion.Enabled)KeepAboveTaskbar();if(!outsideAutoHide)return;bool down=Control.MouseButtons!=MouseButtons.None;if(!down){outsideArmed=true;return;}if(!outsideArmed)return;outsideArmed=false;Point p=Cursor.Position;if(Bounds.Contains(p)||slider.Capture)return;var screen=Screen.FromPoint(p);if(!screen.WorkingArea.Contains(p))return;HidePanel();}
 void KeepAboveTaskbar(){var w=Screen.FromPoint(app.flyoutAnchor).WorkingArea;var o=TrayGeometry.Overflow(w,app.flyoutAnchor);if(!w.Contains(Bounds)||(!o.IsEmpty&&o.IntersectsWith(Bounds))){resting=TrayGeometry.Place(w,o,app.flyoutAnchor,Size,8).Location;Location=resting;}}
 static Color FlyoutSurface{get{return dark?Color.FromArgb(29,25,43):Color.FromArgb(248,246,252);}}
 protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x80;p.ExStyle&=~0x40000;return p;}}
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);int border=unchecked((int)0xfffffffe),round=2;try{nativeRounded=DwmSetWindowAttribute(Handle,33,ref round,4)==0;DwmSetWindowAttribute(Handle,34,ref border,4);}catch{}UpdateCornerRegion();}
 void UpdateCornerRegion(){if(nativeRounded&&Opacity>=.999&&(motion==null||!motion.Enabled)){AllowTransparency=false;if(Region!=null){var prior=Region;Region=null;prior.Dispose();}return;}if(Width<3||Height<3||(cornerSize==Size&&Region!=null))return;cornerSize=Size;var previous=Region;{using(var p=Round(new RectangleF(0,0,Width,Height),16))Region=new Region(p);}if(previous!=null)previous.Dispose();}
 protected override void OnResize(EventArgs e){base.OnResize(e);if(motion!=null)UpdateCornerRegion();}
 public void PaintGradient(Graphics g,Point offset){PaintCachedGradient(g,offset);} protected override void OnPaintBackground(PaintEventArgs e){PaintGradient(e.Graphics,Point.Empty);} public void RefreshSpectrumOnly(){if(player!=null&&!player.IsDisposed)player.Invalidate(new Rectangle(player.Width-65,player.Height-40,65,40));} public void RefreshTrack(MediaInfo m){if(player!=null&&!player.IsDisposed)player.RefreshMedia(m);}
 protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;e.Graphics.DrawIcon(app.Icon,new Rectangle(16,11,17,17));using(var pen=new Pen(dark?Color.FromArgb(25,255,255,255):Color.FromArgb(30,40,25,60))){e.Graphics.DrawLine(pen,16,86,Width-16,86);e.Graphics.DrawLine(pen,16,209,Width-16,209);}}
 public void ShowPanel(Rectangle work,Point anchor){motion.Stop();afterHide=null;animHiding=false;motionWork=work;resting=TrayGeometry.Place(work,TrayGeometry.Overflow(work,anchor),anchor,Size,8).Location;offset=anchor.X<work.Left?new Point(-9,0):anchor.X>=work.Right?new Point(9,0):anchor.Y<work.Top?new Point(0,-9):new Point(0,9);origin=resting;Location=origin;Opacity=SystemInformation.IsMenuAnimationEnabled?.06:1;startAlpha=Opacity;Show();Activate();resting=TrayGeometry.Place(work,TrayGeometry.Overflow(work,anchor),anchor,Size,8).Location;origin=SafeMotionOrigin(work,anchor,resting);Location=origin;UpdateCornerRegion();if(!SystemInformation.IsMenuAnimationEnabled){Location=resting;Opacity=1;UpdateCornerRegion();return;}clock.Restart();motion.Start();}
 Point SafeMotionOrigin(Rectangle work,Point anchor,Point end){var c=new Point(end.X+Width/2,end.Y+Height/2);double dx=anchor.X-c.X,dy=anchor.Y-c.Y,mag=Math.Max(1,Math.Sqrt(dx*dx+dy*dy));var candidate=ClampMotion(work,Size,new Point(end.X+(int)Math.Round(dx/mag*8),end.Y+(int)Math.Round(dy/mag*8)),8);var obstacle=TrayGeometry.Overflow(work,anchor);var path=Rectangle.Union(new Rectangle(candidate,Size),new Rectangle(end,Size));if(!obstacle.IsEmpty){obstacle.Inflate(4,4);if(path.IntersectsWith(obstacle))return end;}return candidate;}
 void AnimateTick(){double t=Math.Min(1,clock.Elapsed.TotalMilliseconds/(animHiding?170:260));double eased=MotionCurve(t);Point end=resting;Location=ClampMotion(motionWork,Size,new Point((int)Math.Round(origin.X+(end.X-origin.X)*eased),(int)Math.Round(origin.Y+(end.Y-origin.Y)*eased)),8);Opacity=Math.Max(.01,Math.Min(1,startAlpha+((animHiding?0:1)-startAlpha)*eased));if(t<1)return;motion.Stop();if(animHiding){Hide();Opacity=1;Location=resting;animHiding=false;var action=afterHide;afterHide=null;if(action!=null)action();}else{Opacity=1;Location=resting;UpdateCornerRegion();}}
 public void HidePanel(){HidePanel(null);} public void HidePanel(Action then){dismissal.Stop();if(!Visible){if(then!=null)then();return;}if(animHiding){if(then!=null&&afterHide==null)afterHide=then;return;}app.flyoutDismissed=DateTime.UtcNow;afterHide=then;if(!SystemInformation.IsMenuAnimationEnabled){Hide();afterHide=null;if(then!=null)then();return;}animHiding=true;origin=Location;startAlpha=Opacity;clock.Restart();motion.Start();UpdateCornerRegion();}
 string syncKey=""; public void Sync(){
 if(IsDisposed||Disposing)return;var d=app.list.SelectedItem as Device;bool connected=d!=null&&d.State=="Connected";bool ready=!app.busy&&!app.audioAction&&!app.dialogOpen;
 BackColor=FlyoutSurface;ForeColor=Ink;header.ForeColor=Muted;device.ForeColor=Ink;status.ForeColor=connected&&!app.busy?Good:Muted;volume.ForeColor=Muted;
 device.Text=d==null?app.T("Нет устройства","No device"):d.Name;
 status.Text=app.busy?app.T("Подключаем…","Connecting…"):connected?app.T("● Подключена","● Connected"):d!=null&&d.State=="Unknown"?app.T("Неизвестно","Unknown"):app.T("○ Не подключена","○ Disconnected");
 connect.Text=connected?app.T("Отключить","Disconnect"):app.T("Подключить","Connect");connect.Enabled=ready&&d!=null&&d.Kind=="Audio";connect.Accent=!connected;
 mute.Glyph=app.volumeValue==0?"muted":"sound";mute.Enabled=ready&&connected;
 slider.Enabled=app.AudioAvailable&&!app.audioAction;if(!slider.Capture&&app.volumeValue>=0)slider.Value=app.volumeValue;volume.Text=connected&&app.volumeValue>=0?app.volumeValue+"%":"—";
 full.Text=app.T("Полное окно","Full window");string k=string.Join("|",new[]{dark.ToString(),Purple.ToArgb().ToString(),connected.ToString(),ready.ToString(),Convert.ToString(app.busy),Convert.ToString(app.volumeValue),device.Text,status.Text,connect.Text,slider.Enabled.ToString(),Convert.ToString(app.english)});if(k!=syncKey){syncKey=k;foreach(var b in new[]{mute,full,connect})b.Invalidate();slider.Invalidate();Invalidate();}
 }
 protected override void Dispose(bool disposing){if(disposing){closing=true;if(dismissal!=null)dismissal.Dispose();if(refresh!=null)refresh.Dispose();if(motion!=null)motion.Dispose();if(tips!=null)tips.Dispose();if(waveTimer!=null){waveTimer.Stop();waveTimer.Dispose();}DisposeWaves();}base.Dispose(disposing);}
 sealed class FlatTrayButton:Button{
 public string Glyph="";public bool Accent;bool hover,down;
 public FlatTrayButton(){FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);}
 protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
 protected override void OnMouseLeave(EventArgs e){hover=false;down=false;Invalidate();base.OnMouseLeave(e);}
 protected override void OnMouseDown(MouseEventArgs e){down=true;Invalidate();base.OnMouseDown(e);}
 protected override void OnMouseUp(MouseEventArgs e){down=false;Invalidate();base.OnMouseUp(e);}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;var parent=Parent as TrayFlyout;if(parent!=null)parent.PaintGradient(g,Location);else g.Clear(FlyoutSurface);g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;Color fill=Accent&&Enabled?Purple:dark?Color.FromArgb(26,255,255,255):Color.FromArgb(18,30,20,45);if(hover&&Enabled)fill=dark?Color.FromArgb(43,255,255,255):Color.FromArgb(32,30,20,45);if(down)fill=dark?Color.FromArgb(62,255,255,255):Color.FromArgb(48,30,20,45);if(Accent||hover||down||Glyph==""){using(var path=Round(new RectangleF(1,1,Width-2,Height-2),Height/2f-1))using(var b=new SolidBrush(fill))g.FillPath(b,path);}Color ink=Enabled?(Accent?Color.White:Ink):DisabledInk;
 if(Glyph=="close"){float x=Width/2f,y=Height/2f;using(var pen=new Pen(ink,1.5f)){pen.StartCap=pen.EndCap=System.Drawing.Drawing2D.LineCap.Round;g.DrawLine(pen,x-4,y-4,x+4,y+4);g.DrawLine(pen,x+4,y-4,x-4,y+4);}}else if(Glyph!=""&&Text==""){DrawGlyph(g,Glyph=="muted"?"sound":Glyph,new RectangleF((Width-19)/2f,(Height-19)/2f,19,19),ink);if(Glyph=="muted")using(var p=new Pen(ink,1.5f))g.DrawLine(p,(Width-19)/2f,(Height-19)/2f,(Width+19)/2f,(Height+19)/2f);}
 else if(Glyph!=""){DrawGlyph(g,Glyph,new RectangleF(3,(Height-18)/2f,18,18),ink);TextRenderer.DrawText(g,Text,Font,new Rectangle(32,0,Width-48,Height),ink,TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.EndEllipsis);if(Glyph=="screen"){using(var pen=new Pen(ink,1.4f)){float x=Width-12,y=Height/2f;g.DrawLines(pen,new[]{new PointF(x-4,y-4),new PointF(x,y),new PointF(x-4,y+4)});}}}
 else TextRenderer.DrawText(g,Text,Font,ClientRectangle,ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
 if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(3,3,Width-6,Height-6));}
 }
 }

}