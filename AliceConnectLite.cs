using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;
[assembly:System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly:System.Reflection.AssemblyFileVersion("1.0.0.0")]
internal static class Lite {
 static readonly string Root=Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
 static readonly string Key=@"Software\AliceConnectLite";
 static readonly string Tool=Path.Combine(Root,"tools","btaudio.exe");
 static Icon icon;
 static string Read(){using(var k=Registry.CurrentUser.OpenSubKey(Key))return k==null?"":Convert.ToString(k.GetValue("Device",""));}
 static void Save(string n){using(var k=Registry.CurrentUser.CreateSubKey(Key))k.SetValue("Device",n);}
 static string Run(string args,int timeout=12000){
  using(var p=new Process()){
   p.StartInfo=new ProcessStartInfo(Tool,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage)};
   p.Start();var output=p.StandardOutput.ReadToEndAsync();var errors=p.StandardError.ReadToEndAsync();if(!p.WaitForExit(timeout)){try{p.Kill();}catch{}throw new Exception("Windows не ответила вовремя.");}if(p.ExitCode!=0)throw new Exception("Bluetooth: код ошибки "+p.ExitCode);return output.GetAwaiter().GetResult();
  }
 }
 sealed class Device {public string Name,State;public override string ToString(){return Name;}}
 static Device[] List(){return Run("list --all",6000).Split('\n').Select(l=>Regex.Match(l.Trim(),@"^(.+?)\s{2,}(Connected|Disconnected|Unknown)\s+Audio$")).Where(m=>m.Success).Select(m=>new Device{Name=m.Groups[1].Value,State=m.Groups[2].Value}).ToArray();}
 static string Connect(string name,bool enable){using(var mutex=new Mutex(false,@"Local\AliceConnectLiteCommand")){bool acquired=false;try{try{acquired=mutex.WaitOne(0);}catch(AbandonedMutexException){acquired=true;}if(!acquired)throw new Exception("Другая команда уже выполняется.");return ChangeDevice(name,enable);}finally{if(acquired)mutex.ReleaseMutex();}}} static string ChangeDevice(string name,bool enable){
  if(string.IsNullOrWhiteSpace(name)||name.IndexOfAny(new[]{'"','\\','\r','\n','\0'})>=0)throw new Exception("Недопустимое имя колонки.");
  string target=enable?"Connected":"Disconnected";var d=List().FirstOrDefault(x=>x.Name==name);if(d==null)throw new Exception("Колонка не найдена. Проверьте Bluetooth.");
  if(d.State==target)return enable?"Колонка уже подключена":"Колонка уже отключена";
  string error=null;try{Run((enable?"connect ":"disconnect ")+"\""+name+"\"");}catch(Exception e){error=e.Message;}
  var clock=Stopwatch.StartNew();do{d=List().FirstOrDefault(x=>x.Name==name);if(d!=null&&d.State==target)return enable?"Колонка подключена":"Колонка отключена";Thread.Sleep(250);}while(clock.ElapsedMilliseconds<8000);
  throw new Exception(error??"Windows не подтвердила состояние колонки.");
 }
 static void Error(Exception e){MessageBox.Show(e.Message,"Alice Connect Lite",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
 [STAThread]static int Main(string[] args){
  Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  try{
   if(args.Contains("--self-test")){if(!File.Exists(Tool))return 2;List();return 0;}
   if(args.Contains("--forget")){Registry.CurrentUser.DeleteSubKeyTree(Key,false);return 0;}
   if(args.Contains("--tray")){bool first;using(var mutex=new Mutex(true,@"Local\AliceConnectLiteTray",out first)){if(!first)return 0;using(var ctx=new Tray())Application.Run(ctx);}return 0;}
   string name=Read();if(args.Contains("--choose")||name==""){using(var f=new Picker(name)){if(f.ShowDialog()!=DialogResult.OK)return 0;name=f.Selected;Save(name);}}
   bool enable=!args.Contains("--disconnect");
   using(var f=new ProgressForm(name,enable)){Application.Run(f);return f.Success?0:1;}
  }catch(Exception e){Error(e);return 1;}finally{if(icon!=null)icon.Dispose();}
 }
 sealed class Picker:Form {
  readonly ComboBox list;readonly Label status;readonly Button ok;
  public string Selected{get{return Convert.ToString(list.SelectedItem);}}
  public Picker(string name,bool justChoose=false){Text="Alice Connect Lite";Icon=icon;ClientSize=new Size(360,158);FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;StartPosition=FormStartPosition.CenterScreen;
   Font=new Font("Segoe UI",10);BackColor=Color.FromArgb(26,23,36);ForeColor=Color.White;
   var title=new Label{Text="Выберите колонку",Font=new Font("Segoe UI Semibold",16),Bounds=new Rectangle(16,12,328,32)};
   list=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Bounds=new Rectangle(18,54,324,30),BackColor=Color.FromArgb(42,35,57),ForeColor=Color.White};
   status=new Label{Text="Поиск сопряжённых устройств…",Bounds=new Rectangle(18,91,324,20),ForeColor=Color.FromArgb(202,193,221),Font=new Font("Segoe UI",9)};
   ok=new Button{Text=justChoose?"Выбрать":"Подключить",Bounds=new Rectangle(18,116,324,30),FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(125,87,185),ForeColor=Color.White,Enabled=false};ok.FlatAppearance.BorderSize=0;
   ok.Click+=(s,e)=>{DialogResult=DialogResult.OK;Close();};AcceptButton=ok;
   Controls.AddRange(new Control[]{title,list,status,ok});
   Shown+=async(s,e)=>{try{var devices=await Task.Run(()=>List());if(IsDisposed)return;foreach(var d in devices)list.Items.Add(d.Name);int i=list.Items.IndexOf(name);if(i<0)i=Array.FindIndex(devices,d=>Regex.IsMatch(d.Name,"яндекс|yandex|алиса|alice|станция|station",RegexOptions.IgnoreCase));if(devices.Length>0){list.SelectedIndex=i<0?0:i;status.Text="Колонка должна быть сопряжена с Windows.";ok.Enabled=true;}else status.Text="Сначала сопрягите колонку в Bluetooth Windows.";}catch(Exception ex){if(!IsDisposed)status.Text=ex.Message;}};
  }
 }
 sealed class ProgressForm:Form{
  public bool Success;readonly Label status;
  public ProgressForm(string name,bool enable){Text="Alice Connect Lite";Icon=icon;ClientSize=new Size(320,82);FormBorderStyle=FormBorderStyle.FixedToolWindow;StartPosition=FormStartPosition.CenterScreen;BackColor=Color.FromArgb(26,23,36);ForeColor=Color.White;
   var title=new Label{Text=name,Font=new Font("Segoe UI Semibold",13),Bounds=new Rectangle(16,10,288,30),AutoEllipsis=true};status=new Label{Text=enable?"Подключение…":"Отключение…",Font=new Font("Segoe UI",10),Bounds=new Rectangle(16,44,288,26),ForeColor=Color.FromArgb(202,193,221)};Controls.AddRange(new Control[]{title,status});
   Shown+=async(s,e)=>{try{string result=await Task.Run(()=>Connect(name,enable));if(IsDisposed)return;Success=true;status.Text=result;status.ForeColor=Color.FromArgb(128,223,174);await Task.Delay(750);if(!IsDisposed)Close();}catch(Exception ex){if(!IsDisposed){Error(ex);Close();}}};
  }
 }
 sealed class Tray:ApplicationContext{
  readonly NotifyIcon tray;readonly ContextMenuStrip menu;readonly ToolStripMenuItem connect,disconnect,choose,exit;bool busy;
  public Tray(){
   menu=new ContextMenuStrip{ShowImageMargin=false,Font=new Font("Segoe UI",10)};
   connect=new ToolStripMenuItem("Подключить");disconnect=new ToolStripMenuItem("Отключить");choose=new ToolStripMenuItem("Выбрать колонку");exit=new ToolStripMenuItem("Выход");
   menu.Items.AddRange(new ToolStripItem[]{connect,disconnect,new ToolStripSeparator(),choose,exit});
   tray=new NotifyIcon{Icon=icon,Text="Alice Connect Lite",ContextMenuStrip=menu,Visible=true};
   connect.Click+=async(s,e)=>await Change(true);disconnect.Click+=async(s,e)=>await Change(false);choose.Click+=(s,e)=>Select();exit.Click+=(s,e)=>{if(!busy)ExitThread();};
   tray.MouseClick+=async(s,e)=>{if(e.Button==MouseButtons.Left)await Change(true);};
  }
  void Select(){if(busy)return;using(var f=new Picker(Read(),true))if(f.ShowDialog()==DialogResult.OK)Save(f.Selected);}
  async Task Change(bool enable){if(busy)return;string name=Read();if(name==""){Select();name=Read();if(name=="")return;}busy=true;connect.Enabled=disconnect.Enabled=choose.Enabled=exit.Enabled=false;try{string result=await Task.Run(()=>Connect(name,enable));tray.ShowBalloonTip(1500,"Alice Connect Lite",result,ToolTipIcon.Info);}catch(Exception e){tray.ShowBalloonTip(3000,"Alice Connect Lite",e.Message,ToolTipIcon.Warning);}finally{busy=false;connect.Enabled=disconnect.Enabled=choose.Enabled=exit.Enabled=true;}}
  protected override void ExitThreadCore(){tray.Visible=false;tray.Dispose();menu.Dispose();base.ExitThreadCore();}
 }
}
