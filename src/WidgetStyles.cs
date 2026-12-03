using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
partial class App {
 sealed partial class MusicWidget {
 static readonly string[] ThemeNames={"Лаванда","Океан","Закат","Изумруд","Графит","Светлая","Windows","Обложка"};
 static readonly string[] EffectNames={"Статичный","Spectrum","Aurora","Pulse","Particles","Liquid","Ambient","Album Colors","Silk","Bloom","Orbit","Minimal"};
 bool LightWidget{get{return style==5||(style==6&&!lastSystemDark);}}
 Color ThemeTop{get{return TopColor(style,album,lastSystemDark);}}
 Color ThemeBottom{get{return BottomColor(style,album,lastSystemDark);}}
 Color Accent{get{return AccentColor(style,album,lastSystemDark);}}
 Color WidgetInk{get{return LightWidget?Color.FromArgb(30,34,48):Color.FromArgb(250,248,255);}}
 Color WidgetMuted{get{return LightWidget?Color.FromArgb(74,76,96):Color.FromArgb(223,216,239);}}
 static Color Mix(Color a,Color b,float t){t=Math.Max(0,Math.Min(1,t));return Color.FromArgb((int)(a.R+(b.R-a.R)*t),(int)(a.G+(b.G-a.G)*t),(int)(a.B+(b.B-a.B)*t));}
 static readonly Color[] Tops={Color.FromArgb(59,38,92),Color.FromArgb(18,55,83),Color.FromArgb(91,44,65),Color.FromArgb(23,66,59),Color.FromArgb(45,48,59),Color.FromArgb(250,246,255)};
 static readonly Color[] Bottoms={Color.FromArgb(22,18,35),Color.FromArgb(11,25,42),Color.FromArgb(35,19,32),Color.FromArgb(12,31,29),Color.FromArgb(17,19,25),Color.FromArgb(226,218,247)};
 static readonly Color[] Accents={Color.FromArgb(205,158,255),Color.FromArgb(114,205,234),Color.FromArgb(255,163,167),Color.FromArgb(115,224,182),Color.FromArgb(207,214,228),Color.FromArgb(110,62,171)};
 static Color TopColor(int s,Color a,bool d){return s<6?Tops[s]:s==6?(d?Color.FromArgb(37,39,48):Color.FromArgb(246,247,251)):Mix(a,Color.FromArgb(23,18,34),.56f);}
 static Color BottomColor(int s,Color a,bool d){return s<6?Bottoms[s]:s==6?(d?Color.FromArgb(19,21,28):Color.FromArgb(224,229,240)):Mix(a,Color.FromArgb(15,13,22),.86f);}
 static Color AccentColor(int s,Color a,bool d){return s<6?Accents[s]:s==6?(d?Color.FromArgb(158,183,240):Color.FromArgb(67,94,161)):Mix(a,Color.White,.38f);}
 static Color AlbumColor(Image img){
  using(var b=new Bitmap(img,24,24)){double r=0,g=0,bl=0,total=0;
   for(int y=0;y<24;y++)for(int x=0;x<24;x++){Color c=b.GetPixel(x,y);double sat=c.GetSaturation(),v=c.GetBrightness();if(v<.08||v>.95)continue;double w=.15+sat*sat*3;r+=c.R*w;g+=c.G*w;bl+=c.B*w;total+=w;}
   return total>0?Color.FromArgb((int)(r/total),(int)(g/total),(int)(bl/total)):Color.FromArgb(146,105,217);
  }
 }
 static void Glow(Graphics g,float x,float y,float rx,float ry,Color color,int alpha){
  if(alpha<1||rx<1||ry<1)return;using(var p=new GraphicsPath()){p.AddEllipse(x-rx,y-ry,rx*2,ry*2);using(var b=new PathGradientBrush(p)){b.CenterColor=Color.FromArgb(Math.Min(255,alpha),color);b.SurroundColors=new[]{Color.FromArgb(0,color)};g.FillPath(b,p);}}
 }
 static void DrawBackdrop(Graphics g,Size size,int style,int effect,float level,float hit,float[] bands,double phase,int intensity,Color album,bool sysDark,float beatAge=.26f,GpuBackdrop gpu=null){
  int w=size.Width,h=size.Height;if(w<1||h<1)return;bool light=style==5||(style==6&&!sysDark);
  Color top=TopColor(style,album,sysDark),bottom=BottomColor(style,album,sysDark),accent=AccentColor(style,album,sysDark);
  if(effect==7){top=Mix(album,Color.FromArgb(23,17,32),.58f);bottom=Mix(album,Color.FromArgb(13,11,20),.86f);accent=Mix(album,Color.White,.4f);if(light){top=Mix(album,Color.White,.78f);bottom=Mix(album,Color.White,.92f);accent=Mix(album,Color.FromArgb(40,25,60),.35f);}}
  g.SmoothingMode=SmoothingMode.AntiAlias;var rect=new Rectangle(0,0,w,h);
  if(effect==0){using(var b=new LinearGradientBrush(rect,top,bottom,37f))g.FillRectangle(b,rect);return;}
  float amp=Math.Min(1,Math.Max(0,level*1.35f+hit*.55f))*intensity/100f;
  Color secondary=Mix(accent,style==1?Color.FromArgb(98,130,255):Color.FromArgb(237,134,190),.44f);
  if(gpu!=null)gpu.Paint(g,size,top,bottom,accent,secondary,light,effect,level,hit,bands,phase,intensity,beatAge);else PaintFluidField(g,size,top,bottom,accent,secondary,light,effect,level,hit,bands,phase,intensity,beatAge);
  if(effect==1){
   for(int i=0;i<24;i++){float v=Band(bands,i);float cell=w/24f,hh=Math.Max(1,v*.87f*h*intensity/100f);if(v<.008f)continue;using(var path=Round(new RectangleF(i*cell+cell*.18f,h-hh,cell*.64f,hh),Math.Min(cell*.32f,hh*.5f)))using(var b=new LinearGradientBrush(new RectangleF(i*cell,h-hh,cell,hh),Color.FromArgb((int)((light?100:170)*v),accent),Color.FromArgb(0,accent),90f))g.FillPath(b,path);}
  }else if(effect==4){
   for(int i=0;i<28;i++){float x=(float)((i*.618033+phase*.025*(1+i%3))%1)*w,y=(float)((i*.381966+phase*.013*(1+i%2))%1)*h;float b=Band(bands,i%24);float r=.75f+(b+hit)*2.5f*intensity/100f;int a=(int)(Sat(b+hit)*amp*190);if(a<2)continue;using(var halo=new SolidBrush(Color.FromArgb(a/5,i%3==0?secondary:accent)))g.FillEllipse(halo,x-r*2,y-r*2,r*4,r*4);using(var core=new SolidBrush(Color.FromArgb(a,i%3==0?secondary:accent)))g.FillEllipse(core,x-r,y-r,r*2,r*2);}
  }
 }
 void SaveAppearance(){
  app.SaveExtra("MusicWidgetTheme",style.ToString());app.SaveExtra("MusicWidgetEffect",effect.ToString());app.SaveExtra("MusicWidgetSize",sizePreset.ToString());app.SaveExtra("MusicWidgetIntensity",intensity.ToString());app.SaveExtra("MusicWidgetOpacity",opacityPercent.ToString());app.SaveExtra("MusicWidgetPinned",TopMost?"1":"0");app.SaveExtra("WidgetAutoHideHeader",autoHideHeader?"1":"0");app.SaveExtra("MusicWidgetDelay",delayMs.ToString());
 }
 void ShowStyleMenu(){
  if(settingsOpen)return;settingsOpen=true;
  try{using(var f=new Gallery(this)){f.ShowDialog(this);}}finally{settingsOpen=false;ActiveControl=play;RevealHeader();SaveAppearance();}
 }
 sealed class Gallery:Form {
  readonly MusicWidget w;readonly Tile[] themes=new Tile[8],effects=new Tile[12];readonly Label intensityLabel,opacityLabel;readonly Button[] sizes=new Button[3];readonly Button pin;
  Label LabelAt(string text,int x,int y,int width,int h,float font,bool bold=false){var l=new Label{Text=text,Bounds=new Rectangle(x,y,width,h),Font=new Font(bold?"Segoe UI Semibold":"Segoe UI",font),BackColor=Color.Transparent,ForeColor=bold?Color.White:Color.FromArgb(205,196,225)};Controls.Add(l);return l;}
  Button Action(string text,int x,int y,int width,int h,Action click){var b=new GalleryAction{Text=text,Bounds=new Rectangle(x,y,width,h),FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(42,35,57),ForeColor=Color.White,Font=new Font("Segoe UI",10),Cursor=Cursors.Hand};b.FlatAppearance.BorderSize=0;b.FlatAppearance.MouseOverBackColor=Color.FromArgb(72,52,101);b.Click+=(s,e)=>click();Controls.Add(b);return b;}
  public Gallery(MusicWidget owner){
   w=owner;Text="Оформление Alice Music";ClientSize=new Size(650,660);StartPosition=FormStartPosition.Manual;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;ShowInTaskbar=false;TopMost=w.TopMost;BackColor=Color.FromArgb(27,22,39);DoubleBuffered=true;AutoScaleMode=AutoScaleMode.Dpi;Font=new Font("Segoe UI",10);
   LabelAt("Ваш звук, ваш стиль",23,16,600,34,21,true);
   LabelAt("Выберите оформление и музыкальный эффект",24,55,602,23,10);
   LabelAt("Цветовая тема",24,89,602,22,11,true);
   for(int i=0;i<8;i++){int n=i;themes[i]=new Tile(w,i,true){Bounds=new Rectangle(24+i%4*151,117+i/4*45,142,38)};themes[i].Click+=(s,e)=>{w.style=n;Changed();};Controls.Add(themes[i]);}
   LabelAt("Эффект на весь фон",24,216,602,23,11,true);
   for(int i=0;i<12;i++){int n=i;effects[i]=new Tile(w,i,false){Bounds=new Rectangle(24+i%4*151,242+i/4*60,142,53)};effects[i].Click+=(s,e)=>{w.effect=n;if(n==0){w.StopSignal();w.level=w.hit=0;}Changed();};Controls.Add(effects[i]);}
   intensityLabel=LabelAt("Интенсивность",24,430,290,24,10);opacityLabel=LabelAt("Прозрачность",330,430,290,24,10);
   var a=new SmoothSlider{Bounds=new Rectangle(24,456,290,25),Value=w.intensity,AccessibleName="Интенсивность"};var b=new SmoothSlider{Bounds=new Rectangle(330,456,290,25),Value=w.opacityPercent,AccessibleName="Прозрачность"};
   a.Scroll+=(s,e)=>{w.intensity=Math.Max(10,a.Value);a.Value=w.intensity;Changed();};b.Scroll+=(s,e)=>{w.opacityPercent=Math.Max(65,b.Value);b.Value=w.opacityPercent;w.Opacity=w.opacityPercent/100.0;w.ApplyWidgetCorners();Changed();};Controls.AddRange(new Control[]{a,b});
   string[] sizeNames={"Мини","Компактный","Большой"};for(int i=0;i<3;i++){int n=i;sizes[i]=Action(sizeNames[i],24+i*124,493,116,34,()=>{w.sizePreset=n;w.FitWidget();w.Location=ClampMotion(Screen.FromControl(w).WorkingArea,w.Size,w.Location,12);Changed();});}
   pin=Action("Поверх окон",408,493,212,34,()=>{w.TopMost=!w.TopMost;TopMost=w.TopMost;Changed();});
   var hide=Action(w.autoHideHeader?"✓  Скрывать верхнюю панель":"Скрывать верхнюю панель",24,536,596,32,()=>{});hide.Click+=(s,e)=>{w.autoHideHeader=!w.autoHideHeader;hide.Text=w.autoHideHeader?"✓  Скрывать верхнюю панель":"Скрывать верхнюю панель";w.RevealHeader();};var delayLabel=LabelAt("Задержка эффектов: "+w.delayMs+" мс",24,572,285,26,10);var delay=new SmoothSlider{Bounds=new Rectangle(330,572,290,26),Value=w.delayMs/5,AccessibleName="Задержка визуализации"};delay.Scroll+=(s,e)=>{w.delayMs=delay.Value*5;delayLabel.Text="Задержка эффектов: "+w.delayMs+" мс";};Controls.Add(delay);var done=Action("Готово",24,606,596,36,()=>Close());done.BackColor=Color.FromArgb(103,73,157);AcceptButton=done;var work=Screen.FromControl(w).WorkingArea;Location=ClampMotion(work,Size,new Point(work.Left+(work.Width-Width)/2,work.Top+(work.Height-Height)/2),16);Changed();
  }
  protected override void OnShown(EventArgs e){base.OnShown(e);FitDialogToWork(this,Screen.FromControl(this).WorkingArea);} protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);try{int x=1,c=RGB(Color.FromArgb(27,22,39)),t=RGB(Color.White);DwmSetWindowAttribute(Handle,20,ref x,4);DwmSetWindowAttribute(Handle,35,ref c,4);DwmSetWindowAttribute(Handle,36,ref t,4);}catch{}}
  void Changed(){
   w.frameDirty=true;w.Invalidate(true);foreach(var t in themes)if(t!=null)t.Invalidate();foreach(var t in effects)if(t!=null)t.Invalidate();
   intensityLabel.Text="Интенсивность   "+w.intensity+"%";opacityLabel.Text="Прозрачность   "+w.opacityPercent+"%";
   for(int i=0;i<3;i++)sizes[i].BackColor=i==w.sizePreset?Color.FromArgb(80,60,117):Color.FromArgb(42,35,57);
   pin.Text=w.TopMost?"✓  Поверх окон":"Поверх окон";pin.BackColor=w.TopMost?Color.FromArgb(80,60,117):Color.FromArgb(42,35,57);
  }
  sealed class GalleryAction:Button{
   bool hover,down;
   public GalleryAction(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);}
   protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
   protected override void OnMouseLeave(EventArgs e){hover=down=false;Invalidate();base.OnMouseLeave(e);}
   protected override void OnMouseDown(MouseEventArgs e){down=true;Invalidate();base.OnMouseDown(e);}
   protected override void OnMouseUp(MouseEventArgs e){down=false;Invalidate();base.OnMouseUp(e);}
   protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.Clear(Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;using(var p=Round(new RectangleF(1,1,Width-2,Height-2),10))using(var b=new LinearGradientBrush(ClientRectangle,ControlPaint.Light(BackColor,hover?.14f:.05f),down?ControlPaint.Dark(BackColor,.18f):BackColor,90f))g.FillPath(b,p);TextRenderer.DrawText(g,Text,Font,ClientRectangle,ForeColor,TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter|TextFormatFlags.EndEllipsis);if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(5,5,Width-10,Height-10));}
  }
  sealed class Tile:Button{
   readonly MusicWidget w;readonly int index;readonly bool theme;bool hover;Bitmap thumbnail;int cachedStyle=-1,cachedAlbum;bool cachedDark;
   readonly float[] demo={.65f,.82f,.7f,.52f,.45f,.37f,.55f,.49f,.31f,.42f,.29f,.22f,.33f,.21f,.31f,.18f,.15f,.21f,.13f,.19f,.12f,.09f,.07f,.05f};
   public Tile(MusicWidget o,int i,bool t){w=o;index=i;theme=t;Text=t?ThemeNames[i]:EffectNames[i];AccessibleName=Text;Cursor=Cursors.Hand;FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);}
   protected override void Dispose(bool d){if(d&&thumbnail!=null){thumbnail.Dispose();thumbnail=null;}base.Dispose(d);}
   protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
   protected override void OnMouseLeave(EventArgs e){hover=false;Invalidate();base.OnMouseLeave(e);}
   protected override void OnPaint(PaintEventArgs e){
    var g=e.Graphics;g.Clear(Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;bool selected=theme?w.style==index:w.effect==index;
    var state=g.Save();using(var p=Round(new RectangleF(1,1,Width-2,Height-2),9)){g.SetClip(p);Color albumSnapshot=w.album;int ts=theme?index:w.style,ac=albumSnapshot.ToArgb();if(thumbnail==null||thumbnail.Size!=Size||cachedStyle!=ts||cachedAlbum!=ac||cachedDark!=w.lastSystemDark){if(thumbnail!=null)thumbnail.Dispose();thumbnail=new Bitmap(Math.Max(1,Width),Math.Max(1,Height));using(var cg=Graphics.FromImage(thumbnail))DrawBackdrop(cg,Size,ts,theme?0:index,.78f,.36f,demo,1.3,100,w.album,w.lastSystemDark);cachedStyle=ts;cachedAlbum=ac;cachedDark=w.lastSystemDark;}g.DrawImageUnscaled(thumbnail,0,0);if(!theme)using(var b=new SolidBrush(Color.FromArgb(128,18,13,28)))g.FillRectangle(b,0,Height-23,Width,23);}
    g.Restore(state);using(var p=Round(new RectangleF(1,1,Width-2,Height-2),9))using(var pen=new Pen(selected?Color.FromArgb(177,149,222):hover?Color.FromArgb(143,115,187):Color.FromArgb(65,67,58,87),selected?2:1))g.DrawPath(pen,p);
    bool light=theme&&(index==5||(index==6&&!w.lastSystemDark));using(var f=new Font("Segoe UI",9,selected?FontStyle.Bold:FontStyle.Regular))TextRenderer.DrawText(g,Text,f,new Rectangle(7,theme?0:Height-23,Width-14,theme?Height:23),light?Color.FromArgb(38,33,52):Color.White,TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter|TextFormatFlags.EndEllipsis);
   }
  }
 }
 }
}
