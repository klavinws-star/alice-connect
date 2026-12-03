using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Threading.Tasks;
class App:Form {
 static string Base=AppDomain.CurrentDomain.BaseDirectory;
 static string Audio=Path.Combine(Base,"tools","btaudio.exe");
 static Color Bg=Color.FromArgb(248,246,252), Card=Color.FromArgb(234,228,246), Purple=Color.FromArgb(113,81,191), Muted=Color.FromArgb(111,102,128), Ink=Color.FromArgb(48,38,66);
 static void PaintBackdrop(Graphics g,Control owner,Point offset){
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
 static void PaintControlBackdrop(Graphics g,Control c){if(c.Parent is App||c.Parent is ThemedDialog)PaintBackdrop(g,c.Parent,c.Location);else g.Clear(c.Parent.BackColor);}
 [System.Runtime.InteropServices.DllImport("uxtheme.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)] static extern int SetWindowTheme(IntPtr hwnd,string app,string id);
 static void StyleCombo(ComboBox c){c.BackColor=Surface;c.ForeColor=Ink;try{SetWindowTheme(c.Handle,dark?"DarkMode_CFD":"Explorer",null);}catch{}}
 static bool dark=true;
 static Color Surface, Good, DisabledFill, DisabledInk;
 static void Palette(bool d){dark=d;Bg=d?Color.FromArgb(29,25,40):Color.FromArgb(248,246,252);Card=d?Color.FromArgb(48,41,65):Color.FromArgb(234,228,246);Purple=d?Color.FromArgb(145,108,222):Color.FromArgb(113,81,191);Muted=d?Color.FromArgb(190,181,206):Color.FromArgb(111,102,128);Ink=d?Color.FromArgb(249,245,255):Color.FromArgb(48,38,66);Surface=d?Color.FromArgb(38,33,51):Color.White;Good=d?Color.FromArgb(118,216,171):Color.FromArgb(47,126,97);DisabledFill=d?Color.FromArgb(53,47,65):Color.FromArgb(230,225,239);DisabledInk=d?Color.FromArgb(157,146,174):Color.FromArgb(151,144,164);}
 static void Chrome(Form f){try{int theme=dark?1:0;DwmSetWindowAttribute(f.Handle,20,ref theme,4);DwmSetWindowAttribute(f.Handle,19,ref theme,4);int caption=RGB(Bg),text=RGB(Ink),border=RGB(Card),round=2;DwmSetWindowAttribute(f.Handle,35,ref caption,4);DwmSetWindowAttribute(f.Handle,36,ref text,4);DwmSetWindowAttribute(f.Handle,34,ref border,4);DwmSetWindowAttribute(f.Handle,33,ref round,4);}catch{}}
 class ThemedDialog:Form{public ThemedDialog(){DoubleBuffered=true;}protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);Chrome(this);}protected override void OnPaintBackground(PaintEventArgs e){PaintBackdrop(e.Graphics,this,Point.Empty);}}
 void ApplyTheme(bool d){Color oldMuted=Muted;Palette(d);BackColor=Bg;ForeColor=Ink;foreach(Control c in Controls){var b=c as Pill;if(b!=null){b.Fill=(b==on||b==off)?Purple:b==settings?Bg:Card;b.Ink=(b==on||b==off)?Color.White:Ink;}else if(c==list){StyleCombo(list);}else if(c is Label){c.ForeColor=c.ForeColor==oldMuted?Muted:Ink;}c.Invalidate();}Chrome(this);UpdateState();Invalidate(true);}
 ComboBox list; Label state, hint; Button on,off,scan,settings,repair; bool busy;
 class Device{public string Name,State,Kind;public override string ToString(){return Name;}}
 static List<Device> Parse(string s){var result=new List<Device>();foreach(var line in s.Split('\n')){var m=Regex.Match(line.Trim(),@"^(.+?)\s{2,}(Connected|Disconnected|Unknown)\s+(Audio|Other)$");if(m.Success&&(m.Groups[3].Value=="Audio"||Regex.IsMatch(m.Groups[1].Value,"яндекс|yandex|алиса|alice|станция|station|лайт|light",RegexOptions.IgnoreCase)))result.Add(new Device{Name=m.Groups[1].Value,State=m.Groups[2].Value,Kind=m.Groups[3].Value});}return result;}
 static string Run(string exe,string args){using(var p=new Process()){p.StartInfo=new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage),StandardErrorEncoding=Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage)};p.Start();var o=p.StandardOutput.ReadToEndAsync();var e=p.StandardError.ReadToEndAsync();if(!p.WaitForExit(20000)){try{p.Kill();}catch{}throw new Exception("Превышено время ожидания.");}if(p.ExitCode!=0)throw new Exception("Windows отклонила запрос (код "+p.ExitCode+").");return o.GetAwaiter().GetResult();}}
 Label L(string t,int x,int y,int w,int h,int size,Color c,FontStyle f=FontStyle.Regular){var a=new Label{Text=t,Location=new Point(x,y),Size=new Size(w,h),Font=new Font("Segoe UI",size,f),ForeColor=c,BackColor=Color.Transparent};Controls.Add(a);return a;}
 static System.Drawing.Drawing2D.GraphicsPath Round(RectangleF r,float radius){var p=new System.Drawing.Drawing2D.GraphicsPath();float d=radius*2;p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;}
 class ChoiceButton:CheckBox {
 public ChoiceButton(){AutoSize=false;Cursor=Cursors.Hand;SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;PaintControlBackdrop(g,this);var r=new RectangleF(Width-48,(Height-24)/2f,46,24);using(var p=Round(r,12))using(var b=new SolidBrush(Checked&&Enabled?Purple:Card))g.FillPath(b,p);using(var b=new SolidBrush(Enabled?Color.White:DisabledInk))g.FillEllipse(b,r.X+(Checked?24:4),r.Y+3,18,18);TextRenderer.DrawText(g,Text,Font,new Rectangle(0,0,Width-57,Height),Enabled?App.Ink:Muted,TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak|TextFormatFlags.Left);if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(0,0,Width-1,Height-1));}
 protected override void OnCheckedChanged(EventArgs e){base.OnCheckedChanged(e);Invalidate();}
 protected override void OnEnabledChanged(EventArgs e){base.OnEnabledChanged(e);Invalidate();}
 }
 class Pill:Button {
 public Color Fill,Ink; bool over;
 public Pill(){FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);}
 protected override void OnMouseEnter(EventArgs e){over=true;Invalidate();base.OnMouseEnter(e);}
 protected override void OnMouseLeave(EventArgs e){over=false;Invalidate();base.OnMouseLeave(e);}
 protected override void OnEnabledChanged(EventArgs e){Invalidate();base.OnEnabledChanged(e);}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;PaintControlBackdrop(g,this);Color c=Enabled?(over?ControlPaint.Light(Fill,.13f):Fill):DisabledFill;using(var p=Round(new RectangleF(1,1,Width-2,Height-2),Math.Min(12f,Math.Min(Width,Height)/2f-1)))using(var b=new System.Drawing.Drawing2D.LinearGradientBrush(ClientRectangle,c,Enabled&&Fill==Purple?ControlPaint.Light(c,.22f):c,90f))g.FillPath(b,p);TextRenderer.DrawText(g,Text,Font,ClientRectangle,Enabled?Ink:DisabledInk,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);if(Focused&&ShowFocusCues){using(var p=Round(new RectangleF(3,3,Width-6,Height-6),Math.Min(10f,Math.Min(Width,Height)/2f-3)))using(var pen=new Pen(Purple,1))g.DrawPath(pen,p);}}
 }
 class SpeakerArt:Control {
 public bool Connected;
 readonly Image picture,scene;
 public static Image Load(string name){using(var stream=System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream(name))using(var im=Image.FromStream(stream))return new Bitmap(im);}
 public SpeakerArt(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);picture=Load("speaker.png");scene=Load("scene.png");}
 protected override void Dispose(bool disposing){if(disposing){picture.Dispose();scene.Dispose();}base.Dispose(disposing);}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;PaintControlBackdrop(g,this);
 if(dark){var dst=new Rectangle(0,0,Width,Height);float scale=Math.Max(Width/(float)scene.Width,Height/(float)scene.Height);float sw=Width/scale,sh=Height/scale;using(var path=Round(new RectangleF(0,0,Width,Height),22)){g.SetClip(path);g.DrawImage(scene,dst,(scene.Width-sw)/2,(scene.Height-sh)/2,sw,sh,GraphicsUnit.Pixel);g.ResetClip();}return;}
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
 async void OpenWindow(){Opacity=1;ShowInTaskbar=true;Show();WindowState=FormWindowState.Normal;Activate();if(!busy)await RefreshList();}
 void HideToTray(){tray.Visible=true;Hide();ShowInTaskbar=false;}
 void InitTray(){tray=new NotifyIcon{Icon=Icon,Text="Alice Connect",Visible=false};var menu=new ContextMenuStrip();menu.Items.Add("Открыть Alice Connect",null,(s,e)=>OpenWindow());menu.Items.Add("Настройки",null,(s,e)=>{Opacity=1;ShowInTaskbar=true;Show();WindowState=FormWindowState.Normal;Activate();ShowPrefs();});menu.Items.Add("Выход",null,(s,e)=>{if(busy)return;allowExit=true;Close();});tray.ContextMenuStrip=menu;tray.DoubleClick+=(s,e)=>OpenWindow();Resize+=(s,e)=>{if(mode=="tray"&&WindowState==FormWindowState.Minimized)HideToTray();};FormClosing+=(s,e)=>{if(busy&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;return;}if(!allowExit&&mode=="tray"&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;HideToTray();}else tray.Visible=false;};FormClosed+=(s,e)=>{activationTimer.Stop();activationTimer.Dispose();tray.Dispose();};activationTimer=new System.Windows.Forms.Timer{Interval=300};activationTimer.Tick+=(s,e)=>{if(activation.WaitOne(0)){fromStartup=false;OpenWindow();}};activationTimer.Start();}
 void MakeShortcut(){using(var dlg=new SaveFileDialog{Title="Куда сохранить ярлык Alice Connect?",Filter="Ярлык Windows (*.lnk)|*.lnk",FileName="Alice Connect.lnk",DefaultExt="lnk",AddExtension=true,InitialDirectory=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)}){if(dlg.ShowDialog(this)!=DialogResult.OK)return;object shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));try{object link=shell.GetType().InvokeMember("CreateShortcut",System.Reflection.BindingFlags.InvokeMethod,null,shell,new object[]{dlg.FileName});try{var t=link.GetType();t.InvokeMember("TargetPath",System.Reflection.BindingFlags.SetProperty,null,link,new object[]{Application.ExecutablePath});t.InvokeMember("WorkingDirectory",System.Reflection.BindingFlags.SetProperty,null,link,new object[]{Base});t.InvokeMember("Save",System.Reflection.BindingFlags.InvokeMethod,null,link,null);}finally{System.Runtime.InteropServices.Marshal.FinalReleaseComObject(link);}}finally{System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell);}}}
 void ShowPrefs(){if(busy)return;using(var f=new ThemedDialog{Text="Настройки Alice Connect",ClientSize=new Size(400,465),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=Bg,ForeColor=Ink,Font=new Font("Segoe UI",10)}){
 var title=new Label{Text="Под ваш ритм",Location=new Point(24,18),Size=new Size(352,38),Font=new Font("Segoe UI",20,FontStyle.Bold)};
 var desc=new Label{Text="Где будет работать приложение?",Location=new Point(26,65),Size=new Size(348,24),ForeColor=Muted};
 var w=new RadioButton{Text="Обычное окно на панели задач",Location=new Point(26,95),Size=new Size(348,28),Checked=mode=="window"};
 var t=new RadioButton{Text="Системный трей (рядом с часами)",Location=new Point(26,126),Size=new Size(348,28),Checked=mode=="tray"};
 var n=new RadioButton{Text="Без окна и значка при автозапуске",Location=new Point(26,157),Size=new Size(348,28),Checked=mode=="silent"};
 var a=new ChoiceButton{Text="Запускать при входе в Windows",Location=new Point(26,205),Size=new Size(348,28),Checked=startup};
 var c=new ChoiceButton{Text="Подключать выбранную колонку автоматически",Location=new Point(26,237),Size=new Size(348,40),Checked=startup&&autoConnect,Enabled=startup};
 a.CheckedChanged+=(s,e)=>{c.Enabled=a.Checked;if(!a.Checked)c.Checked=false;};
 var link=new Pill{Text="Создать ярлык в выбранном месте",Location=new Point(26,354),Size=new Size(348,36),Fill=Card,Ink=Ink,Font=new Font("Segoe UI",10)};link.Click+=(s,e)=>{try{MakeShortcut();}catch(Exception ex){MessageBox.Show(ex.Message,"Alice Connect");}};
 var themeLabel=new Label{Text="Внешний вид",Location=new Point(26,284),Size=new Size(348,22),ForeColor=Muted};var theme=new ComboBox{Location=new Point(26,309),Size=new Size(348,30),DropDownStyle=ComboBoxStyle.DropDownList,BackColor=Surface,ForeColor=Ink};theme.Items.AddRange(new object[]{"Светлая тема","Тёмная тема"});theme.SelectedIndex=dark?1:0;StyleCombo(theme); var save=new Pill{Text="Сохранить",Location=new Point(26,408),Size=new Size(348,40),Fill=Purple,Ink=Color.White,Font=new Font("Segoe UI",10,FontStyle.Bold)};
 save.Click+=(s,e)=>{var d=list.SelectedItem as Device;if(a.Checked&&c.Checked&&(d==null||d.Kind!="Audio")){MessageBox.Show(f,"Сначала выберите сопряжённую аудиоколонку в основном окне.");return;}try{StorePrefs(t.Checked?"tray":n.Checked?"silent":"window",a.Checked,a.Checked&&c.Checked,d==null?"":d.Name);using(var k=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(PrefKey)){k.SetValue("Theme",theme.SelectedIndex==1?"dark":"light");}f.DialogResult=DialogResult.OK;f.Close();}catch(Exception ex){MessageBox.Show(f,ex.Message,"Не удалось сохранить");}};
 f.Controls.AddRange(new Control[]{title,desc,w,t,n,a,c,themeLabel,theme,link,save});foreach(Control item in f.Controls){if(item is Label||item is RadioButton||item is CheckBox)item.BackColor=Color.Transparent;}if(f.ShowDialog(this)==DialogResult.OK){ApplyTheme(theme.SelectedIndex==1);tray.Visible=mode=="tray";hint.Text="Настройки сохранены.";if(mode=="tray")HideToTray();}
 }}
 async Task OnStartup(){if(!fromStartup||!startup)return;if(mode=="tray")HideToTray();if(mode=="silent"){Hide();ShowInTaskbar=false;}try{if(!autoConnect&&mode!="silent")await RefreshList();if(autoConnect&&!string.IsNullOrEmpty(savedDevice)){for(int i=0;i<4;i++){await RefreshList();Device d=null;foreach(Device item in list.Items){if(item.Name==savedDevice&&item.Kind=="Audio"){d=item;break;}}if(d!=null){list.SelectedItem=d;if(d.State=="Connected")break;await Change(true);if(d.State=="Connected")break;}if(i<3)await Task.Delay(2500);}}}finally{if(mode=="silent"&&fromStartup){allowExit=true;Close();}}}
 SpeakerArt art;
 Button B(string t,int x,int y,int w,int h,Color c){var b=new Pill{Text=t,Location=new Point(x,y),Size=new Size(w,h),Fill=c,Ink=c==Purple?Color.White:Ink,Font=new Font("Segoe UI",10,FontStyle.Bold)};Controls.Add(b);return b;}
 App(bool boot){fromStartup=boot;LoadPrefs();Text="Alice Connect";ClientSize=new Size(840,450);StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;BackColor=Bg;ForeColor=Ink;Font=new Font("Segoe UI",10);AutoScaleMode=AutoScaleMode.Dpi;DoubleBuffered=true;Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 Controls.Add(new Mark{Location=new Point(28,27),Size=new Size(49,49)}); L("Alice Connect",90,24,340,50,26,Ink,FontStyle.Bold); preferences=B("⚙",338,228,48,54,Card);preferences.AccessibleName="Настройки приложения";preferences.Click+=(s,e)=>ShowPrefs();
 L("Подключение Яндекс Станции к ПК",32,87,354,44,11,Muted);
 art=new SpeakerArt{Location=new Point(409,20),Size=new Size(411,410)};Controls.Add(art);
 state=L("Проверяем устройства…",32,196,354,28,13,Ink,FontStyle.Bold);state.TextAlign=ContentAlignment.MiddleLeft;
 L("ВЫБРАННОЕ УСТРОЙСТВО",32,140,354,22,9,Muted,FontStyle.Bold);
 list=new ComboBox{Location=new Point(32,162),Size=new Size(354,36),DropDownStyle=ComboBoxStyle.DropDownList,BackColor=Surface,ForeColor=Ink,FlatStyle=FlatStyle.Flat,Font=new Font("Segoe UI",12)};Controls.Add(list);StyleCombo(list);list.SelectedIndexChanged+=(s,e)=>UpdateState();
 on=B("Подключить колонку",32,228,294,54,Purple);off=B("Отключить колонку",32,228,294,54,Purple);off.Visible=false;
 scan=B("Обновить",32,295,120,40,Card);repair=B("Восстановить пару",164,295,222,40,Card);
 settings=B("Настройки Bluetooth  ›",32,345,354,34,Bg);
 hint=L("Скажите: «Алиса, включи Bluetooth».",32,393,354,47,9,Muted);hint.TextAlign=ContentAlignment.TopLeft;
 scan.Click+=async(s,e)=>await RefreshList();on.Click+=async(s,e)=>await Change(true);off.Click+=async(s,e)=>await Change(false);settings.Click+=(s,e)=>Process.Start("ms-settings:bluetooth");repair.Click+=async(s,e)=>await RepairPair();InitTray();tray.Visible=mode=="tray";if(fromStartup&&startup&&mode!="window"){Opacity=0;ShowInTaskbar=false;}Shown+=async(s,e)=>{if(fromStartup&&startup){await OnStartup();}else await RefreshList();};}
 void Busy(bool b){busy=b;scan.Enabled=repair.Enabled=list.Enabled=!b;UpdateState();}
 void UpdateState(){var d=list.SelectedItem as Device;bool connected=d!=null&&d.State=="Connected";on.Visible=!connected;off.Visible=connected;on.Enabled=!busy&&d!=null&&d.Kind=="Audio"&&!connected;off.Enabled=!busy&&d!=null&&d.Kind=="Audio"&&connected;art.Connected=connected;art.Invalidate();if(busy){state.Text="Проверяем подключение…";state.ForeColor=Muted;return;}state.Text=d==null?"Устройство не найдено":connected?"●  Колонка подключена":d.Kind=="Other"?"Аудиопрофиль недоступен":"○  Не подключено";state.ForeColor=connected?Good:Ink;}
 async Task RefreshList(){if(busy)return;Busy(true);try{var prev=list.SelectedItem as Device;var items=await Task.Run(()=>Parse(Run(Audio,"list --all")));list.Items.Clear();foreach(var d in items)list.Items.Add(d);if(items.Count>0){int i=items.FindIndex(d=>prev!=null&&d.Name==prev.Name);if(i<0)i=items.FindIndex(d=>Regex.IsMatch(d.Name,"яндекс|yandex|алиса|alice|станция|station",RegexOptions.IgnoreCase));list.SelectedIndex=i<0?0:i;}hint.Text=items.Count==0?"Добавьте колонку в Bluetooth Windows.":"Выход звука можно выбрать в настройках Windows.";}catch(Exception ex){hint.Text=ex.Message;}finally{Busy(false);}}
 async Task Change(bool enable){
 var d=list.SelectedItem as Device;if(d==null||busy)return;
 Busy(true);state.Text=enable?"Подключаем колонку…":"Отключаем колонку…";hint.Text="Отправляем запрос Windows.";
 string msg="";
 try{
 if(d.Name.Contains("\"")||d.Name.Contains("\\")||d.Name.Contains("\r")||d.Name.Contains("\n"))throw new Exception("Недопустимое имя устройства.");
 await Task.Run(()=>Run(Audio,(enable?"connect ":"disconnect ")+"\""+d.Name+"\""));
 var timer=Stopwatch.StartNew();bool done=false;
 hint.Text="Ожидаем подтверждение от Bluetooth.";
 do{
 var items=await Task.Run(()=>Parse(Run(Audio,"list --all")));
 var actual=items.Find(x=>x.Name==d.Name);
 if(actual!=null){d.State=actual.State;d.Kind=actual.Kind;done=enable?actual.State=="Connected":actual.State=="Disconnected";if(done)break;}
 await Task.Delay(350);
 }while(timer.ElapsedMilliseconds<12000);
 msg=done?(enable?"Колонка подключена.":"Колонка отключена."):"Windows ещё не подтвердила изменение. Нажмите «Обновить».";
 }catch(Exception ex){msg=ex.Message;}
 finally{Busy(false);}
 hint.Text=msg;
 }
 async Task RepairPair(){
 if(busy)return;if(MessageBox.Show("Скажите: «Алиса, включи Bluetooth». После подтверждения нажмите ОК.","Поиск колонки",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
 Busy(true);try{
 string pair=Path.Combine(Base,"tools","BluetoothDevicePairing.exe");
 string raw=await Task.Run(()=>Run(pair,"discover --discovery-time 5"));
 var matches=new List<Match>();foreach(string row in raw.Split('\n')){var m=Regex.Match(row,@"^\|\s*\|\s*((?:[0-9a-fA-F]{2}:){5}[0-9a-fA-F]{2})\s*\|\s*([^|]*)\|\s*([^|]+)\|");if(m.Success)matches.Add(m);}
 if(matches.Count==0){MessageBox.Show("Колонка не найдена. Проверьте Bluetooth.");return;}
 using(var f=new ThemedDialog{Text="Восстановление пары",ClientSize=new Size(460,280),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=Bg,ForeColor=Ink}){
 var l=new Label{Text="Выберите только свою колонку. Старая пара будет удалена.",Location=new Point(16,12),Size=new Size(428,40)};
 var lb=new ListBox{Location=new Point(16,54),Size=new Size(428,156),BackColor=Card,ForeColor=Ink};
 foreach(var m in matches)lb.Items.Add(m.Groups[3].Value.Trim()+" · "+m.Groups[2].Value.Trim()+" · "+m.Groups[1].Value);
 var b=new Button{Text="Восстановить",DialogResult=DialogResult.OK,Location=new Point(270,226),Size=new Size(174,38),BackColor=Purple,ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Enabled=false};lb.SelectedIndexChanged+=(s,e)=>b.Enabled=lb.SelectedIndex>=0;f.Controls.AddRange(new Control[]{l,lb,b});
 if(f.ShowDialog(this)!=DialogResult.OK||lb.SelectedIndex<0)return;var m2=matches[lb.SelectedIndex];string mac=m2.Groups[1].Value, name=m2.Groups[3].Value.Trim(), st=m2.Groups[2].Value.Trim();
 if(MessageBox.Show("Пересоздать Bluetooth-пару для "+name+"?","Подтвердите",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes)return;
 await Task.Run(()=>{if(st=="Connected"||st=="Paired"){Run(pair,"unpair-by-mac --mac "+mac+" --type Bluetooth");System.Threading.Thread.Sleep(1200);}Run(pair,"pair-by-mac --mac "+mac+" --type Bluetooth");});
 MessageBox.Show("Сопряжение завершено. Выберите колонку и нажмите «Подключить».");
 }}catch(Exception ex){MessageBox.Show(ex.Message,"Alice Connect");}finally{Busy(false);}await RefreshList();
 }

 [STAThread] static void Main(string[] args){if(args.Length==1&&args[0]=="--self-test"){var l=Parse("NAME STATUS TYPE\nTest Speaker  Connected  Audio\nPhone  Disconnected  Other\nStation  Disconnected  Other");Environment.Exit(l.Count==2&&l[0].State=="Connected"?0:1);}Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);bool first;bool boot=Array.IndexOf(args,"--startup")>=0;using(activation=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,@"Local\AliceConnectActivate"))using(var gate=new System.Threading.Mutex(true,@"Local\AliceConnectInstance",out first)){if(!first){if(!boot)activation.Set();return;}try{Application.Run(new App(boot));}finally{gate.ReleaseMutex();}}}
}