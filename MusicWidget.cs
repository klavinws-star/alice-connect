using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.IO;
partial class App {
 MusicWidget musicWidget;
 bool MusicWidgetVisible{get{return musicWidget!=null&&!musicWidget.IsDisposed&&musicWidget.Visible;}}
 void UpdateWidgetButton(){if(widgetButton!=null&&!widgetButton.IsDisposed)widgetButton.Text=MusicWidgetVisible?T("Скрыть виджет","Hide widget"):T("Музыкальный виджет","Music widget");}
 void ShowMusicWidget(){
  if(MusicWidgetVisible){musicWidget.Activate();return;}
  musicWidget=new MusicWidget(this);musicWidget.FormClosed+=(s,e)=>{musicWidget=null;UpdateInlinePolling();UpdateWidgetButton();};musicWidget.Show();UpdateInlinePolling();UpdateWidgetButton();var pending=RefreshEndpoint(false);
 }
 void SyncMusicWidget(){if(MusicWidgetVisible)musicWidget.Sync(lastMedia);}
 sealed partial class MusicWidget:Form{
 readonly App app;
 readonly Timer timer;
 readonly WidgetKey prev,play,next,theme,close;
 readonly SmoothSlider slider;
 Image art;string artKey="",title="",artist="";
 int style,effect,sizePreset,intensity;
 bool lastSystemDark=SystemDark(),playing,opening,settingsOpen; bool autoHideHeader; float headerAlpha=1; DateTime headerUntil=DateTime.UtcNow.AddSeconds(3); Timer headerTimer; Point headerLastCursor;
 int generation,opacityPercent;
 MusicSignal signal;string device="";
 DateTime retry,systemCheck;float level,hit,rawLevel;
 double phase;long lastOnsets;float beatAge=3;readonly float[] bands=new float[24],targetBands=new float[24];
 Bitmap artCache; int artCacheSize=-1; Image artCacheSource; double renderMs; int frameBudgetInterval=20; double processLoad,lastCpuMs,lastCpuWall; readonly System.Diagnostics.Stopwatch budgetClock=System.Diagnostics.Stopwatch.StartNew(); GpuBackdrop gpu; bool gpuAttempted; string gpuStatus="CPU"; Bitmap frame,effectLayer;bool frameDirty=true;
 Color album=Color.FromArgb(146,105,217);
 readonly System.Diagnostics.Stopwatch clock=new System.Diagnostics.Stopwatch();
 int PrefInt(string key,int fallback,int min,int max){int n;if(!int.TryParse(ReadPref(key,fallback.ToString()),out n))n=fallback;return Math.Max(min,Math.Min(max,n));}
 public MusicWidget(App a){
  app=a;Text="Alice Music";FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=ReadPref("MusicWidgetPinned","1")=="1";StartPosition=FormStartPosition.Manual;DoubleBuffered=true;AutoScaleMode=AutoScaleMode.None;KeyPreview=true;
  style=PrefInt("MusicWidgetTheme",0,0,7);effect=PrefInt("MusicWidgetEffect",1,0,11);sizePreset=PrefInt("MusicWidgetSize",1,0,2);intensity=PrefInt("MusicWidgetIntensity",75,10,100);opacityPercent=PrefInt("MusicWidgetOpacity",100,65,100);Opacity=opacityPercent/100.0;
  prev=Key("previous");play=Key("playpause");next=Key("next");theme=Key("palette");close=Key("close");
  prev.AccessibleName=app.T("Предыдущий трек","Previous track");play.AccessibleName=app.T("Пауза / воспроизведение","Play / pause");next.AccessibleName=app.T("Следующий трек","Next track");
  prev.Click+=async(s,e)=>await app.PollInline("previous");play.Click+=async(s,e)=>await app.PollInline("playpause");next.Click+=async(s,e)=>await app.PollInline("next");
  theme.AccessibleName=app.T("Оформление виджета","Widget appearance");theme.Click+=(s,e)=>ShowStyleMenu();close.Click+=(s,e)=>Close();close.AccessibleName=app.T("Закрыть виджет","Close widget");
  slider=new SmoothSlider{AccessibleName=app.T("Громкость","Volume")};slider.Scroll+=(s,e)=>app.RequestVolume(slider.Value);Controls.Add(slider);
  autoHideHeader=ReadPref("WidgetAutoHideHeader","1")=="1";FitWidget();var work=TrayGeometry.SafeWork(Screen.FromPoint(Cursor.Position).WorkingArea,Cursor.Position);Location=ClampMotion(work,Size,new Point(work.Right-Width-24,work.Bottom-Height-24),12);int px,py;if(int.TryParse(ReadPref("MusicWidgetX",""),out px)&&int.TryParse(ReadPref("MusicWidgetY",""),out py)){var remembered=new Point(px,py);Location=ClampMotion(Screen.FromPoint(remembered).WorkingArea,Size,remembered,8);}
  MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Left){ReleaseCapture();SendMessage(Handle,0xA1,new IntPtr(2),IntPtr.Zero);RememberLocation();}};
  MouseUp+=(s,e)=>{Location=ClampMotion(Screen.FromControl(this).WorkingArea,Size,Location,10);};
  KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)Close();else RevealHeader();};headerTimer=new Timer{Interval=30};headerTimer.Tick+=(s,e)=>HeaderTick();headerTimer.Start();
  timer=new Timer{Interval=20};timer.Tick+=async(s,e)=>await Tick();clock.Start();timer.Start();Sync(app.lastMedia);
 }
 void RememberLocation(){if(previewRendering||IsDisposed)return;var w=Screen.FromControl(this).WorkingArea;Point p=ClampMotion(w,Size,Location,8);if(Math.Abs(p.X-w.Left)<18)p.X=w.Left+8;if(Math.Abs(p.X+Width-w.Right)<18)p.X=w.Right-Width-8;if(Math.Abs(p.Y-w.Top)<18)p.Y=w.Top+8;if(Math.Abs(p.Y+Height-w.Bottom)<18)p.Y=w.Bottom-Height-8;Location=p;app.SaveExtra("MusicWidgetX",p.X.ToString());app.SaveExtra("MusicWidgetY",p.Y.ToString());}
 void RevealHeader(){headerUntil=DateTime.UtcNow.AddSeconds(3);}
 void HeaderTick(){if(IsDisposed||Disposing||!Visible)return;Point cursor=Cursor.Position;Point local=PointToClient(cursor);bool over=local.X>=0&&local.X<Width&&local.Y>=0&&local.Y<29;if(over&&cursor!=headerLastCursor)RevealHeader();headerLastCursor=cursor;bool shown=!autoHideHeader||settingsOpen||over||DateTime.UtcNow<headerUntil||theme.Focused||close.Focused;float before=headerAlpha;float target=shown?1:0;headerAlpha=SystemInformation.IsMenuAnimationEnabled?Math.Max(0,Math.Min(1,headerAlpha+(shown?.20f:-.15f))):target;bool active=shown&&headerAlpha>.15f;bool show=headerAlpha>.005f;if(theme.Visible!=show)theme.Visible=close.Visible=show;if(theme.Enabled!=active)theme.Enabled=close.Enabled=active;if(headerTimer!=null){int period=headerAlpha>0&&headerAlpha<1?30:120;if(headerTimer.Interval!=period)headerTimer.Interval=period;}if(Math.Abs(before-headerAlpha)>.001f){Invalidate(new Rectangle(0,0,Width,29));theme.Invalidate();close.Invalidate();}}
 WidgetKey Key(string glyph){var b=new WidgetKey(this,glyph){AccessibleName=glyph};Controls.Add(b);return b;}
 float ScaleX{get{return Width/380f;}} float ScaleY{get{return Height/184f;}}
 Rectangle Rect(float x,float y,float w,float h){return new Rectangle((int)Math.Round(x*ScaleX),(int)Math.Round(y*ScaleY),(int)Math.Round(w*ScaleX),(int)Math.Round(h*ScaleY));}
 void FitWidget(){
  ClientSize=new[]{new Size(280,108),new Size(380,166),new Size(450,204)}[sizePreset];
  if(sizePreset==0){prev.Bounds=new Rectangle(88,69,26,28);play.Bounds=new Rectangle(118,67,32,32);next.Bounds=new Rectangle(154,69,26,28);theme.Bounds=new Rectangle(224,5,24,24);close.Bounds=new Rectangle(250,5,24,24);}else{prev.Bounds=Rect(123,120,34,32);play.Bounds=Rect(164,117,43,38);next.Bounds=Rect(214,120,34,32);theme.Bounds=Rect(308,9,27,27);close.Bounds=Rect(341,9,27,27);}
  slider.Bounds=sizePreset==0?new Rectangle(189,71,77,24):Rect(258,124,96,24);
  ApplyWidgetCorners();
  frameDirty=true;Invalidate(true);
 }
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);ApplyWidgetCorners();} void ApplyWidgetCorners(){if(Width<3||Height<3)return;bool native=false;if(IsHandleCreated&&Opacity>=.999){try{AllowTransparency=false;int round=2,none=unchecked((int)0xfffffffe);native=DwmSetWindowAttribute(Handle,33,ref round,4)==0;DwmSetWindowAttribute(Handle,34,ref none,4);}catch{}}var old=Region;if(native)Region=null;else using(var p=Round(new RectangleF(0,0,Width,Height),16))Region=new Region(p);if(old!=null)old.Dispose();} void StopSignal(){generation++;var old=signal;signal=null;device="";if(old!=null)Task.Run(()=>{try{SharedMusicSignal.Release(old);}catch{}});}
 void AdjustFrameBudget(){double now=budgetClock.Elapsed.TotalMilliseconds;if(now-lastCpuWall<2000)return;double cpu;using(var p=System.Diagnostics.Process.GetCurrentProcess())cpu=p.TotalProcessorTime.TotalMilliseconds;if(lastCpuWall>0){processLoad=100*(cpu-lastCpuMs)/(now-lastCpuWall)/Math.Max(1,Environment.ProcessorCount);if(processLoad>2.0)frameBudgetInterval=Math.Min(120,frameBudgetInterval+12);else if(processLoad<1.6)frameBudgetInterval=Math.Max(16,frameBudgetInterval-4);}lastCpuWall=now;lastCpuMs=cpu;}
 async Task Tick(){
  if(IsDisposed||Disposing||!Visible)return;
  AdjustFrameBudget();string id=app.AudioAvailable?app.endpointId:"";
  if(signal!=null&&(device!=id||signal.Stopped))StopSignal();
  if(effect==0&&signal!=null)StopSignal();
  if(effect!=0&&signal==null&&!opening&&!string.IsNullOrEmpty(id)&&DateTime.UtcNow>=retry&&!previewRendering){
   opening=true;retry=DateTime.UtcNow.AddSeconds(3);int gen=generation;
   try{var s=await Task.Run(()=>SharedMusicSignal.Acquire(id));if(IsDisposed||Disposing||gen!=generation||app.endpointId!=id)await Task.Run(()=>SharedMusicSignal.Release(s));else{signal=s;device=id;}}
   catch(Exception ex){if(!IsDisposed)app.lastFailure="WASAPI: "+ex.Message;}finally{opening=false;}
  }
  if(IsDisposed||Disposing||!Visible)return;
  if(signal!=null&&signal.Age>3&&playing&&!opening&&DateTime.UtcNow>=retry){retry=DateTime.UtcNow.AddSeconds(4);opening=true;string check=device;float peak=0;try{peak=await Task.Run(()=>WindowsAudio.Peak(check));}catch{}finally{opening=false;}if(IsDisposed||Disposing)return;if(signal!=null&&device==check&&peak>.005f){SharedMusicSignal.Retire(signal);StopSignal();}}
  float n=0,b=0;Array.Clear(targetBands,0,targetBands.Length);if(signal!=null){signal.Read(out n,out b,targetBands);if(lastOnsets!=signal.Onsets){lastOnsets=signal.Onsets;beatAge=0;}}
  double dt=Math.Min(.09,Math.Max(.001,clock.Elapsed.TotalSeconds));clock.Restart();float oldLevel=level;rawLevel=n;
  level+=(n-level)*(float)(1-Math.Exp(-dt*(n>level?38:9)));hit=Math.Max(b,hit*(float)Math.Exp(-dt*10));
  for(int i=0;i<bands.Length;i++)bands[i]+=(targetBands[i]-bands[i])*(float)(1-Math.Exp(-dt*(targetBands[i]>bands[i]?18:8)));
  beatAge=Math.Min(3,beatAge+(float)dt);phase+=dt*(.28+level*1.55+hit*.9);
  if(style==6&&DateTime.UtcNow>=systemCheck){systemCheck=DateTime.UtcNow.AddSeconds(1);bool d=SystemDark();if(d!=lastSystemDark){lastSystemDark=d;frameDirty=true;Invalidate(true);}}
  if(effect!=0&&(level>.003f||oldLevel>.003f||hit>.003f)){frameDirty=true;Invalidate(true);}
 }
 public void Sync(MediaInfo m){
  if(IsDisposed||Disposing)return;
  bool ok=m!=null&&m.available;playing=ok&&m.playing;title=ok?m.title??"":app.T("Нет активного трека","No active track");artist=ok?m.artist??"":app.T("Включите музыку","Play some music");
  prev.Enabled=ok&&m.canPrevious;play.Enabled=ok&&m.canToggle;next.Enabled=ok&&m.canNext;play.Invalidate();
  string k=ok?m.cover??"":"";if(k!=artKey){artKey=k;var old=art;art=null;try{if(k.Length>0)using(var ms=new MemoryStream(Convert.FromBase64String(k)))using(var image=Image.FromStream(ms)){art=new Bitmap(image);album=AlbumColor(art);}}catch{}if(artCache!=null){artCache.Dispose();artCache=null;}artCacheSource=null;if(old!=null)old.Dispose();frameDirty=true;}
  slider.Enabled=app.AudioAvailable&&!app.audioAction;if(!slider.Capture&&app.volumeValue>=0)slider.Value=app.volumeValue;Invalidate(true);
 }
 public Color SliderAccent{get{return Accent;}}
 public Color SliderTrack{get{return LightWidget?Color.FromArgb(160,115,130,165):Color.FromArgb(95,235,220,255);}}
 public void PaintBase(Graphics g,Point off,Rectangle clip){
  if(frame==null||frame.Size!=ClientSize){if(frame!=null)frame.Dispose();frame=new Bitmap(Math.Max(1,Width),Math.Max(1,Height),PixelFormat.Format32bppPArgb);frameDirty=true;}
  if(frameDirty){var sw=System.Diagnostics.Stopwatch.StartNew();if(!gpuAttempted&&effect!=0&&!previewRendering){gpuAttempted=true;try{gpu=new GpuBackdrop();gpuStatus=gpu.Renderer;}catch(Exception ex){gpuStatus="CPU: "+ex.Message;}}
   using(var c=Graphics.FromImage(frame)){try{DrawBackdrop(c,frame.Size,style,effect,level,hit,bands,phase,intensity,album,lastSystemDark,beatAge,gpu);}catch{if(gpu==null)throw;gpu.Dispose();gpu=null;gpuStatus="CPU fallback";DrawBackdrop(c,frame.Size,style,effect,level,hit,bands,phase,intensity,album,lastSystemDark,beatAge);}}
   frameDirty=false;double ms=sw.Elapsed.TotalMilliseconds;renderMs=renderMs*.9+ms*.1;if(timer!=null){int target=Math.Max(frameBudgetInterval,renderMs>20?50:renderMs>10?40:gpu!=null?16:33);if(!SystemInformation.IsMenuAnimationEnabled)target=Math.Max(50,target);if(Math.Abs(timer.Interval-target)>4)timer.Interval=target;}}
  g.DrawImageUnscaled(frame,-off.X,-off.Y);
 }
 protected override void OnPaintBackground(PaintEventArgs e){PaintBase(e.Graphics,Point.Empty,ClientRectangle);}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
  var rect=sizePreset==0?new Rectangle(12,26,62,62):Rect(17,44,92,92);if(art!=null){if(artCache==null||artCacheSource!=art||artCacheSize!=sizePreset||artCache.Size!=rect.Size){if(artCache!=null)artCache.Dispose();artCache=new Bitmap(rect.Width,rect.Height,PixelFormat.Format32bppPArgb);artCacheSource=art;artCacheSize=sizePreset;using(var c=Graphics.FromImage(artCache)){c.SmoothingMode=SmoothingMode.AntiAlias;c.InterpolationMode=InterpolationMode.HighQualityBicubic;using(var path=Round(new RectangleF(0,0,rect.Width,rect.Height),13*ScaleX)){c.SetClip(path);float z=Math.Max(rect.Width/(float)art.Width,rect.Height/(float)art.Height);float aw=rect.Width/z,ah=rect.Height/z;c.DrawImage(art,new Rectangle(0,0,rect.Width,rect.Height),(art.Width-aw)/2,(art.Height-ah)/2,aw,ah,GraphicsUnit.Pixel);}}}g.DrawImageUnscaled(artCache,rect.Location);}else{using(var path=Round(rect,13*ScaleX))using(var b=new SolidBrush(ThemeTop))g.FillPath(b,path);DrawGlyph(g,"music",new RectangleF(rect.X+rect.Width*.31f,rect.Y+rect.Height*.31f,rect.Width*.38f,rect.Height*.38f),Accent);}
  if(headerAlpha>.005f){using(var f=new Font("Segoe UI",sizePreset==0?7.5f:8.5f,FontStyle.Regular))using(var b=new SolidBrush(Color.FromArgb((int)(255*headerAlpha),WidgetMuted)))g.DrawString("ALICE MUSIC",f,b,sizePreset==0?new PointF(12,8):new PointF(18,12));if(effect!=0){using(var b=new SolidBrush(Color.FromArgb((int)(headerAlpha*(signal!=null&&signal.Age<.8?255:95)),Accent)))g.FillEllipse(b,sizePreset==0?new Rectangle(212,14,5,5):Rect(288,20,6,6));}}
  using(var f=new Font("Segoe UI",sizePreset==0?10.5f:13f,FontStyle.Bold))TextRenderer.DrawText(g,title,f,sizePreset==0?new Rectangle(87,28,181,23):Rect(123,45,239,30),WidgetInk,TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter);
  using(var f=new Font("Segoe UI",sizePreset==0?8.5f:10f))TextRenderer.DrawText(g,artist,f,sizePreset==0?new Rectangle(88,49,180,18):Rect(124,76,237,23),WidgetMuted,TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter);
  if(sizePreset!=0)using(var f=new Font("Segoe UI",8.5f))TextRenderer.DrawText(g,app.AudioAvailable?app.volumeValue+"%":"—",f,Rect(261,149,91,19),WidgetMuted,TextFormatFlags.Right|TextFormatFlags.VerticalCenter);
 }
 protected override void Dispose(bool d){if(d){if(headerTimer!=null){headerTimer.Stop();headerTimer.Dispose();}if(timer!=null){timer.Stop();timer.Dispose();}StopSignal();if(gpu!=null){gpu.Dispose();gpu=null;}if(artCache!=null){artCache.Dispose();artCache=null;}if(art!=null)art.Dispose();if(frame!=null){frame.Dispose();frame=null;}if(effectLayer!=null){effectLayer.Dispose();effectLayer=null;}}base.Dispose(d);}
 sealed class WidgetKey:Button{
  readonly MusicWidget w;readonly string glyph;bool hover,down;
  public WidgetKey(MusicWidget owner,string name){w=owner;glyph=name;FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.Opaque,true);Cursor=Cursors.Hand;}
  protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
  protected override void OnMouseLeave(EventArgs e){hover=false;down=false;Invalidate();base.OnMouseLeave(e);}
  protected override void OnMouseDown(MouseEventArgs e){down=true;Invalidate();base.OnMouseDown(e);}
  protected override void OnMouseUp(MouseEventArgs e){down=false;Invalidate();base.OnMouseUp(e);}
  protected override void OnPaintBackground(PaintEventArgs e){}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;w.PaintBase(g,Location,ClientRectangle);g.SmoothingMode=SmoothingMode.AntiAlias;
   bool primary=glyph=="playpause";if(primary||(hover&&glyph!="palette"&&glyph!="close")){using(var p=Round(new RectangleF(1,1,Width-2,Height-2),primary?Height/2f:9))using(var b=new SolidBrush(primary?(Enabled?w.WidgetInk:Color.FromArgb(95,w.WidgetInk)):Color.FromArgb(down?65:35,w.WidgetInk)))g.FillPath(b,p);}
   Color c=Enabled?(primary?w.ThemeBottom:w.WidgetInk):Color.FromArgb(95,w.WidgetInk);if(glyph=="palette"||glyph=="close")c=Color.FromArgb((int)(c.A*w.headerAlpha),c);float x=Width/2f,y=Height/2f;
   if(glyph=="palette"){DrawGlyph(g,"palette",new RectangleF(x-8,y-8,16,16),c);return;}
   using(var p=new Pen(c,1.5f)){if(glyph=="close"){g.DrawLine(p,x-4,y-4,x+4,y+4);g.DrawLine(p,x+4,y-4,x-4,y+4);return;}}
   using(var b=new SolidBrush(c)){if(primary&&w.playing){g.FillRectangle(b,x-5,y-7,4,14);g.FillRectangle(b,x+1,y-7,4,14);}else if(glyph=="previous"){g.FillRectangle(b,x-7,y-7,2,14);g.FillPolygon(b,new[]{new PointF(x+5,y-7),new PointF(x-5,y),new PointF(x+5,y+7)});}else{g.FillPolygon(b,new[]{new PointF(x-5,y-7),new PointF(x+6,y),new PointF(x-5,y+7)});if(glyph=="next")g.FillRectangle(b,x+6,y-7,2,14);}}
   if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(2,2,Width-4,Height-4));
  }
 }
 }
}
