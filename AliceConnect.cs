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
 static Color Bg=Color.FromArgb(22,22,32), Card=Color.FromArgb(38,38,53), Purple=Color.FromArgb(116,84,232), Muted=Color.FromArgb(181,177,200);
 ComboBox list; Label state, hint; Button on,off,scan,settings,repair; bool busy;
 class Device{public string Name,State,Kind;public override string ToString(){return Name;}}
 static List<Device> Parse(string s){var result=new List<Device>();foreach(var line in s.Split('\n')){var m=Regex.Match(line.Trim(),@"^(.+?)\s{2,}(Connected|Disconnected|Unknown)\s+(Audio|Other)$");if(m.Success&&(m.Groups[3].Value=="Audio"||Regex.IsMatch(m.Groups[1].Value,"яндекс|yandex|алиса|alice|станция|station|лайт|light",RegexOptions.IgnoreCase)))result.Add(new Device{Name=m.Groups[1].Value,State=m.Groups[2].Value,Kind=m.Groups[3].Value});}return result;}
 static string Run(string exe,string args){using(var p=new Process()){p.StartInfo=new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage),StandardErrorEncoding=Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage)};p.Start();var o=p.StandardOutput.ReadToEndAsync();var e=p.StandardError.ReadToEndAsync();if(!p.WaitForExit(20000)){try{p.Kill();}catch{}throw new Exception("Превышено время ожидания.");}if(p.ExitCode!=0)throw new Exception("Windows отклонила запрос (код "+p.ExitCode+").");return o.GetAwaiter().GetResult();}}
 Label L(string t,int x,int y,int w,int h,int size,Color c,FontStyle f=FontStyle.Regular){var a=new Label{Text=t,Location=new Point(x,y),Size=new Size(w,h),Font=new Font("Segoe UI",size,f),ForeColor=c};Controls.Add(a);return a;}
 Button B(string t,int x,int y,int w,int h,Color c){var b=new Button{Text=t,Location=new Point(x,y),Size=new Size(w,h),BackColor=c,ForeColor=Color.White,Font=new Font("Segoe UI",10,FontStyle.Bold),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};b.FlatAppearance.BorderSize=0;Controls.Add(b);return b;}
 App(){Text="Alice Connect";ClientSize=new Size(500,470);StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;BackColor=Bg;ForeColor=Color.White;Font=new Font("Segoe UI",10);AutoScaleMode=AutoScaleMode.Dpi;
 L("ALICE  /  CONNECT",28,22,444,25,10,Color.FromArgb(170,147,255),FontStyle.Bold);
 L("Колонка рядом.",26,54,450,50,27,Color.White,FontStyle.Bold);
 L("Bluetooth-аудио без лишних действий.",28,109,444,35,11,Muted);
 L("УСТРОЙСТВО",28,151,444,23,9,Muted,FontStyle.Bold);
 list=new ComboBox{Location=new Point(28,179),Size=new Size(444,36),DropDownStyle=ComboBoxStyle.DropDownList,BackColor=Card,ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Font=new Font("Segoe UI",12)};Controls.Add(list);list.SelectedIndexChanged+=(s,e)=>UpdateState();
 state=L("Проверяем устройства…",28,226,444,35,14,Color.White,FontStyle.Bold);
 on=B("Подключить",28,274,215,48,Purple);off=B("Отключить",255,274,217,48,Card);
 scan=B("Обновить",28,334,138,39,Card);repair=B("Восстановить пару",174,334,298,39,Card);
 settings=B("Настройки Bluetooth",28,384,444,39,Card);
 hint=L("Скажите: «Алиса, включи Bluetooth».",28,433,444,36,9,Muted);
 scan.Click+=async(s,e)=>await RefreshList();on.Click+=async(s,e)=>await Change(true);off.Click+=async(s,e)=>await Change(false);settings.Click+=(s,e)=>Process.Start("ms-settings:bluetooth");repair.Click+=async(s,e)=>await RepairPair();Shown+=async(s,e)=>await RefreshList();}
 void Busy(bool b){busy=b;scan.Enabled=repair.Enabled=list.Enabled=!b;UpdateState();}
 void UpdateState(){var d=list.SelectedItem as Device;on.Enabled=!busy&&d!=null&&d.Kind=="Audio"&&d.State!="Connected";off.Enabled=!busy&&d!=null&&d.Kind=="Audio"&&d.State=="Connected";if(busy)return;state.Text=d==null?"Устройство не найдено":d.State=="Connected"?"●  Подключено":d.Kind=="Other"?"Аудиопрофиль недоступен":"○  Не подключено";state.ForeColor=d!=null&&d.State=="Connected"?Color.FromArgb(110,218,175):Color.White;}
 async Task RefreshList(){if(busy)return;Busy(true);try{var prev=list.SelectedItem as Device;var items=await Task.Run(()=>Parse(Run(Audio,"list --all")));list.Items.Clear();foreach(var d in items)list.Items.Add(d);if(items.Count>0){int i=items.FindIndex(d=>prev!=null&&d.Name==prev.Name);if(i<0)i=items.FindIndex(d=>Regex.IsMatch(d.Name,"яндекс|yandex|алиса|alice|станция|station",RegexOptions.IgnoreCase));list.SelectedIndex=i<0?0:i;}hint.Text=items.Count==0?"Добавьте колонку в Bluetooth Windows.":"Выход звука можно выбрать в настройках Windows.";}catch(Exception ex){hint.Text=ex.Message;}finally{Busy(false);}}
 async Task Change(bool enable){var d=list.SelectedItem as Device;if(d==null||busy)return;Busy(true);string msg;try{if(d.Name.Contains("\"")||d.Name.Contains("\\")||d.Name.Contains("\r")||d.Name.Contains("\n"))throw new Exception("Недопустимое имя устройства.");await Task.Run(()=>Run(Audio,(enable?"connect ":"disconnect ")+"\""+d.Name+"\""));await Task.Delay(3500);msg="Запрос отправлен. Проверьте состояние."; }catch(Exception ex){msg=ex.Message;}finally{Busy(false);}await RefreshList();hint.Text=msg;}
 async Task RepairPair(){
 if(busy)return;if(MessageBox.Show("Скажите: «Алиса, включи Bluetooth». После подтверждения нажмите ОК.","Поиск колонки",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
 Busy(true);try{
 string pair=Path.Combine(Base,"tools","BluetoothDevicePairing.exe");
 string raw=await Task.Run(()=>Run(pair,"discover --discovery-time 5"));
 var matches=new List<Match>();foreach(string row in raw.Split('\n')){var m=Regex.Match(row,@"^\|\s*\|\s*((?:[0-9a-fA-F]{2}:){5}[0-9a-fA-F]{2})\s*\|\s*([^|]*)\|\s*([^|]+)\|");if(m.Success)matches.Add(m);}
 if(matches.Count==0){MessageBox.Show("Колонка не найдена. Проверьте Bluetooth.");return;}
 using(var f=new Form{Text="Восстановление пары",ClientSize=new Size(460,280),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=Bg,ForeColor=Color.White}){
 var l=new Label{Text="Выберите только свою колонку. Старая пара будет удалена.",Location=new Point(16,12),Size=new Size(428,40)};
 var lb=new ListBox{Location=new Point(16,54),Size=new Size(428,156),BackColor=Card,ForeColor=Color.White};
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