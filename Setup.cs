using System;
using System.IO;
using System.Reflection;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.Win32;
[assembly: System.Reflection.AssemblyVersion("1.6.7.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.6.7.0")]
class Setup:Form{
 static readonly Color Ink=Color.FromArgb(248,245,255),Muted=Color.FromArgb(192,180,212),Panel=Color.FromArgb(42,34,57),Accent=Color.FromArgb(165,112,235);
 const string Pref=@"Software\AliceConnect",Run=@"Software\Microsoft\Windows\CurrentVersion\Run";
 static string Target=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Alice Connect");
 static string Shortcut=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"Alice Connect.lnk");
 [System.Runtime.InteropServices.DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
 Label note;Button install;SetupPicker mode,theme;CheckBox startup,autoConnect,widget,startMenu,desktop,autoHide;bool installed,working;
 static string Read(string key,string fallback){using(var k=Registry.CurrentUser.OpenSubKey(Pref)){return k==null?fallback:Convert.ToString(k.GetValue(key,fallback));}}
 static bool HasStartup(){using(var k=Registry.CurrentUser.OpenSubKey(Run))return k!=null&&k.GetValue("AliceConnect")!=null;}
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);try{int dark=1,caption=29|(25<<8)|(40<<16),text=249|(245<<8)|(255<<16),round=2;DwmSetWindowAttribute(Handle,20,ref dark,4);DwmSetWindowAttribute(Handle,35,ref caption,4);DwmSetWindowAttribute(Handle,36,ref text,4);DwmSetWindowAttribute(Handle,33,ref round,4);}catch{}}
 protected override void OnPaintBackground(PaintEventArgs e){using(var b=new LinearGradientBrush(ClientRectangle,Color.FromArgb(36,26,52),Color.FromArgb(22,19,32),60))e.Graphics.FillRectangle(b,ClientRectangle);}
 Label TextAt(string text,int x,int y,int w,int h,int size,bool bold=false){var l=new Label{Text=text,Bounds=new Rectangle(x,y,w,h),Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),BackColor=Color.Transparent,ForeColor=bold?Ink:Muted};Controls.Add(l);return l;}
 SetupPicker Pick(string[] items,int selected,int x,int y,int width){var c=new SetupPicker(items,selected){Bounds=new Rectangle(x,y,width,34),Font=new Font("Segoe UI",10)};Controls.Add(c);return c;}
 CheckBox Check(string text,int x,int y,int w,bool value){var c=new SetupToggle{Text=text,Bounds=new Rectangle(x,y,w,28),Checked=value,BackColor=Color.Transparent,ForeColor=Ink,Font=new Font("Segoe UI",10)};Controls.Add(c);return c;}
 sealed class SetupPicker:Control{
 readonly string[] options;int index;ContextMenuStrip popup;
 public event EventHandler SelectedIndexChanged;
 public int SelectedIndex{get{return index;}set{int n=Math.Max(0,Math.Min(options.Length-1,value));if(index==n)return;index=n;Invalidate();if(SelectedIndexChanged!=null)SelectedIndexChanged(this,EventArgs.Empty);}}
 public SetupPicker(string[] items,int selected){options=items;index=selected;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.Selectable,true);TabStop=true;Cursor=Cursors.Hand;AccessibleRole=AccessibleRole.ComboBox;}
 protected override void OnPaintBackground(PaintEventArgs e){using(var b=new LinearGradientBrush(new Rectangle(-Left,-Top,Parent.Width,Parent.Height),Color.FromArgb(36,26,52),Color.FromArgb(22,19,32),60))e.Graphics.FillRectangle(b,ClientRectangle);}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;using(var p=Shape(new RectangleF(1,1,Width-2,Height-2),9))using(var b=new SolidBrush(Enabled?Panel:Color.FromArgb(44,40,52)))g.FillPath(b,p);
 TextRenderer.DrawText(g,options[index],Font,new Rectangle(12,0,Width-38,Height),Enabled?Ink:Muted,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
 using(var p=new Pen(Muted,1.5f)){p.StartCap=p.EndCap=LineCap.Round;float x=Width-17,y=Height/2f;g.DrawLines(p,new[]{new PointF(x-4,y-2),new PointF(x,y+2),new PointF(x+4,y-2)});}
 }
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(Enabled&&e.Button==MouseButtons.Left){Focus();Open();}}
 protected override bool IsInputKey(Keys k){return k==Keys.Up||k==Keys.Down||base.IsInputKey(k);}
 protected override void OnKeyDown(KeyEventArgs e){base.OnKeyDown(e);if(e.KeyCode==Keys.Up)SelectedIndex--;else if(e.KeyCode==Keys.Down)SelectedIndex++;else if(e.KeyCode==Keys.Space||e.KeyCode==Keys.Enter)Open();}
 void Open(){if(popup!=null){popup.Dispose();popup=null;}popup=new ContextMenuStrip{ShowImageMargin=false,Font=new Font("Segoe UI",10),BackColor=Panel,ForeColor=Ink,Renderer=new ToolStripProfessionalRenderer(new SetupMenuColors()),MinimumSize=new Size(Width,0)};for(int i=0;i<options.Length;i++){int n=i;var item=new ToolStripMenuItem(options[i]){ForeColor=Ink,Checked=index==i};item.Click+=(s,e)=>SelectedIndex=n;popup.Items.Add(item);}popup.Show(this,new Point(0,Height+3));}
 protected override void Dispose(bool d){if(d&&popup!=null)popup.Dispose();base.Dispose(d);}
 }
 sealed class SetupMenuColors:ProfessionalColorTable{
 public override Color ToolStripDropDownBackground{get{return Panel;}}
 public override Color MenuItemSelected{get{return Color.FromArgb(70,49,97);}}
 public override Color MenuItemBorder{get{return Color.FromArgb(70,49,97);}}
 public override Color MenuBorder{get{return Color.FromArgb(50,41,65);}}
 public override Color MenuItemSelectedGradientBegin{get{return Color.FromArgb(70,49,97);}}
 public override Color MenuItemSelectedGradientEnd{get{return Color.FromArgb(70,49,97);}}
 }
 static GraphicsPath Shape(RectangleF r,float radius){var p=new GraphicsPath();float d=radius*2;p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;}
 sealed class SetupToggle:CheckBox{
 public SetupToggle(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);Cursor=Cursors.Hand;}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;float y=(Height-18)/2f;var r=new RectangleF(1,y,18,18);using(var p=Shape(r,5))using(var b=new SolidBrush(Checked&&Enabled?Accent:Color.FromArgb(64,54,81)))g.FillPath(b,p);
 if(Checked)using(var p=new Pen(Color.FromArgb(29,22,42),1.8f)){p.StartCap=p.EndCap=LineCap.Round;g.DrawLines(p,new[]{new PointF(5,y+9),new PointF(8,y+12),new PointF(15,y+5)});}
 TextRenderer.DrawText(g,Text,Font,new Rectangle(27,0,Math.Max(1,Width-27),Height),Enabled?Ink:Muted,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);}
 }

 Setup(){
 Text="Установка Alice Connect";ClientSize=new Size(542,516);StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;DoubleBuffered=true;AutoScaleMode=AutoScaleMode.Dpi;BackColor=Panel;ForeColor=Ink;Font=new Font("Segoe UI",10);Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 var version=TextAt("ALICE CONNECT  /  1.6.7",28,20,486,22,10,true);version.ForeColor=Accent;
 TextAt("Ваш звук. Ваши правила.",26,50,490,48,25,true);
 TextAt("Выберите, как приложение будет выглядеть и запускаться. Всё можно изменить позже.",28,105,486,43,10);
 TextAt("Режим запуска",28,156,234,24,10,true);TextAt("Оформление",280,156,234,24,10,true);
 string m=Read("Mode","tray"),t=Read("Theme","system");
 mode=Pick(new[]{"В системном трее","Обычное окно","Скрытый запуск"},m=="silent"?2:m=="window"?1:0,28,185,234);
 theme=Pick(new[]{"Как в Windows","Тёмная","Светлая"},t=="dark"?1:t=="light"?2:0,280,185,234);
 startup=Check("Запускать вместе с Windows",28,233,486,HasStartup());
 autoConnect=Check("Подключать последнюю колонку при запуске Windows",28,265,486,Read("AutoConnect","0")=="1");
 widget=Check("Открывать музыкальный виджет при запуске",28,297,486,Read("WidgetOnStart","0")=="1");
 autoHide=Check("Скрывать панель трея по щелчку вне неё",28,329,486,Read("TrayAutoHide","0")=="1");
 startMenu=Check("Ярлык в меню «Пуск»",28,372,234,true);desktop=Check("Ярлык на рабочем столе",280,372,234,File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"Alice Connect.lnk")));
 startup.CheckedChanged+=(s,e)=>autoConnect.Enabled=startup.Checked;mode.SelectedIndexChanged+=(s,e)=>widget.Enabled=mode.SelectedIndex!=2;autoConnect.Enabled=startup.Checked;widget.Enabled=mode.SelectedIndex!=2;
 note=TextAt("Без прав администратора. Настройки сохраняются при обновлении.",28,407,486,40,9);
 install=new Button{Text=File.Exists(Path.Combine(Target,"AliceConnect.exe"))?"Обновить Alice Connect":"Установить Alice Connect",Bounds=new Rectangle(28,455,486,43),FlatStyle=FlatStyle.Flat,BackColor=Accent,ForeColor=Color.FromArgb(25,17,40),Font=new Font("Segoe UI",12,FontStyle.Bold),Cursor=Cursors.Hand};install.FlatAppearance.BorderSize=0;Controls.Add(install);
 install.Click+=async(s,e)=>{
 if(installed){Process.Start(Path.Combine(Target,"AliceConnect.exe"),"--window");Close();return;}
 if(working)return;working=true;install.Enabled=false;
 string chosenMode=new[]{"tray","window","silent"}[mode.SelectedIndex],chosenTheme=new[]{"system","dark","light"}[theme.SelectedIndex];
 bool ac=startup.Checked&&autoConnect.Checked,boot=startup.Checked,mini=widget.Checked&&chosenMode!="silent",hide=autoHide.Checked,menu=startMenu.Checked,desk=desktop.Checked;
 foreach(Control c in Controls)if(c is CheckBox||c is SetupPicker)c.Enabled=false;
 note.Text="Проверяем и устанавливаем файлы…";
 try{await Task.Run(()=>Install(menu,desk));Save(chosenMode,chosenTheme,boot,ac,mini,hide);note.Text="Готово. Ваши настройки сохранены.";install.Text="Открыть Alice Connect";installed=true;}
 catch(Exception ex){note.Text=ex.Message;foreach(Control c in Controls)if(c is CheckBox||c is SetupPicker)c.Enabled=true;autoConnect.Enabled=startup.Checked;widget.Enabled=mode.SelectedIndex!=2;}
 finally{working=false;install.Enabled=true;}
 };
 FormClosing+=(s,e)=>{if(working)e.Cancel=true;};
 }
 static void Save(string m,string t,bool boot,bool ac,bool mini,bool hide){
 using(var k=Registry.CurrentUser.CreateSubKey(Pref)){k.SetValue("Mode",m);k.SetValue("Theme",t);k.SetValue("AutoConnect",ac?"1":"0");k.SetValue("WidgetOnStart",mini?"1":"0");k.SetValue("TrayAutoHide",hide?"1":"0");}
 using(var k=Registry.CurrentUser.CreateSubKey(Run)){if(boot)k.SetValue("AliceConnect","\""+Path.Combine(Target,"AliceConnect.exe")+"\" --startup");else k.DeleteValue("AliceConnect",false);}
 }
 static void Install(bool menu,bool desk){
 foreach(var process in Process.GetProcessesByName("AliceConnect"))using(process){try{if(string.Equals(process.MainModule.FileName,Path.Combine(Target,"AliceConnect.exe"),StringComparison.OrdinalIgnoreCase))throw new IOException("Закройте установленную копию Alice Connect через трей и повторите обновление.");}catch(System.ComponentModel.Win32Exception){}}
 using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip"))InstallFiles.Replace(Target,stream);
 InstallFiles.RepairStartup(Target);if(menu)CreateShortcut(Shortcut);if(desk)CreateShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"Alice Connect.lnk"));
 }
 static void CreateShortcut(string path){dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));dynamic link=shell.CreateShortcut(path);link.TargetPath=Path.Combine(Target,"AliceConnect.exe");link.WorkingDirectory=Target;link.Save();}
 [STAThread]static void Main(){Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new Setup());}
}
