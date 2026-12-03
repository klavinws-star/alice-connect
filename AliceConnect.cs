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
 ComboBox list; Label state, hint; Button on,off,scan,settings,repair; bool busy;
 class Device{public string Name,State,Kind;public override string ToString(){return Name;}}
 static List<Device> Parse(string s){var result=new List<Device>();foreach(var line in s.Split('\n')){var m=Regex.Match(line.Trim(),@"^(.+?)\s{2,}(Connected|Disconnected|Unknown)\s+(Audio|Other)$");if(m.Success&&(m.Groups[3].Value=="Audio"||Regex.IsMatch(m.Groups[1].Value,"яндекс|yandex|алиса|alice|станция|station|лайт|light",RegexOptions.IgnoreCase)))result.Add(new Device{Name=m.Groups[1].Value,State=m.Groups[2].Value,Kind=m.Groups[3].Value});}return result;}
 static string Run(string exe,string args){using(var p=new Process()){p.StartInfo=new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage),StandardErrorEncoding=Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage)};p.Start();var o=p.StandardOutput.ReadToEndAsync();var e=p.StandardError.ReadToEndAsync();if(!p.WaitForExit(20000)){try{p.Kill();}catch{}throw new Exception("Превышено время ожидания.");}if(p.ExitCode!=0)throw new Exception("Windows отклонила запрос (код "+p.ExitCode+").");return o.GetAwaiter().GetResult();}}
 Label L(string t,int x,int y,int w,int h,int size,Color c,FontStyle f=FontStyle.Regular){var a=new Label{Text=t,Location=new Point(x,y),Size=new Size(w,h),Font=new Font("Segoe UI",size,f),ForeColor=c,BackColor=Color.Transparent};Controls.Add(a);return a;}
 static System.Drawing.Drawing2D.GraphicsPath Round(RectangleF r,float radius){var p=new System.Drawing.Drawing2D.GraphicsPath();float d=radius*2;p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;}
 class Pill:Button {
 public Color Fill,Ink; bool over;
 public Pill(){FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);}
 protected override void OnMouseEnter(EventArgs e){over=true;Invalidate();base.OnMouseEnter(e);}
 protected override void OnMouseLeave(EventArgs e){over=false;Invalidate();base.OnMouseLeave(e);}
 protected override void OnEnabledChanged(EventArgs e){Invalidate();base.OnEnabledChanged(e);}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;g.Clear(Parent.BackColor);Color c=Enabled?(over?ControlPaint.Light(Fill,.13f):Fill):Color.FromArgb(230,225,239);using(var p=Round(new RectangleF(1,1,Width-2,Height-2),Math.Min(Width,Height)/2f-1))using(var b=new SolidBrush(c))g.FillPath(b,p);TextRenderer.DrawText(g,Text,Font,ClientRectangle,Enabled?Ink:Color.FromArgb(151,144,164),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);if(Focused&&ShowFocusCues){using(var p=Round(new RectangleF(3,3,Width-6,Height-6),Math.Min(Width,Height)/2f-3))using(var pen=new Pen(Purple,1))g.DrawPath(pen,p);}}
 }
 class SpeakerArt:Control {
 public bool Connected;
 public SpeakerArt(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;g.Clear(Parent.BackColor);g.ScaleTransform(Width/360f,Height/220f);
 using(var p=Round(new RectangleF(0,0,360,220),30))using(var brush=new System.Drawing.Drawing2D.LinearGradientBrush(new RectangleF(0,0,360,220),Color.FromArgb(236,225,255),Color.FromArgb(249,231,236),25f)){g.FillPath(brush,p);g.SetClip(p);}
 using(var pen=new Pen(Color.FromArgb(205,187,232),1.2f)){g.DrawEllipse(pen,105,22,150,150);g.DrawEllipse(pen,86,3,188,188);g.DrawEllipse(pen,65,-18,230,230);}
 using(var b=new SolidBrush(Color.FromArgb(45,99,68,124)))g.FillEllipse(b,122,177,116,15);
 using(var p=Round(new RectangleF(127,41,106,140),37))using(var b=new System.Drawing.Drawing2D.LinearGradientBrush(new RectangleF(127,41,106,140),Color.FromArgb(174,142,237),Color.FromArgb(100,77,164),0f))g.FillPath(b,p);
 using(var p=Round(new RectangleF(135,91,90,80),23))using(var b=new SolidBrush(Color.FromArgb(34,255,255,255)))g.FillPath(b,p);
 using(var pen=new Pen(Color.FromArgb(62,244,238,255),1)){for(int y=99;y<=160;y+=5){int inset=y<110||y>153?13:6;g.DrawLine(pen,135+inset,y,225-inset,y);}}
 using(var b=new SolidBrush(Color.FromArgb(245,238,255)))g.FillEllipse(b,150,47,60,26);
 using(var pen=new Pen(Connected?Color.FromArgb(104,169,143):Color.FromArgb(157,122,227),3))g.DrawEllipse(pen,162,52,36,16);
 using(var b=new SolidBrush(Color.FromArgb(109,85,165)))g.FillEllipse(b,176,57,8,7);
 using(var p=Round(new RectangleF(247,153,95,37),18))using(var b=new SolidBrush(Color.FromArgb(246,242,255)))g.FillPath(b,p);
 using(var b=new SolidBrush(Connected?Color.FromArgb(61,148,114):Color.FromArgb(143,122,185)))g.FillEllipse(b,258,167,8,8);
 using(var f=new Font("Segoe UI",8,FontStyle.Bold))using(var b=new SolidBrush(Color.FromArgb(75,58,108)))g.DrawString(Connected?"ONLINE":"BLUETOOTH",f,b,271,164);
 }
 }
 SpeakerArt art;
 Button B(string t,int x,int y,int w,int h,Color c){var b=new Pill{Text=t,Location=new Point(x,y),Size=new Size(w,h),Fill=c,Ink=c==Purple?Color.White:Ink,Font=new Font("Segoe UI",10,FontStyle.Bold)};Controls.Add(b);return b;}
 App(){Text="Alice Connect";ClientSize=new Size(424,645);StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;BackColor=Bg;ForeColor=Ink;Font=new Font("Segoe UI",10);AutoScaleMode=AutoScaleMode.Dpi;DoubleBuffered=true;
 L("alice connect",30,19,364,42,23,Ink,FontStyle.Bold);
 L("Звук там, где вы.",32,62,360,27,11,Muted);
 art=new SpeakerArt{Location=new Point(32,101),Size=new Size(360,220)};Controls.Add(art);
 state=L("Проверяем устройства…",32,339,360,30,13,Ink,FontStyle.Bold);state.TextAlign=ContentAlignment.MiddleCenter;
 L("ВЫБРАННОЕ УСТРОЙСТВО",32,383,360,23,9,Muted,FontStyle.Bold);
 list=new ComboBox{Location=new Point(32,410),Size=new Size(360,36),DropDownStyle=ComboBoxStyle.DropDownList,BackColor=Color.White,ForeColor=Ink,FlatStyle=FlatStyle.Flat,Font=new Font("Segoe UI",12)};Controls.Add(list);list.SelectedIndexChanged+=(s,e)=>UpdateState();
 on=B("Подключить колонку",32,458,360,54,Purple);off=B("Отключить колонку",32,458,360,54,Card);off.Visible=false;
 scan=B("Обновить",32,523,123,40,Card);repair=B("Восстановить пару",165,523,227,40,Card);
 settings=B("Настройки Bluetooth  ›",32,573,360,34,Color.FromArgb(248,246,252));
 hint=L("Скажите: «Алиса, включи Bluetooth».",32,613,360,30,9,Muted);hint.TextAlign=ContentAlignment.TopCenter;
 scan.Click+=async(s,e)=>await RefreshList();on.Click+=async(s,e)=>await Change(true);off.Click+=async(s,e)=>await Change(false);settings.Click+=(s,e)=>Process.Start("ms-settings:bluetooth");repair.Click+=async(s,e)=>await RepairPair();Shown+=async(s,e)=>await RefreshList();}
 void Busy(bool b){busy=b;scan.Enabled=repair.Enabled=list.Enabled=!b;UpdateState();}
 void UpdateState(){var d=list.SelectedItem as Device;bool connected=d!=null&&d.State=="Connected";on.Visible=!connected;off.Visible=connected;on.Enabled=!busy&&d!=null&&d.Kind=="Audio"&&!connected;off.Enabled=!busy&&d!=null&&d.Kind=="Audio"&&connected;art.Connected=connected;art.Invalidate();if(busy){state.Text="Проверяем подключение…";state.ForeColor=Muted;return;}state.Text=d==null?"Устройство не найдено":connected?"●  Колонка подключена":d.Kind=="Other"?"Аудиопрофиль недоступен":"○  Не подключено";state.ForeColor=connected?Color.FromArgb(47,126,97):Ink;}
 async Task RefreshList(){if(busy)return;Busy(true);try{var prev=list.SelectedItem as Device;var items=await Task.Run(()=>Parse(Run(Audio,"list --all")));list.Items.Clear();foreach(var d in items)list.Items.Add(d);if(items.Count>0){int i=items.FindIndex(d=>prev!=null&&d.Name==prev.Name);if(i<0)i=items.FindIndex(d=>Regex.IsMatch(d.Name,"яндекс|yandex|алиса|alice|станция|station",RegexOptions.IgnoreCase));list.SelectedIndex=i<0?0:i;}hint.Text=items.Count==0?"Добавьте колонку в Bluetooth Windows.":"Выход звука можно выбрать в настройках Windows.";}catch(Exception ex){hint.Text=ex.Message;}finally{Busy(false);}}
 async Task Change(bool enable){var d=list.SelectedItem as Device;if(d==null||busy)return;Busy(true);string msg;try{if(d.Name.Contains("\"")||d.Name.Contains("\\")||d.Name.Contains("\r")||d.Name.Contains("\n"))throw new Exception("Недопустимое имя устройства.");await Task.Run(()=>Run(Audio,(enable?"connect ":"disconnect ")+"\""+d.Name+"\""));await Task.Delay(3500);msg="Запрос отправлен. Проверьте состояние."; }catch(Exception ex){msg=ex.Message;}finally{Busy(false);}await RefreshList();hint.Text=msg;}
 async Task RepairPair(){
 if(busy)return;if(MessageBox.Show("Скажите: «Алиса, включи Bluetooth». После подтверждения нажмите ОК.","Поиск колонки",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
 Busy(true);try{
 string pair=Path.Combine(Base,"tools","BluetoothDevicePairing.exe");
 string raw=await Task.Run(()=>Run(pair,"discover --discovery-time 5"));
 var matches=new List<Match>();foreach(string row in raw.Split('\n')){var m=Regex.Match(row,@"^\|\s*\|\s*((?:[0-9a-fA-F]{2}:){5}[0-9a-fA-F]{2})\s*\|\s*([^|]*)\|\s*([^|]+)\|");if(m.Success)matches.Add(m);}
 if(matches.Count==0){MessageBox.Show("Колонка не найдена. Проверьте Bluetooth.");return;}
 using(var f=new Form{Text="Восстановление пары",ClientSize=new Size(460,280),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=Bg,ForeColor=Ink}){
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

 [STAThread] static void Main(string[] args){if(args.Length==1&&args[0]=="--self-test"){var l=Parse("NAME STATUS TYPE\nTest Speaker  Connected  Audio\nPhone  Disconnected  Other\nStation  Disconnected  Other");Environment.Exit(l.Count==2&&l[0].State=="Connected"?0:1);}Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new App());}
}