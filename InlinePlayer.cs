using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Threading.Tasks;
partial class App {
 InlinePlayer mainPlayer;
 bool playerExpanded, inlinePending; readonly System.Collections.Generic.Queue<string> mediaCommands=new System.Collections.Generic.Queue<string>(); DateTime mediaLastGood;
 MediaInfo lastMedia;
 System.Windows.Forms.Timer inlineTimer;
 void InitInlinePlayer(){
 mainPlayer=new InlinePlayer(this){Visible=false};Controls.Add(mainPlayer);
 inlineTimer=new System.Windows.Forms.Timer{Interval=4000};
 inlineTimer.Tick+=async(s,e)=>await PollInline("status");
 FormClosed+=(s,e)=>{inlineTimer.Stop();inlineTimer.Dispose();CloseMediaWorker();};
 VisibleChanged+=(s,e)=>UpdateInlinePolling();
 }
 void UpdateInlinePolling(){
 if(inlineTimer==null||IsDisposed||Disposing)return;
 bool active=(Visible&&playerExpanded)||FlyoutVisible||MusicWidgetVisible;
 if(active)mediaWorkerWanted=true;if(active&&!inlineTimer.Enabled){inlineTimer.Start();var task=PollInline("status");}
 else if(!active&&inlineTimer.Enabled){inlineTimer.Stop();mediaCommands.Clear();PauseMediaWorker();}
 }
 void LayoutInlinePlayer(){
 if(mainPlayer==null)return;
 mainPlayer.Visible=playerExpanded;
 mediaButton.Text=playerExpanded?T("Скрыть плеер","Hide player"):T("Медиаплеер","Media player");
 if(playerExpanded){
 if(compact){mainPlayer.Bounds=new Rectangle(32,375,382,110);compactButton.Location=new Point(32,497);}
 else{art.Bounds=new Rectangle(444,16,440,296);mainPlayer.Bounds=new Rectangle(444,326,440,110);}
 mainPlayer.BringToFront();mainPlayer.RefreshMedia(lastMedia);
 }
 UpdateInlinePolling();
 }
 void OpenInlinePlayer(){
 if(IsDisposed||dialogOpen)return;
 if(!Visible&&mode=="tray"){var w=Screen.FromPoint(Cursor.Position).WorkingArea;ShowFlyout(new Point(w.Right-24,w.Bottom+2));return;}
 playerExpanded=!playerExpanded;LayoutExtras();UpdateInlinePolling();
 }
 async Task PollInline(string action){
 if(IsDisposed||previewRendering)return;if(inlinePending){if(action!="status"&&mediaCommands.Count<12)mediaCommands.Enqueue(action);return;}
 if(action=="status"&&!(Visible&&playerExpanded)&&!FlyoutVisible&&!MusicWidgetVisible)return;
 inlinePending=true;
 try{
 if(action!="status"&&!(Visible&&playerExpanded)&&!FlyoutVisible&&!MusicWidgetVisible)return;if(action!="status"){var response=await Task.Run(()=>ReadMedia(action));if(response==null||!response.accepted){lastFailure=T("Команда не поддерживается проигрывателем.","Player rejected this command.");return;}}
 var m=await Task.Run(()=>ReadMedia("status"));if(IsDisposed)return;if(m!=null&&m.available)mediaLastGood=DateTime.UtcNow;else if(lastMedia!=null&&(DateTime.UtcNow-mediaLastGood).TotalSeconds<10)return;lastMedia=m;SyncMusicWidget();
 if(mainPlayer!=null&&!mainPlayer.IsDisposed)mainPlayer.RefreshMedia(m);
 if(trayFlyout!=null&&!trayFlyout.IsDisposed)trayFlyout.RefreshTrack(m);
 }catch(Exception ex){if(IsDisposed)return;lastFailure=ex.Message;if(lastMedia!=null&&(DateTime.UtcNow-mediaLastGood).TotalSeconds<15)return;lastMedia=null;SyncMusicWidget();if(mainPlayer!=null&&!mainPlayer.IsDisposed)mainPlayer.RefreshMedia(null);if(trayFlyout!=null&&!trayFlyout.IsDisposed)trayFlyout.RefreshTrack(null);}
 finally{inlinePending=false;string queued=mediaCommands.Count>0?mediaCommands.Dequeue():null;if(queued!=null&&!IsDisposed&&!Disposing){var pending=PollInline(queued);}}
 }
 sealed class InlinePlayer:Control{
 readonly App app;
 readonly MediaKey prev,play,next;
 Image artwork;string key="",title="",artist="";
 public InlinePlayer(App a){
 app=a;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);BackColor=Bg;
 prev=new MediaKey("previous"){AccessibleName=a.T("Предыдущий трек","Previous track")};play=new MediaKey("playpause"){AccessibleName=a.T("Пауза / воспроизведение","Play / pause")};next=new MediaKey("next"){AccessibleName=a.T("Следующий трек","Next track")};
 foreach(var b in new[]{prev,play,next}){var button=b;button.Enabled=false;button.Click+=async(s,e)=>await app.PollInline(button.Action);Controls.Add(button);}
 RefreshMedia(null);
 }
 protected override void OnParentChanged(EventArgs e){base.OnParentChanged(e);LayoutMedia();} protected override void OnResize(EventArgs e){base.OnResize(e);LayoutMedia();} void LayoutMedia(){if(prev==null)return;if(Parent is TrayFlyout){prev.Bounds=new Rectangle(88,45,34,32);play.Bounds=new Rectangle(140,44,34,34);next.Bounds=new Rectangle(192,45,34,32);return;}int x=98;int y=Height-35;prev.Bounds=new Rectangle(x,y,32,28);play.Bounds=new Rectangle(x+42,y-2,34,32);next.Bounds=new Rectangle(x+87,y,32,28);}
 public void RefreshMedia(MediaInfo m){
 bool ok=m!=null&&m.available;title=ok&&!string.IsNullOrEmpty(m.title)?m.title:app.T("Нет активного трека","No active track");artist=ok?m.artist??"":app.T("Откройте музыку","Open a music player");
 prev.Enabled=ok&&m.canPrevious;play.Enabled=ok&&m.canToggle;next.Enabled=ok&&m.canNext;play.Playing=ok&&m.playing;
 string k=ok&&!string.IsNullOrEmpty(m.cover)?m.cover:"";if(k!=key){key=k;Image old=artwork;artwork=null;try{if(k.Length>0)using(var ms=new MemoryStream(Convert.FromBase64String(k)))using(var im=Image.FromStream(ms))artwork=new Bitmap(im);}catch{}if(old!=null)old.Dispose();}
 Invalidate(true);
 }
 protected override void Dispose(bool d){if(d&&artwork!=null){artwork.Dispose();artwork=null;}base.Dispose(d);}
 protected override void OnPaintBackground(PaintEventArgs e){var fly=Parent as TrayFlyout;if(fly!=null)fly.PaintGradient(e.Graphics,Location);else PaintControlBackdrop(e.Graphics,this);}
 static Color PanelTop{get{return dark?Color.FromArgb(39,31,55):Color.FromArgb(241,230,251);}}
 static Color PanelBottom{get{return dark?Color.FromArgb(33,28,47):Color.FromArgb(233,222,247);}}
 protected override void OnPaint(PaintEventArgs e){
 if(Width<4||Height<4)return;var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
 if(!(Parent is TrayFlyout))using(var p=Round(new RectangleF(1,1,Width-2,Height-2),14))using(var b=new LinearGradientBrush(ClientRectangle,PanelTop,PanelBottom,35f)){g.FillPath(b,p);}
 bool trayMode=Parent is TrayFlyout;int cover=trayMode?76:Math.Min(76,Height-20);var r=new Rectangle(trayMode?0:12,trayMode?0:10,cover,cover);var state=g.Save();using(var p=Round(r,9)){g.SetClip(p);if(artwork!=null){float scale=Math.Max(r.Width/(float)artwork.Width,r.Height/(float)artwork.Height);float w=r.Width/scale,h=r.Height/scale;g.DrawImage(artwork,r,(artwork.Width-w)/2,(artwork.Height-h)/2,w,h,GraphicsUnit.Pixel);}else{using(var b=new SolidBrush(Card))g.FillRectangle(b,r);DrawGlyph(g,"music",new RectangleF(r.X+(r.Width-26)/2f,r.Y+(r.Height-26)/2f,26,26),Purple);}}g.Restore(state);
 using(var t=new Font("Segoe UI Semibold",10.5f))using(var s=new Font("Segoe UI",9)){TextRenderer.DrawText(g,title,t,new Rectangle(trayMode?88:98,trayMode?0:8,Math.Max(1,Width-(trayMode?88:110)),24),Ink,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);TextRenderer.DrawText(g,artist,s,new Rectangle(trayMode?88:98,trayMode?23:33,Math.Max(1,Width-(trayMode?88:110)),20),Muted,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);}
 var fly=Parent as TrayFlyout;
 }
 sealed class MediaKey:Button{
 public readonly string Action;public bool Playing;bool hover;
 public MediaKey(string action){Action=action;FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.Opaque,true);BackColor=PanelBottom;}
 protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
 protected override void OnMouseLeave(EventArgs e){hover=false;Invalidate();base.OnMouseLeave(e);}
 protected override void OnPaintBackground(PaintEventArgs e){} protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;var owner=Parent as InlinePlayer;var fly=owner==null?null:owner.Parent as TrayFlyout;var r=owner==null?ClientRectangle:new Rectangle(-Left,-Top,owner.Width,owner.Height);if(fly!=null)fly.PaintGradient(g,new Point(owner.Left+Left,owner.Top+Top));else if(r.Width>0&&r.Height>0){using(var bg=new LinearGradientBrush(r,PanelTop,PanelBottom,35f))g.FillRectangle(bg,ClientRectangle);}else g.Clear(PanelBottom);g.SmoothingMode=SmoothingMode.AntiAlias;bool primary=Action=="playpause";Color c=Enabled?(primary?Purple:Ink):DisabledInk;
 if((primary&&Enabled)||(hover&&Enabled)){using(var p=Round(new RectangleF(1,1,Width-2,Height-2),primary?Height/2f-1:8))using(var b=new LinearGradientBrush(ClientRectangle,primary?Ink:Color.FromArgb(40,Muted),primary?Ink:Color.FromArgb(40,Muted),90f))g.FillPath(b,p);if(primary)c=Enabled?PanelBottom:DisabledInk;}
 float x=Width/2f,y=Height/2f;using(var b=new SolidBrush(c)){if(primary&&Playing){g.FillRectangle(b,x-5,y-7,4,14);g.FillRectangle(b,x+1,y-7,4,14);}else if(Action=="previous"){g.FillRectangle(b,x-7,y-6,2,12);g.FillPolygon(b,new[]{new PointF(x+5,y-7),new PointF(x-5,y),new PointF(x+5,y+7)});}else{g.FillPolygon(b,new[]{new PointF(x-5,y-7),new PointF(x+6,y),new PointF(x-5,y+7)});if(Action=="next")g.FillRectangle(b,x+6,y-6,2,12);}}
 if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
 }
 }
 }
}
