using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Diagnostics;
using Microsoft.Win32;

partial class App {
 readonly Queue<string> sessionEvents=new Queue<string>();
 DateTime connectedSince=DateTime.MinValue;
 DateTime lastObservation=DateTime.MinValue;
 string observedName="", observedState="";
 string lastFailure="";
 Button quickButton;
 bool pinned, resumePending;
 int beforeMute=50;
 static bool CanRecover(bool enabled,bool wanted,bool held,string current,string watched,string status,string kind,int attempts,DateTime now,DateTime after){
 return enabled&&wanted&&!held&&current==watched&&status=="Disconnected"&&kind=="Audio"&&attempts<3&&now>=after;
 }
 static bool ExtendedTest(){
 var now=DateTime.UtcNow;
 return CanRecover(true,true,false,"A","A","Disconnected","Audio",0,now,now)
 && !CanRecover(true,true,true,"A","A","Disconnected","Audio",0,now,now)
 && !CanRecover(true,true,false,"B","A","Disconnected","Audio",0,now,now)
 && !CanRecover(true,true,false,"A","A","Disconnected","Audio",3,now,now)
 && !CanRecover(true,true,false,"A","A","Unknown","Audio",0,now,now)
 && !CanRecover(true,true,false,"A","A","Disconnected","Audio",0,now,now.AddSeconds(1));
 }
 void EventLog(string msg){sessionEvents.Enqueue(DateTime.Now.ToString("HH:mm:ss")+"  "+msg);while(sessionEvents.Count>80)sessionEvents.Dequeue();}
 void RecordObservation(Device d){if(d==null)return;lastObservation=DateTime.UtcNow;if(observedName!=d.Name||observedState!=d.State){observedName=d.Name;observedState=d.State;connectedSince=d.State=="Connected"?DateTime.Now:DateTime.MinValue;EventLog(d.Name+" — "+(d.State=="Connected"?T("подключено","connected"):d.State=="Disconnected"?T("отключено","disconnected"):T("неизвестно","unknown")));}}
 string SessionAge(){if(connectedSince==DateTime.MinValue)return "—";var t=DateTime.Now-connectedSince;if(t<TimeSpan.Zero)t=TimeSpan.Zero;return ((int)t.TotalHours).ToString("00")+":"+t.Minutes.ToString("00")+":"+t.Seconds.ToString("00");}
 void InitQuick(){
 pinned=ReadFlag("Pinned");TopMost=pinned;KeyPreview=true;
 quickButton=B(T("Быстрые действия","Quick actions"),444,506,212,36,Card);quickButton.Click+=(s,e)=>ShowQuick();
 KeyDown+=async(s,e)=>{if(dialogOpen||busy)return;if(e.KeyCode==Keys.F5){e.SuppressKeyPress=true;await RefreshList();}else if(e.Control&&e.KeyCode==Keys.D){e.SuppressKeyPress=true;var d=list.SelectedItem as Device;if(d!=null)await Change(d.State!="Connected");}else if(e.Control&&e.KeyCode==Keys.Q){e.SuppressKeyPress=true;ShowQuick();}};
 try{SystemEvents.PowerModeChanged+=OnPower;FormClosed+=(s,e)=>{SystemEvents.PowerModeChanged-=OnPower;};}catch{}
 var m=tray.ContextMenuStrip;var q=new ToolStripMenuItem(T("Быстрые действия","Quick actions"));q.Name="quick";q.Click+=(s,e)=>{if(!Visible){Opacity=1;ShowInTaskbar=true;Show();WindowState=FormWindowState.Normal;}ShowQuick();};m.Items.Insert(3,q);
 }
 void OnPower(object s,PowerModeChangedEventArgs e){if(e.Mode!=PowerModes.Resume||IsDisposed||!IsHandleCreated)return;try{BeginInvoke((Action)(()=>{resumePending=true;retryAfter=DateTime.UtcNow.AddSeconds(6);EventLog(T("Выход из сна","Resumed from sleep"));}));}catch{}}
 void SetPinned(bool value){pinned=value;TopMost=value;SaveExtra("Pinned",value?"1":"0");}
 async Task RouteNow(){var d=list.SelectedItem as Device;if(d==null||d.State!="Connected")return;try{var e=await Task.Run(()=>WindowsAudio.Find(d.Name));if(e==null)throw new Exception(T("Нет однозначного аудиовыхода.","No unique audio output."));if(IsDisposed||list.SelectedItem!=d||d.State!="Connected")return;await Task.Run(()=>{if(!WindowsAudio.IsDefault(e.Id))WindowsAudio.SetDefault(e.Id);});EventLog(T("Колонка выбрана аудиовыходом","Speaker selected as output"));hint.Text=T("Колонка выбрана для вывода звука.","Speaker selected as audio output.");}catch(Exception ex){lastFailure=ex.Message;hint.Text=ex.Message;MessageBox.Show(this,ex.Message,"Alice Connect");}}
 async Task ToggleMute(){var d=list.SelectedItem as Device;if(d==null||d.State!="Connected"||audioAction||busy)return;audioAction=true;try{var ep=await Task.Run(()=>WindowsAudio.Find(d.Name));if(ep==null||IsDisposed||list.SelectedItem!=d||d.State!="Connected")return;int n=await Task.Run(()=>WindowsAudio.GetVolume(ep.Id));if(n>0)beforeMute=n;int target=n==0?Capped(beforeMute):0;await Ramp(ep.Id,target,180);await RefreshEndpoint(false);EventLog(target==0?T("Звук выключен","Muted"):T("Звук восстановлен","Sound restored"));}catch(Exception ex){lastFailure=ex.Message;hint.Text=ex.Message;}finally{audioAction=false;}}
 async void ShowQuick(){if(busy||dialogOpen)return;dialogOpen=true;try{using(var f=new ThemedDialog{Text=T("Быстрые действия","Quick actions"),ClientSize=new Size(500,500),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=Bg,ForeColor=Ink,Font=new Font("Segoe UI",10)}){
 var heading=new Label{Text=T("Управление звуком","Sound control"),Location=new Point(24,16),Size=new Size(452,37),Font=new Font("Segoe UI",20,FontStyle.Bold),BackColor=Color.Transparent};
 var d=list.SelectedItem as Device;bool connected=d!=null&&d.State=="Connected";
 var info=new Label{Text=T("Длительность сеанса: ","Session duration: ")+SessionAge(),Location=new Point(24,60),Size=new Size(452,24),ForeColor=Muted,BackColor=Color.Transparent};
 var output=new Pill{Text=T("Сделать колонку аудиовыходом","Use speaker as audio output"),Location=new Point(24,97),Size=new Size(452,41),Fill=Purple,Ink=Color.White,Enabled=connected};
 var mute=new Pill{Text=T("Выключить / вернуть звук","Mute / restore sound"),Location=new Point(24,146),Size=new Size(452,40),Fill=Card,Ink=Ink,Enabled=connected};
 var pin=new ChoiceButton{Text=T("Поверх остальных окон","Always on top"),Location=new Point(24,196),Size=new Size(452,34),Checked=pinned,BackColor=Color.Transparent};
 var logLabel=new Label{Text=T("История текущего сеанса","Current session history"),Location=new Point(24,244),Size=new Size(324,23),ForeColor=Muted,BackColor=Color.Transparent};
 var entries=sessionEvents.ToArray();Array.Reverse(entries);var log=new EventList(entries){Location=new Point(24,271),Size=new Size(452,144)};var copy=StudioPill(T("Копировать","Copy"),362,239,114,27);copy.Click+=(s,e)=>{if(entries.Length>0)try{Clipboard.SetText(string.Join(Environment.NewLine,entries));}catch{}};
 var keys=new Label{Text=T("F5 — обновить · Ctrl+D — подключить/отключить · Ctrl+Q — действия","F5 — refresh · Ctrl+D — connect/disconnect · Ctrl+Q — actions"),Location=new Point(24,432),Size=new Size(452,48),ForeColor=Muted,BackColor=Color.Transparent};
 int action=0;output.Click+=(s,e)=>{action=1;f.Close();};mute.Click+=(s,e)=>{action=2;f.Close();};pin.CheckedChanged+=(s,e)=>SetPinned(pin.Checked);
 f.Controls.AddRange(new Control[]{heading,info,output,mute,pin,logLabel,log,copy,keys});f.ShowDialog(this);if(action==1)await RouteNow();else if(action==2)await ToggleMute();
 }}finally{dialogOpen=false;}}
}
