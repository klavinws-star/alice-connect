using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Threading.Tasks;
[assembly: System.Reflection.AssemblyVersion("2.0.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("2.0.0.0")]
partial class App:Form {
 static bool previewRendering=false,explicitWindow=false,explicitWidget=false; protected override bool ShowWithoutActivation{get{return previewRendering;}}
 static string Base=AppDomain.CurrentDomain.BaseDirectory;
 static string Audio=Path.Combine(Base,"tools","btaudio.exe");
 static Color Bg=Color.FromArgb(248,246,252), Card=Color.FromArgb(234,228,246), Purple=Color.FromArgb(113,81,191), Muted=Color.FromArgb(111,102,128), Ink=Color.FromArgb(48,38,66);
 static void PaintBackdrop(Graphics g,Control owner,Point offset){var app=owner as App;if(app!=null&&app.HasWideScene){app.PaintWideScene(g,offset);return;}
 var r=owner.ClientRectangle;if(r.Width<1||r.Height<1){g.Clear(Bg);return;}
 var rect=new Rectangle(-offset.X,-offset.Y,r.Width,r.Height);
 Color a=dark?Color.FromArgb(25,21,35):Color.FromArgb(251,249,253);
 Color b=dark?Color.FromArgb(51,37,69):Color.FromArgb(235,222,250);
 using(var brush=new System.Drawing.Drawing2D.LinearGradientBrush(rect,a,b,28f)){
  var blend=new System.Drawing.Drawing2D.ColorBlend(3);
  blend.Colors=new Color[]{a,dark?Color.FromArgb(34,28,47):Color.FromArgb(247,241,252),b};blend.Positions=new float[]{0f,.52f,1f};brush.InterpolationColors=blend;
  g.FillRectangle(brush,rect);
 }
 }
 protected override void OnPaintBackground(PaintEventArgs e){PaintBackdrop(e.Graphics,this,Point.Empty);}
 static void PaintControlBackdrop(Graphics g,Control c){if(c.Parent is TrayFlyout)((TrayFlyout)c.Parent).PaintGradient(g,c.Location);else if(c.Parent is MusicWidget)((MusicWidget)c.Parent).PaintBase(g,c.Location,c.ClientRectangle);else if(c.Parent is App||c.Parent is ThemedDialog)PaintBackdrop(g,c.Parent,c.Location);else g.Clear(c.Parent.BackColor);}
 [System.Runtime.InteropServices.DllImport("uxtheme.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)] static extern int SetWindowTheme(IntPtr hwnd,string app,string id);
 static void StyleCombo(ComboBox c){c.BackColor=Surface;c.ForeColor=Ink;try{SetWindowTheme(c.Handle,dark?"DarkMode_CFD":"Explorer",null);}catch{}}
 static bool dark=true;
 static Color Surface, Good, DisabledFill, DisabledInk;
 static void Palette(bool d){dark=d;Bg=d?Color.FromArgb(29,25,40):Color.FromArgb(248,246,252);Card=d?Color.FromArgb(42,35,57):Color.FromArgb(234,228,246);Purple=Accent(d);Muted=d?Color.FromArgb(190,181,206):Color.FromArgb(111,102,128);Ink=d?Color.FromArgb(249,245,255):Color.FromArgb(48,38,66);Surface=d?Color.FromArgb(34,29,47):Color.White;Good=d?Color.FromArgb(118,216,171):Color.FromArgb(47,126,97);DisabledFill=d?Color.FromArgb(53,47,65):Color.FromArgb(230,225,239);DisabledInk=d?Color.FromArgb(157,146,174):Color.FromArgb(151,144,164);}
 static void Chrome(Form f){try{int theme=dark?1:0;DwmSetWindowAttribute(f.Handle,20,ref theme,4);DwmSetWindowAttribute(f.Handle,19,ref theme,4);int caption=RGB(Bg),text=RGB(Ink),border=unchecked((int)0xfffffffe),round=2;DwmSetWindowAttribute(f.Handle,35,ref caption,4);DwmSetWindowAttribute(f.Handle,36,ref text,4);DwmSetWindowAttribute(f.Handle,34,ref border,4);DwmSetWindowAttribute(f.Handle,33,ref round,4);}catch{}}
 static void FitDialogToWork(Form f,Rectangle work){int margin=8,maxW=Math.Max(120,work.Width-2*margin),maxH=Math.Max(120,work.Height-2*margin);if(f.Width>maxW||f.Height>maxH){Size desired=f.ClientSize;int borderW=f.Width-desired.Width,borderH=f.Height-desired.Height;f.AutoScroll=true;f.AutoScrollMinSize=desired;f.ClientSize=new Size(Math.Min(desired.Width,Math.Max(80,maxW-borderW)),Math.Min(desired.Height,Math.Max(80,maxH-borderH)));}f.Location=ClampMotion(work,f.Size,f.Location,margin);}
 class ThemedDialog:Form{protected override bool ShowWithoutActivation{get{return previewRendering;}}public ThemedDialog(){DoubleBuffered=true;AutoScaleMode=AutoScaleMode.Dpi;}protected override void OnShown(EventArgs e){base.OnShown(e);if(FormBorderStyle!=FormBorderStyle.None&&!previewRendering)FitDialogToWork(this,Screen.FromControl(this).WorkingArea);}protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);Chrome(this);}protected override void OnPaintBackground(PaintEventArgs e){PaintBackdrop(e.Graphics,this,Point.Empty);}}
 void ApplyTheme(bool d){Color oldMuted=Muted;Palette(d);BackColor=Bg;ForeColor=Ink;foreach(Control c in Controls){var b=c as Pill;if(b!=null){b.Fill=(b==on||b==off)?Purple:b==settings?Bg:Card;b.Ink=(b==on||b==off)?Color.White:Ink;}else if(c==list){list.Invalidate();}else if(c is Label){c.ForeColor=c.ForeColor==oldMuted?Muted:Ink;}c.Invalidate();}Chrome(this);if(tray!=null&&tray.ContextMenuStrip!=null&&!tray.ContextMenuStrip.IsDisposed){tray.ContextMenuStrip.BackColor=Surface;tray.ContextMenuStrip.ForeColor=Ink;}SyncWideScene();UpdateState();ThemeAux(mini);ThemeAux(mediaWindow);UpdateFlyout();Invalidate(true);}
 DevicePicker list; Label state, hint; Button on,off,scan,settings,repair; bool busy;
 class Device{public string Name,State,Kind;public override string ToString(){return Name;}}
 static List<Device> Parse(string s){var result=new List<Device>();foreach(var line in s.Split('\n')){var m=Regex.Match(line.Trim(),@"^(.+?)\s{2,}(Connected|Disconnected|Unknown)\s+(Audio|Other)$");if(m.Success&&(m.Groups[3].Value=="Audio"||Regex.IsMatch(m.Groups[1].Value,"яндекс|yandex|алиса|alice|станция|station|лайт|light",RegexOptions.IgnoreCase)))result.Add(new Device{Name=m.Groups[1].Value,State=m.Groups[2].Value,Kind=m.Groups[3].Value});}return result;}
 static string Run(string exe,string args,int timeout=20000,Encoding encoding=null){using(var p=new Process()){p.StartInfo=new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=encoding??Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage),StandardErrorEncoding=encoding??Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage)};p.Start();var o=p.StandardOutput.ReadToEndAsync();var e=p.StandardError.ReadToEndAsync();if(!p.WaitForExit(timeout)){try{p.Kill();}catch{}throw new Exception("Превышено время ожидания.");}if(p.ExitCode!=0)throw new Exception("Windows отклонила запрос (код "+p.ExitCode+").");return o.GetAwaiter().GetResult();}}
 Label L(string t,int x,int y,int w,int h,int size,Color c,FontStyle f=FontStyle.Regular){var a=new Label{Text=t,Location=new Point(x,y),Size=new Size(w,h),Font=new Font("Segoe UI",size,f),ForeColor=c,BackColor=Color.Transparent};Controls.Add(a);return a;}
 static System.Drawing.Drawing2D.GraphicsPath Round(RectangleF r,float radius){var p=new System.Drawing.Drawing2D.GraphicsPath();float d=radius*2;p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;}
 class ChoiceButton:CheckBox {
 public ChoiceButton(){slide.Tick+=(s,e)=>{float target=Checked?1f:0f;thumb+=Math.Sign(target-thumb)*Math.Min(.15f,Math.Abs(target-thumb));Invalidate();if(Math.Abs(target-thumb)<.001f)slide.Stop();};AutoSize=false;Cursor=Cursors.Hand;SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);}
 float thumb; readonly System.Windows.Forms.Timer slide=new System.Windows.Forms.Timer{Interval=16}; protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;PaintControlBackdrop(g,this);var r=new RectangleF(Width-48,(Height-24)/2f,46,24);using(var p=Round(r,12))using(var b=new SolidBrush(Checked&&Enabled?Purple:Card))g.FillPath(b,p);using(var b=new SolidBrush(Enabled?Color.White:DisabledInk))g.FillEllipse(b,r.X+4+20*thumb,r.Y+3,18,18);TextRenderer.DrawText(g,Text,Font,new Rectangle(0,0,Width-57,Height),Enabled?App.Ink:Muted,TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak|TextFormatFlags.Left);if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(0,0,Width-1,Height-1));}
 protected override void OnCheckedChanged(EventArgs e){base.OnCheckedChanged(e);if(IsHandleCreated)slide.Start();else thumb=Checked?1f:0f;Invalidate();} protected override void Dispose(bool d){if(d)slide.Dispose();base.Dispose(d);}
 protected override void OnEnabledChanged(EventArgs e){base.OnEnabledChanged(e);Invalidate();}
 }
 class DevicePicker:Control{
 public readonly List<Device> Items=new List<Device>();
 int selected=-1; public string Glyph="bluetooth";
 public event EventHandler SelectedIndexChanged;
 public int SelectedIndex{get{return selected;}set{int n=value>=0&&value<Items.Count?value:-1;if(selected==n)return;selected=n;Invalidate();if(SelectedIndexChanged!=null)SelectedIndexChanged(this,EventArgs.Empty);}}
 public object SelectedItem{get{return selected>=0&&selected<Items.Count?Items[selected]:null;}set{SelectedIndex=Items.IndexOf(value as Device);}}
 public DevicePicker(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.Selectable,true);TabStop=true;Cursor=Cursors.Hand;AccessibleName="Выбранное Bluetooth-устройство";AccessibleRole=AccessibleRole.ComboBox;}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;PaintControlBackdrop(g,this);using(var p=Round(new RectangleF(1,1,Width-2,Height-2),12)){using(var b=new SolidBrush(Enabled?Surface:DisabledFill))g.FillPath(b,p);using(var pen=new Pen(Focused?Purple:dark?Color.FromArgb(57,49,72):Color.FromArgb(217,207,235),1))g.DrawPath(pen,p);}
 var d=SelectedItem as Device;var owner=FindForm() as App;string t=d==null?(owner==null?"Выберите устройство":owner.T("Выберите устройство","Select device")):d.Name;TextRenderer.DrawText(g,t,Font,new Rectangle(40,0,Width-77,Height),Enabled?App.Ink:DisabledInk,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);DrawGlyph(g,Glyph,new RectangleF(13,(Height-20)/2f,20,20),Muted);DrawGlyph(g,"chevron",new RectangleF(Width-29,(Height-16)/2f,16,16),Muted);}
 ContextMenuStrip pickerMenu; protected override void Dispose(bool disposing){if(disposing&&pickerMenu!=null){pickerMenu.Dispose();pickerMenu=null;}base.Dispose(disposing);} void OpenMenu(){if(!Enabled||Items.Count==0||IsDisposed)return;if(pickerMenu!=null&&pickerMenu.Visible)return;if(pickerMenu!=null){pickerMenu.Dispose();pickerMenu=null;}var m=new ContextMenuStrip{BackColor=Surface,ForeColor=App.Ink,ShowImageMargin=false,Font=new Font("Segoe UI",10),Renderer=new ToolStripProfessionalRenderer(new MenuPalette()),MinimumSize=new Size(Width,0)};for(int i=0;i<Items.Count;i++){int index=i;var item=new ToolStripMenuItem(Items[i].Name){ForeColor=App.Ink,Checked=i==SelectedIndex};item.Click+=(s,e)=>SelectedIndex=index;m.Items.Add(item);}pickerMenu=m;m.Show(this,new Point(0,Height+3));}
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);Focus();if(e.Button==MouseButtons.Left)OpenMenu();}
 protected override bool IsInputKey(Keys k){return k==Keys.Up||k==Keys.Down||base.IsInputKey(k);}
 protected override void OnKeyDown(KeyEventArgs e){base.OnKeyDown(e);if(e.KeyCode==Keys.Enter||e.KeyCode==Keys.Space){OpenMenu();e.Handled=true;}else if(e.KeyCode==Keys.Up||e.KeyCode==Keys.Down){if(Items.Count>0)SelectedIndex=Math.Max(0,Math.Min(Items.Count-1,selected+(e.KeyCode==Keys.Down?1:-1)));e.Handled=true;}}
 protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
 protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
 protected override void OnEnabledChanged(EventArgs e){base.OnEnabledChanged(e);Invalidate();}
 }
 class MenuPalette:ProfessionalColorTable{
 public override Color ToolStripDropDownBackground{get{return Surface;}}
 public override Color MenuBorder{get{return Card;}}
 public override Color MenuItemSelected{get{return Card;}}
 public override Color MenuItemBorder{get{return Purple;}}
 public override Color ImageMarginGradientBegin{get{return Surface;}}
 public override Color ImageMarginGradientMiddle{get{return Surface;}}
 public override Color ImageMarginGradientEnd{get{return Surface;}}
 }
 static void DrawGlyph(Graphics g,string type,RectangleF r,Color color){
 var saved=g.Save();g.TranslateTransform(r.X,r.Y);g.ScaleTransform(r.Width/24f,r.Height/24f);g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
 using(var p=new Pen(color,1.6f)){p.StartCap=p.EndCap=System.Drawing.Drawing2D.LineCap.Round;p.LineJoin=System.Drawing.Drawing2D.LineJoin.Round;
 if(type=="chevron"){g.DrawLines(p,new PointF[]{new PointF(5,9),new PointF(12,16),new PointF(19,9)});}
 else if(type=="bluetooth"){g.DrawLines(p,new PointF[]{new PointF(5,6),new PointF(19,18),new PointF(12,23),new PointF(12,1),new PointF(19,6),new PointF(5,18)});}
 else if(type=="refresh"){g.DrawArc(p,3,3,18,18,35,142);g.DrawArc(p,3,3,18,18,215,142);g.DrawLines(p,new PointF[]{new PointF(21,3),new PointF(21,9),new PointF(15,9)});g.DrawLines(p,new PointF[]{new PointF(3,21),new PointF(3,15),new PointF(9,15)});}
 else if(type=="gear"){g.DrawEllipse(p,8.5f,8.5f,7,7);var pts=new PointF[32];for(int i=0;i<32;i++){double a=i*Math.PI/16;float radius=(i%4==0||i%4==3)?8.1f:10.3f;pts[i]=new PointF(12+radius*(float)Math.Cos(a),12+radius*(float)Math.Sin(a));}g.DrawPolygon(p,pts);}
 else if(type=="grid"){for(int i=0;i<2;i++)for(int j=0;j<2;j++)using(var tile=Round(new RectangleF(3+i*10,3+j*10,8,8),2))g.DrawPath(p,tile);}
 else if(type=="screen"){g.DrawRectangle(p,2,3,20,14);g.DrawLine(p,12,17,12,21);g.DrawLine(p,7,21,17,21);}
 else if(type=="music"){g.DrawEllipse(p,3,15,7,5);g.DrawEllipse(p,15,12,7,5);g.DrawLine(p,10,17,10,5);g.DrawLine(p,22,14,22,2);g.DrawLine(p,10,5,22,2);}
 else if(type=="clock"){g.DrawEllipse(p,2,2,20,20);g.DrawLine(p,12,6,12,12);g.DrawLine(p,12,12,16,15);}
 else if(type=="sound"){g.DrawLines(p,new PointF[]{new PointF(3,9),new PointF(7,9),new PointF(12,4),new PointF(12,20),new PointF(7,15),new PointF(3,15),new PointF(3,9)});g.DrawArc(p,9,6,10,12,-65,130);g.DrawArc(p,8,2,16,20,-65,130);}
 else if(type=="palette"){g.DrawEllipse(p,2,3,20,18);g.DrawEllipse(p,6,7,2,2);g.DrawEllipse(p,11,6,2,2);g.DrawEllipse(p,16,8,2,2);g.DrawEllipse(p,7,13,2,2);}
 else if(type=="info"){g.DrawEllipse(p,2,2,20,20);g.DrawLine(p,12,10,12,17);g.DrawLine(p,12,6,12,7);}
 else if(type=="download"){g.DrawLine(p,12,2,12,15);g.DrawLines(p,new PointF[]{new PointF(7,10),new PointF(12,15),new PointF(17,10)});g.DrawLines(p,new PointF[]{new PointF(3,15),new PointF(3,21),new PointF(21,21),new PointF(21,15)});}
 else if(type=="link"||type=="unlink"){var s=g.Save();g.TranslateTransform(12,12);g.RotateTransform(-45);g.DrawArc(p,-10,-4,12,8,45,270);g.DrawArc(p,-2,-4,12,8,225,270);g.DrawLine(p,-4,0,4,0);g.Restore(s);if(type=="unlink")g.DrawLine(p,4,3,20,21);}
 }
 g.Restore(saved);
 }
 class Pill:Button {
 public Color Fill,Ink; public string Glyph=""; bool over,down; float hoverAmount; readonly System.Windows.Forms.Timer hoverTimer=new System.Windows.Forms.Timer{Interval=16};
 public Pill(){hoverTimer.Tick+=(s,e)=>{float target=over?1f:0f;hoverAmount+=Math.Sign(target-hoverAmount)*Math.Min(.14f,Math.Abs(target-hoverAmount));Invalidate();if(Math.Abs(target-hoverAmount)<.001f)hoverTimer.Stop();};FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);}
 protected override void OnMouseEnter(EventArgs e){over=true;hoverTimer.Start();Invalidate();base.OnMouseEnter(e);}
 protected override void OnMouseLeave(EventArgs e){over=false;down=false;hoverTimer.Start();Invalidate();base.OnMouseLeave(e);}
 protected override void Dispose(bool d){if(d)hoverTimer.Dispose();base.Dispose(d);} protected override void OnMouseDown(MouseEventArgs e){down=true;Invalidate();base.OnMouseDown(e);}
 protected override void OnMouseUp(MouseEventArgs e){down=false;Invalidate();base.OnMouseUp(e);}
 protected override void OnEnabledChanged(EventArgs e){Invalidate();base.OnEnabledChanged(e);}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;PaintControlBackdrop(g,this);
 bool main=Fill==Purple;Color top=Enabled?(main?(accentName=="violet"?(dark?Color.FromArgb(158,105,219):Color.FromArgb(140,106,221)):ControlPaint.Light(Purple,.25f)):(dark?ControlPaint.Light(Fill,.025f):ControlPaint.Light(Fill,.06f))):DisabledFill;
 Color bottom=Enabled?(main?(accentName=="violet"?(dark?Color.FromArgb(108,70,169):Color.FromArgb(111,78,190)):Purple):(dark?ControlPaint.Dark(Fill,.015f):Fill)):DisabledFill;
 if(hoverAmount>0&&Enabled){top=ControlPaint.Light(top,.10f*hoverAmount);bottom=ControlPaint.Light(bottom,.07f*hoverAmount);}if(down&&Enabled){top=ControlPaint.Dark(top,.08f);bottom=ControlPaint.Dark(bottom,.08f);}
 using(var path=Round(new RectangleF(1,1,Width-2,Height-2),Math.Min(13f,(Height-2)/2f)))using(var b=new System.Drawing.Drawing2D.LinearGradientBrush(ClientRectangle,top,bottom,90f)){g.FillPath(b,path);using(var p=new Pen(main&&Enabled?(ControlPaint.Light(Purple,.30f)):(dark?Color.FromArgb(65,53,85):Color.FromArgb(214,204,233)),1))g.DrawPath(p,path);}
 Color ink=Enabled?(main?Color.White:Ink):DisabledInk;Color iconInk=Enabled&&!main&&dark?Color.FromArgb(225,193,255):ink;
 if(Glyph=="gear"&&Text=="⚙"){DrawGlyph(g,Glyph,new RectangleF((Width-25)/2f,(Height-25)/2f,25,25),iconInk);}
 else if(Glyph!=""){int gs=Height>=48?22:18;int gap=10;int tw=TextRenderer.MeasureText(g,Text,Font).Width;int total=Math.Min(Width-12,tw+gs+gap);int x=(Width-total)/2;DrawGlyph(g,Glyph,new RectangleF(x,(Height-gs)/2f,gs,gs),iconInk);TextRenderer.DrawText(g,Text,Font,new Rectangle(x+gs+gap,0,Math.Max(1,Width-x-gs-gap-6),Height),ink,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);}
 else TextRenderer.DrawText(g,Text,Font,ClientRectangle,ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
 if(Focused&&ShowFocusCues){using(var p=Round(new RectangleF(3,3,Width-6,Height-6),Math.Min(10f,(Height-6)/2f)))using(var pen=new Pen(dark?Color.White:Purple,1))g.DrawPath(pen,p);}}
 }
 class SpeakerArt:Control {
 public bool Connected; bool activity; double phase; readonly System.Windows.Forms.Timer pulse=new System.Windows.Forms.Timer{Interval=33}; public bool Busy{get{return activity;}set{if(activity==value)return;activity=value;phase=0;if(value&&Visible)pulse.Start();else pulse.Stop();Invalidate();}}
 readonly Image picture,scene; Bitmap blend;
 public static Image Load(string name){using(var stream=System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream(name))using(var im=Image.FromStream(stream))return new Bitmap(im);}
 public SpeakerArt(){pulse.Tick+=(s,e)=>{if(!activity||!Visible){pulse.Stop();return;}phase+=.10;Invalidate();};SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);picture=Load("speaker.png");scene=Load("scene.png");}
 protected override void Dispose(bool disposing){if(disposing){pulse.Dispose();picture.Dispose();scene.Dispose();if(blend!=null)blend.Dispose();}base.Dispose(disposing);}
 protected override void OnResize(EventArgs e){if(blend!=null){blend.Dispose();blend=null;}base.OnResize(e);}
 void BuildBlend(){if(blend!=null||Width<1||Height<1)return;blend=new Bitmap(Width,Height,System.Drawing.Imaging.PixelFormat.Format32bppArgb);using(var g=Graphics.FromImage(blend)){g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;float scale=Math.Max(Width/(float)scene.Width,Height/(float)scene.Height);float sw=Width/scale,sh=Height/scale;g.DrawImage(scene,new Rectangle(0,0,Width,Height),(scene.Width-sw)/2,(scene.Height-sh)/2,sw,sh,GraphicsUnit.Pixel);}
 int fade=Math.Min(Width,Math.Max(1,(int)(Width*.23f)));for(int y=0;y<Height;y++)for(int x=0;x<fade;x++){var c=blend.GetPixel(x,y);double v=x/(double)fade;v=v*v*(3-2*v);blend.SetPixel(x,y,Color.FromArgb((int)(255*v),c.R,c.G,c.B));}}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;PaintControlBackdrop(g,this);
 if(dark){BuildBlend();if(blend!=null){using(var path=Round(new RectangleF(0,0,Width,Height),20)){g.SetClip(path);g.DrawImageUnscaled(blend,0,0);if(activity){float radius=23+4*(float)Math.Sin(phase);int alpha=(int)(12+8*(1+Math.Sin(phase)));using(var b=new SolidBrush(Color.FromArgb(alpha,204,154,255)))g.FillEllipse(b,Width*.5f-radius,Height*.54f-radius,2*radius,2*radius);}g.ResetClip();}}return;}
 float s=Math.Min(Width/(float)picture.Width,Height/(float)picture.Height);float w=picture.Width*s,h=picture.Height*s;g.DrawImage(picture,(Width-w)/2,(Height-h)/2,w,h);}
 }
 class Mark:Control{
 readonly Image mark;
 public Mark(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);mark=SpeakerArt.Load("brand.png");}
 protected override void Dispose(bool d){if(d)mark.Dispose();base.Dispose(d);}
 protected override void OnPaint(PaintEventArgs e){PaintControlBackdrop(e.Graphics,this);e.Graphics.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;e.Graphics.DrawImage(mark,ClientRectangle);}
 }
 [System.Runtime.InteropServices.DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
 static int RGB(Color c){return c.R|(c.G<<8)|(c.B<<16);}
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);Chrome(this);} const string PrefKey=@"Software\AliceConnect";
 const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
 string mode="window", savedDevice=""; bool startup=false, autoConnect=false, allowExit=false, fromStartup=false;
 NotifyIcon tray; Button preferences; System.Windows.Forms.Timer activationTimer; static System.Threading.EventWaitHandle activation;
 static string ReadPref(string name,string fallback){using(var k=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(PrefKey)){return k==null?fallback:Convert.ToString(k.GetValue(name,fallback));}}
 void LoadPrefs(){Palette(ReadPref("Theme","dark")!="light");mode=ReadPref("Mode","window");if(mode!="tray"&&mode!="silent")mode="window";savedDevice=ReadPref("Device","");autoConnect=ReadPref("AutoConnect","0")=="1";using(var k=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey)){startup=k!=null&&k.GetValue("AliceConnect")!=null;}}
 void StorePrefs(string m,bool start,bool ac,string device){using(var k=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey)){if(start)k.SetValue("AliceConnect","\""+Application.ExecutablePath+"\" --startup");else k.DeleteValue("AliceConnect",false);}using(var k=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(PrefKey)){k.SetValue("Mode",m);k.SetValue("AutoConnect",ac?"1":"0");k.SetValue("Device",device);}mode=m;startup=start;autoConnect=ac;savedDevice=device;}
 async void OpenWindow(){HideFlyout();WindowState=FormWindowState.Normal;LayoutExtras();ShowWindowMotion();if(!busy)await RefreshList();}
 void HideToTray(){HideFlyout();tray.Visible=true;HideWindowMotion();}
 void InitTray(){tray=new NotifyIcon{Icon=Icon,Text="Alice Connect",Visible=false};var menu=new ContextMenuStrip{Renderer=new ToolStripProfessionalRenderer(new MenuPalette()),BackColor=Surface,ForeColor=Ink,ShowImageMargin=false};trayConnect=new ToolStripMenuItem(T("Подключить","Connect"));trayDisconnect=new ToolStripMenuItem(T("Отключить","Disconnect"));trayRefresh=new ToolStripMenuItem(T("Обновить","Refresh"));trayConnect.Click+=async(s,e)=>await Change(true);trayDisconnect.Click+=async(s,e)=>await Change(false);trayRefresh.Click+=async(s,e)=>await RefreshList();menu.Items.AddRange(new ToolStripItem[]{trayConnect,trayDisconnect,trayRefresh,new ToolStripSeparator()});menu.Items.Add("Открыть Alice Connect",null,(s,e)=>OpenWindow());menu.Items.Add("Настройки",null,(s,e)=>{Opacity=1;ShowInTaskbar=true;Show();WindowState=FormWindowState.Normal;Activate();ShowPrefs();});menu.Items.Add("Выход",null,(s,e)=>{if(busy)return;allowExit=true;Close();});tray.ContextMenuStrip=menu;InitFlyout();tray.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left&&!dialogOpen)ToggleFlyout();else if(e.Button==MouseButtons.Right)HideFlyout();};Resize+=(s,e)=>{if(mode=="tray"&&WindowState==FormWindowState.Minimized)HideToTray();};FormClosing+=(s,e)=>{if(busy&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;return;}if(!allowExit&&mode=="tray"&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;HideToTray();}else tray.Visible=false;};FormClosed+=(s,e)=>{activationTimer.Stop();activationTimer.Dispose();tray.Dispose();};activationTimer=new System.Windows.Forms.Timer{Interval=300};activationTimer.Tick+=(s,e)=>{if(activation.WaitOne(0)){if(mode!="tray"&&!startupSequence&&!dialogOpen&&!busy){fromStartup=false;OpenWindow();}}};activationTimer.Start();}
 void MakeShortcut(){using(var dlg=new SaveFileDialog{Title=T("Куда сохранить ярлык Alice Connect?","Where should the Alice Connect shortcut be saved?"),Filter=T("Ярлык Windows (*.lnk)|*.lnk","Windows shortcut (*.lnk)|*.lnk"),FileName="Alice Connect.lnk",DefaultExt="lnk",AddExtension=true,InitialDirectory=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)}){if(dlg.ShowDialog(this)!=DialogResult.OK)return;object shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));try{object link=shell.GetType().InvokeMember("CreateShortcut",System.Reflection.BindingFlags.InvokeMethod,null,shell,new object[]{dlg.FileName});try{var t=link.GetType();t.InvokeMember("TargetPath",System.Reflection.BindingFlags.SetProperty,null,link,new object[]{Application.ExecutablePath});t.InvokeMember("WorkingDirectory",System.Reflection.BindingFlags.SetProperty,null,link,new object[]{Base});t.InvokeMember("Save",System.Reflection.BindingFlags.InvokeMethod,null,link,null);}finally{System.Runtime.InteropServices.Marshal.FinalReleaseComObject(link);}}finally{System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell);}}}
 async void ShowPrefs(){if(busy||dialogOpen)return;dialogOpen=true;try{using(var f=new ThemedDialog{Text=T("Настройки Alice Connect","Alice Connect settings"),ClientSize=new Size(740,520),AutoScaleMode=AutoScaleMode.Dpi,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=Bg,ForeColor=Ink,Font=new Font("Segoe UI",10)}){
 var title=new Label{Text=T("Под ваш ритм","Make it yours"),Location=new Point(24,18),Size=new Size(690,38),Font=new Font("Segoe UI Semibold",20)};
 var desc=new Label{Text=T("ЗАПУСК И ВНЕШНИЙ ВИД","STARTUP AND APPEARANCE"),Location=new Point(26,67),Size=new Size(334,23),ForeColor=Muted,Font=new Font("Segoe UI",9,FontStyle.Bold)};
 var right=new Label{Text=T("ПОДКЛЮЧЕНИЕ И УВЕДОМЛЕНИЯ","CONNECTION AND NOTIFICATIONS"),Location=new Point(382,67),Size=new Size(332,23),ForeColor=Muted,Font=new Font("Segoe UI",9,FontStyle.Bold)};
 var w=new RadioButton{Text=T("Обычное окно","Window"),Location=new Point(26,95),Size=new Size(330,27),Checked=mode=="window"};
 var t=new RadioButton{Text=T("Системный трей","System tray"),Location=new Point(26,125),Size=new Size(330,27),Checked=mode=="tray"};
 var n=new RadioButton{Text=T("Скрытый запуск (одно подключение)","Silent startup (one connection)"),Location=new Point(26,155),Size=new Size(330,30),Checked=mode=="silent"};
 var a=new ChoiceButton{Text=T("Автозапуск Windows","Start with Windows"),Location=new Point(26,195),Size=new Size(330,34),Checked=startup};
 var c=new ChoiceButton{Text=T("Подключать при входе в Windows","Connect at sign-in"),Location=new Point(382,96),Size=new Size(332,42),Checked=startup&&autoConnect,Enabled=startup};
 var r=new ChoiceButton{Text=T("Восстанавливать потерянную связь","Reconnect after connection loss"),Location=new Point(382,149),Size=new Size(332,42),Checked=autoRecover};
 var o=new ChoiceButton{Text=T("Выбирать колонку для вывода звука","Set speaker as audio output"),Location=new Point(382,202),Size=new Size(332,42),Checked=autoOutput};
 var v=new ChoiceButton{Text=T("Уведомления в трее","Tray notifications"),Location=new Point(382,255),Size=new Size(332,42),Checked=notify};
 a.CheckedChanged+=(s,e)=>{c.Enabled=a.Checked;if(!a.Checked)c.Checked=false;};n.CheckedChanged+=(s,e)=>{r.Enabled=!n.Checked;if(n.Checked)r.Checked=false;};r.Enabled=!n.Checked;if(n.Checked)r.Checked=false;
 var themeLabel=new Label{Text=T("Тема","Theme"),Location=new Point(26,240),Size=new Size(330,22),ForeColor=Muted};
 var theme=new DevicePicker{Location=new Point(26,264),Size=new Size(330,37),Font=new Font("Segoe UI",10),Glyph="chevron",AccessibleName=T("Тема приложения","App theme")};
 theme.Items.AddRange(new Device[]{new Device{Name=T("Светлая","Light")},new Device{Name=T("Тёмная","Dark")},new Device{Name=T("Как в Windows","Follow Windows")}});theme.SelectedIndex=systemTheme?2:dark?1:0;
 var langLabel=new Label{Text=T("Язык / Language","Language / Язык"),Location=new Point(26,313),Size=new Size(330,22),ForeColor=Muted};
 var lang=new DevicePicker{Location=new Point(26,337),Size=new Size(330,37),Font=new Font("Segoe UI",10),Glyph="chevron",AccessibleName="Language"};lang.Items.AddRange(new Device[]{new Device{Name="Русский"},new Device{Name="English"}});lang.SelectedIndex=english?1:0;
 var widgetStart=new ChoiceButton{Text=T("Виджет при запуске","Widget at startup"),Location=new Point(26,390),Size=new Size(330,34),Checked=ReadPref("WidgetOnStart","0")=="1"};var outsideHide=new ChoiceButton{Text=T("Скрывать трей вне панели","Hide tray on outside click"),Location=new Point(382,310),Size=new Size(332,42),Checked=ReadPref("TrayAutoHide","0")=="1"}; var link=new Pill{Text=T("Создать ярлык","Create shortcut"),Location=new Point(382,388),Size=new Size(332,32),Fill=Card,Ink=Ink,Font=new Font("Segoe UI",10)};link.Click+=(s,e)=>{try{MakeShortcut();}catch(Exception ex){Alert(ex.Message,"Alice Connect");}};
 var save=new Pill{Text=T("Сохранить настройки","Save settings"),Location=new Point(26,456),Size=new Size(688,44),Fill=Purple,Ink=Color.White,Font=new Font("Segoe UI Semibold",10,FontStyle.Regular)};
 save.Click+=(s,e)=>{var d=list.SelectedItem as Device;if(a.Checked&&c.Checked&&(d==null||d.Kind!="Audio")){Alert(f,T("Сначала выберите сопряжённую аудиоколонку.","Select a paired audio speaker first."));return;}try{StorePrefs(t.Checked?"tray":n.Checked?"silent":"window",a.Checked,a.Checked&&c.Checked,d==null?"":d.Name);SaveExtra("Theme",theme.SelectedIndex==2?"system":theme.SelectedIndex==1?"dark":"light");SaveExtra("AutoRecover",r.Checked?"1":"0");SaveExtra("AutoOutput",o.Checked?"1":"0");SaveExtra("Notify",v.Checked?"1":"0");SaveExtra("WidgetOnStart",widgetStart.Checked&&!n.Checked?"1":"0");SaveExtra("TrayAutoHide",outsideHide.Checked?"1":"0");SaveExtra("Language",lang.SelectedIndex==1?"en":"ru");autoRecover=r.Checked;autoOutput=o.Checked;notify=v.Checked;systemTheme=theme.SelectedIndex==2;bool languageChanged=english!=(lang.SelectedIndex==1);english=lang.SelectedIndex==1;f.DialogResult=DialogResult.OK;f.Close();if(languageChanged)RefreshLanguage();}catch(Exception ex){Alert(f,ex.Message,T("Не удалось сохранить","Could not save"));}};
 f.Controls.AddRange(new Control[]{title,desc,right,w,t,n,a,c,r,o,v,themeLabel,theme,langLabel,lang,widgetStart,outsideHide,link,save});foreach(Control item in f.Controls){if(item is Label||item is RadioButton||item is CheckBox)item.BackColor=Color.Transparent;}
 if(f.ShowDialog(this)==DialogResult.OK){ApplyTheme(systemTheme?SystemDark():theme.SelectedIndex==1);tray.Visible=mode=="tray";hint.Text=T("Настройки сохранены.","Settings saved.");if(mode=="tray")HideToTray();if(autoOutput)await RefreshEndpoint(true);}
 }}finally{dialogOpen=false;}}
 async Task OnStartup(){if(!fromStartup||!startup)return;if(mode=="tray")HideToTray();if(mode=="silent"){Hide();ShowInTaskbar=false;}startupSequence=true;try{if(!autoConnect&&mode!="silent")await RefreshList();if(autoConnect&&string.IsNullOrEmpty(savedDevice))savedDevice=ReadPref("LastDevice","");if(autoConnect&&!string.IsNullOrEmpty(savedDevice)){for(int i=0;i<4;i++){await RefreshList();Device d=null;foreach(Device item in list.Items){if(item.Name==savedDevice&&item.Kind=="Audio"){d=item;break;}}if(d!=null){list.SelectedItem=d;if(d.State=="Connected"){if(autoOutput)await RefreshEndpoint(true);break;}await Change(true);if(d.State=="Connected")break;}if(i<3)await Task.Delay(2500);}}}finally{startupSequence=false;if(mode=="silent"&&fromStartup){allowExit=true;Close();}}}
 SpeakerArt art;
 Button B(string t,int x,int y,int w,int h,Color c){var b=new Pill{Text=t,Location=new Point(x,y),Size=new Size(w,h),Fill=c,Ink=c==Purple?Color.White:Ink,Font=new Font("Segoe UI Semibold",10,FontStyle.Regular)};Controls.Add(b);return b;}
 App(bool boot){fromStartup=boot;LoadPrefs();LoadExtras();LoadV14();Text="Alice Connect";ClientSize=new Size(900,470);StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.None;MaximizeBox=false;BackColor=Bg;ForeColor=Ink;Font=new Font("Segoe UI",10);AutoScaleMode=AutoScaleMode.Dpi;DoubleBuffered=true;Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 Controls.Add(new Mark{Location=new Point(28,27),Size=new Size(49,49)}); L("Alice Connect",90,24,318,50,26,Ink,FontStyle.Bold); preferences=B("⚙",358,252,56,54,Card);preferences.AccessibleName="Настройки приложения";preferences.Click+=(s,e)=>ShowPrefs();
 L("Подключение Яндекс Станции к ПК",32,87,382,44,11,Muted);
 art=new SpeakerArt{Location=new Point(426,16),Size=new Size(458,438)};Controls.Add(art);
 state=L("Проверяем устройства…",32,212,382,28,13,Ink,FontStyle.Bold);state.TextAlign=ContentAlignment.MiddleLeft;
 L("ВЫБРАННОЕ УСТРОЙСТВО",32,134,382,22,9,Muted,FontStyle.Bold);
 list=new DevicePicker{Location=new Point(32,158),Size=new Size(382,45),Font=new Font("Segoe UI",12)};Controls.Add(list);list.SelectedIndexChanged+=(s,e)=>SelectionChanged();
 on=B("Подключить колонку",32,252,314,54,Purple);off=B("Отключить колонку",32,252,314,54,Purple);off.Visible=false;((Pill)on).Glyph="link";((Pill)off).Glyph="unlink";((Pill)preferences).Glyph="gear";
 scan=B("Обновить",32,319,140,42,Card);repair=B("Восстановить пару",184,319,230,42,Card);
 settings=B("Настройки Bluetooth",32,373,382,34,Card);((Pill)settings).Glyph="bluetooth";((Pill)scan).Glyph="refresh";((Pill)repair).Glyph="link";
 hint=L("Скажите: «Алиса, включи Bluetooth».",32,418,382,34,9,Muted);hint.TextAlign=ContentAlignment.TopLeft;
 scan.Click+=async(s,e)=>await RefreshList();on.Click+=async(s,e)=>await Change(true);off.Click+=async(s,e)=>await Change(false);settings.Click+=(s,e)=>Process.Start("ms-settings:bluetooth");repair.Click+=async(s,e)=>await RepairPair();InitTray();InitWindowMotion();InitCaption();InitExtras();RefreshLanguage();tray.Visible=mode=="tray";if((mode=="tray"&&!explicitWindow)||(fromStartup&&startup&&mode=="silent")){Opacity=0;ShowInTaskbar=false;}Shown+=async(s,e)=>{if(previewRendering)return;if((explicitWidget||ReadPref("WidgetOnStart","0")=="1")&&mode!="silent")BeginInvoke(new Action(()=>ShowMusicWidget()));if(explicitWindow||mode=="window"){if(SystemInformation.IsMenuAnimationEnabled){Opacity=.06;ShowWindowMotion();}}if(fromStartup&&startup){await OnStartup();}else{if(mode=="tray"&&!explicitWindow)HideToTray();await RefreshList();}};}
 void Busy(bool b){busy=b;scan.Enabled=repair.Enabled=list.Enabled=preferences.Enabled=!b;if(hubButton!=null)hubButton.Enabled=!b;if(diagnosticButton!=null)diagnosticButton.Enabled=!b;if(updateButton!=null)updateButton.Enabled=!b;if(volumeSlider!=null)volumeSlider.Enabled=AudioAvailable;UpdateState();UpdateTray();}
 void UpdateState(){var d=list.SelectedItem as Device;bool connected=d!=null&&d.State=="Connected";on.Visible=!connected;off.Visible=connected;on.Enabled=!busy&&d!=null&&d.Kind=="Audio"&&!connected;off.Enabled=!busy&&d!=null&&d.Kind=="Audio"&&connected;art.Connected=connected;art.Busy=busy;art.Invalidate();if(busy){state.Text=T("Проверяем подключение…","Checking connection…");state.ForeColor=Muted;return;}state.Text=d==null?T("Устройство не найдено","No device found"):connected?T("●  Колонка подключена","●  Speaker connected"):d.State=="Unknown"?T("○  Состояние неизвестно","○  State unknown"):d.Kind=="Other"?T("Аудиопрофиль недоступен","Audio profile unavailable"):T("○  Не подключено","○  Disconnected");state.ForeColor=connected?Good:Ink;}
 async Task RefreshList(){if(busy||refreshing)return;refreshing=true;Busy(true);try{var prev=list.SelectedItem as Device;var items=await Task.Run(()=>Parse(Run(Audio,"list --all",5000)));if(IsDisposed)return;list.SelectedIndex=-1;list.Items.Clear();foreach(var d in items)list.Items.Add(d);if(items.Count>0){string name=prev!=null?prev.Name:lastDevice;int i=items.FindIndex(d=>d.Name==name);if(i<0)i=items.FindIndex(d=>Regex.IsMatch(d.Name,"яндекс|yandex|алиса|alice|станция|station",RegexOptions.IgnoreCase));list.SelectedIndex=i<0?0:i;var chosen=list.SelectedItem as Device;Observe(chosen);if(lastDevice==""&&chosen!=null){lastDevice=chosen.Name;SaveExtra("LastDevice",lastDevice);}}hint.Text=items.Count==0?T("Добавьте колонку в Bluetooth Windows.","Pair your speaker in Windows Bluetooth settings."):T("Выберите устройство и управляйте подключением.","Select a device to manage its connection.");}catch(Exception ex){hint.Text=ex.Message;}finally{Busy(false);refreshing=false;}if(volumeSlider!=null)await RefreshEndpoint(false);}
 async Task Change(bool enable,bool manual=true){
 var d=list.SelectedItem as Device;if(d==null||busy||audioAction||d.Kind!="Audio"||(manual&&dialogOpen))return;if(manual)RecordConnection(enable,d);
 Busy(true);state.Text=enable?T("Подключаем колонку…","Connecting…"):T("Отключаем колонку…","Disconnecting…");hint.Text=T("Отправляем запрос Windows.","Sending request to Windows.");string msg="";bool done=false;
 try{if(d.Name.Contains("\"")||d.Name.Contains("\\")||d.Name.Contains("\r")||d.Name.Contains("\n"))throw new Exception(T("Недопустимое имя устройства.","Invalid device name."));string cmd=(enable?"connect ":"disconnect ")+"\""+d.Name+"\"";var timer=Stopwatch.StartNew();string error=null;try{await Task.Run(()=>Run(Audio,cmd,9000));}catch(Exception ex){error=ex.Message;}
 do{var items=await Task.Run(()=>Parse(Run(Audio,"list --all",3500)));var actual=items.Find(x=>x.Name==d.Name);if(actual!=null){d.State=actual.State;d.Kind=actual.Kind;done=enable?actual.State=="Connected":actual.State=="Disconnected";if(done)break;}if(error!=null)break;await Task.Delay(250);}while(timer.ElapsedMilliseconds<10000);
 msg=done?(enable?T("Колонка подключена.","Speaker connected."):T("Колонка отключена.","Speaker disconnected.")):error??T("Windows ещё не подтвердила изменение.","Windows has not confirmed the change.");
 }catch(Exception ex){msg=ex.Message;}finally{Busy(false);}
 if(done&&!enable){RecordObservation(d);previousConnected=false;knownConnection=true;desiredConnection=false;if(manual)Notify(T("Колонка отключена","Speaker disconnected"));}
 else if(done){Observe(d);}
 if(!done){lastFailure=msg;EventLog(msg);}hint.Text=msg;UpdateTray();await RefreshEndpoint(done&&enable);
 }
 async Task RepairPair(){
 if(busy)return;if(Alert(T("Скажите: «Алиса, включи Bluetooth». После подтверждения нажмите ОК.","Say: “Alice, turn on Bluetooth”. After confirmation, press OK."),T("Поиск колонки","Find speaker"),MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
 Busy(true);try{
 string pair=Path.Combine(Base,"tools","BluetoothDevicePairing.exe");
 string raw=await Task.Run(()=>Run(pair,"discover --discovery-time 5"));
 var matches=new List<Match>();foreach(string row in raw.Split('\n')){var m=Regex.Match(row,@"^\|\s*\|\s*((?:[0-9a-fA-F]{2}:){5}[0-9a-fA-F]{2})\s*\|\s*([^|]*)\|\s*([^|]+)\|");if(m.Success)matches.Add(m);}
 if(matches.Count==0){Alert(T("Колонка не найдена. Проверьте Bluetooth.","Speaker not found. Check Bluetooth."));return;}
 using(var f=new ThemedDialog{Text=T("Восстановление пары","Repair pairing"),ClientSize=new Size(460,280),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=Bg,ForeColor=Ink}){
 var l=new Label{Text=T("Выберите только свою колонку. Старая пара будет удалена.","Select your speaker only. Its old pairing will be removed."),Location=new Point(16,12),Size=new Size(428,40)};
 var lb=new ListBox{Location=new Point(16,54),Size=new Size(428,156),BackColor=Card,ForeColor=Ink};
 foreach(var m in matches)lb.Items.Add(m.Groups[3].Value.Trim()+" · "+m.Groups[2].Value.Trim()+" · "+m.Groups[1].Value);
 var b=new Button{Text=T("Восстановить","Repair"),DialogResult=DialogResult.OK,Location=new Point(270,226),Size=new Size(174,38),BackColor=Purple,ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Enabled=false};lb.SelectedIndexChanged+=(s,e)=>b.Enabled=lb.SelectedIndex>=0;f.Controls.AddRange(new Control[]{l,lb,b});
 if(f.ShowDialog(this)!=DialogResult.OK||lb.SelectedIndex<0)return;var m2=matches[lb.SelectedIndex];string mac=m2.Groups[1].Value, name=m2.Groups[3].Value.Trim(), st=m2.Groups[2].Value.Trim();
 if(Alert(T("Пересоздать Bluetooth-пару для ","Recreate Bluetooth pairing for ")+name+"?",T("Подтвердите","Confirm"),MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes)return;
 await Task.Run(()=>{if(st=="Connected"||st=="Paired"){Run(pair,"unpair-by-mac --mac "+mac+" --type Bluetooth");System.Threading.Thread.Sleep(1200);}Run(pair,"pair-by-mac --mac "+mac+" --type Bluetooth");});
 Alert(T("Сопряжение завершено. Выберите колонку и нажмите «Подключить».","Pairing completed. Select the speaker and click Connect."));
 }}catch(Exception ex){Alert(ex.Message,"Alice Connect");}finally{Busy(false);}await RefreshList();
 }

 [STAThread] static void Main(string[] args){if(args.Length==1&&args[0]=="--self-test"){var l=Parse("NAME STATUS TYPE\nTest Speaker  Connected  Audio\nPhone  Disconnected  Other\nStation  Disconnected  Other");Environment.Exit(l.Count==2&&l[0].State=="Connected"&&ExtendedTest()&&StudioTest()&&TrayTest()?0:1);}Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);bool first;bool boot=Array.IndexOf(args,"--startup")>=0;explicitWindow=!boot&&Array.IndexOf(args,"--window")>=0;explicitWidget=!boot&&Array.IndexOf(args,"--widget")>=0;using(activation=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,@"Local\AliceConnectActivate"))using(var gate=new System.Threading.Mutex(true,@"Local\AliceConnectInstance",out first)){if(!first){if(!boot&&ReadPref("Mode","window")!="tray")activation.Set();return;}try{Application.Run(new App(boot));}finally{gate.ReleaseMutex();}}}
}