using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Net;
using System.Text.RegularExpressions;
using System.Management;

partial class App {
 const string ReleaseVersion="1.4.1";
 const string ReleaseUrl="https://github.com/klavinws-star/alice-connect/releases/latest";
 bool autoRecover,autoOutput,notify,compact,english,systemTheme,dialogOpen,refreshing,startupSequence;
 bool desiredConnection,previousConnected,knownConnection,manualHold;
 string lastDevice="",watchName="",endpointId="";
 int retries,volumeValue=-1;
 DateTime retryAfter=DateTime.MinValue;
 System.Windows.Forms.Timer monitorTimer;
 Button compactButton,diagnosticButton,updateButton;
 Label volumeLabel;
 SmoothSlider volumeSlider;
 ToolStripMenuItem trayConnect,trayDisconnect,trayRefresh;
 bool volumeLoading;
 static bool ReadFlag(string name){return ReadPref(name,"0")=="1";}
 void SaveExtra(string name,string value){using(var k=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(PrefKey))k.SetValue(name,value);}
 static bool SystemDark(){try{using(var k=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))return k!=null&&Convert.ToInt32(k.GetValue("AppsUseLightTheme",0))==0;}catch{return true;}}
 void LoadExtras(){autoRecover=ReadFlag("AutoRecover");autoOutput=ReadFlag("AutoOutput");notify=ReadFlag("Notify");compact=ReadFlag("Compact");english=ReadPref("Language","ru")=="en";systemTheme=ReadPref("Theme","dark")=="system";lastDevice=ReadPref("LastDevice",savedDevice);if(systemTheme)Palette(SystemDark());}
 string T(string ru,string en){return english?en:ru;}
 void InitExtras(){
 compactButton=B(T("Компактный вид","Compact view"),444,466,212,34,Card);compactButton.Click+=(s,e)=>{compact=!compact;SaveExtra("Compact",compact?"1":"0");LayoutExtras();};
 diagnosticButton=B(T("Диагностика","Diagnostics"),32,506,185,36,Card);diagnosticButton.Click+=async(s,e)=>await ShowDiagnostics();
 updateButton=B(T("Обновления","Updates"),229,506,185,36,Card);updateButton.Click+=async(s,e)=>await CheckUpdates();
 volumeLabel=L(T("Громкость колонки","Speaker volume"),32,463,175,26,10,Muted);
 volumeSlider=new SmoothSlider{Location=new Point(201,458),Size=new Size(213,32),Enabled=false,BackColor=Bg,AccessibleName=T("Громкость колонки","Speaker volume")};Controls.Add(volumeSlider);
 volumeSlider.Scroll+=(s,e)=>{if(volumeLoading||endpointId==""||busy||audioAction)return;try{int target=Capped(volumeSlider.Value);WindowsAudio.SetVolume(endpointId,target);volumeValue=target;if(volumeSlider.Value!=target)volumeSlider.Value=target;volumeLabel.Text=T("Громкость","Volume")+"  "+volumeValue+"%";}catch(Exception ex){hint.Text=ex.Message;}};
 InitQuick();InitStudio();InitV14();InitPolish();LayoutExtras();monitorTimer=new System.Windows.Forms.Timer{Interval=5000};monitorTimer.Tick+=async(s,e)=>await Monitor();monitorTimer.Start();
 FormClosed+=(s,e)=>{monitorTimer.Stop();monitorTimer.Dispose();};
 }
 void LayoutExtras(){SuspendLayout();art.Visible=!compact;studioButton.Location=compact?new Point(32,598):new Point(444,460);studioButton.Width=compact?382:440;quickButton.Location=compact?new Point(32,552):new Point(444,506);quickButton.Width=compact?382:212;compactButton.Location=compact?new Point(32,644):new Point(668,506);compactButton.Width=compact?382:216;compactButton.Text=compact?T("Полный вид","Full view"):T("Компактный вид","Compact view");ClientSize=new Size(compact?446:900,compact?692:560);LayoutV14();LayoutPolish();ResumeLayout();Invalidate(true);}
 void UpdateTray(){if(tray==null)return;var d=list.SelectedItem as Device;bool connected=d!=null&&d.State=="Connected";tray.Text=connected?"Alice Connect • "+T("Подключено","Connected"):"Alice Connect • "+T("Отключено","Disconnected");if(trayConnect!=null){trayConnect.Enabled=!busy&&d!=null&&d.Kind=="Audio"&&!connected;trayDisconnect.Enabled=!busy&&connected;trayRefresh.Enabled=!busy;} }
 void Notify(string msg){PlayConnectionSound();if(notify&&tray!=null&&tray.Visible&&mode=="tray")tray.ShowBalloonTip(2500,"Alice Connect",msg,ToolTipIcon.Info);}
 void SelectionChanged(){var d=list.SelectedItem as Device;if(!busy&&d!=null){lastDevice=d.Name;SaveExtra("LastDevice",lastDevice);watchName=d.Name;manualHold=false;desiredConnection=d.State=="Connected";previousConnected=desiredConnection;knownConnection=true;retries=0;endpointId="";if(volumeSlider!=null)volumeSlider.Enabled=false;}UpdateState();UpdateTray();}
 void RecordConnection(bool enable,Device d){watchName=d.Name;manualHold=!enable;desiredConnection=enable;retries=0;retryAfter=DateTime.UtcNow.AddSeconds(25);if(!enable)endpointId="";}
 void Observe(Device d){if(d==null)return;RecordObservation(d);bool connected=d.State=="Connected";if(watchName!=d.Name){watchName=d.Name;manualHold=false;desiredConnection=connected;knownConnection=false;retries=0;}if(knownConnection&&previousConnected!=connected){Notify(connected?T("Колонка подключена","Speaker connected"):T("Соединение с колонкой потеряно","Speaker disconnected"));}if(connected){if(!manualHold)desiredConnection=true;retries=0;}previousConnected=connected;knownConnection=true;}
 async Task RefreshEndpoint(bool route){var d=list.SelectedItem as Device;if(d==null||d.State!="Connected"){endpointId="";volumeSlider.Enabled=false;return;}string name=d.Name;try{var e=await Task.Run(()=>WindowsAudio.Find(name));if(IsDisposed||list.SelectedItem!=d||d.State!="Connected")return;if(e==null){endpointId="";volumeSlider.Enabled=false;return;}if(route&&autoOutput)await Task.Run(()=>{if(!WindowsAudio.IsDefault(e.Id))WindowsAudio.SetDefault(e.Id);});int n=await Task.Run(()=>WindowsAudio.GetVolume(e.Id));if(IsDisposed||list.SelectedItem!=d||d.State!="Connected")return;if(nightEnabled&&n>Capped(n)&&!audioAction&&list.SelectedItem==d){int capped=Capped(n);await Task.Run(()=>WindowsAudio.SetVolume(e.Id,capped));n=capped;}endpointId=e.Id;volumeValue=n;volumeLoading=true;if(!volumeSlider.Capture)volumeSlider.Value=Math.Max(0,Math.Min(100,n));volumeSlider.Enabled=!busy;volumeLabel.Text=T("Громкость","Volume")+"  "+n+"%";volumeLoading=false;}catch(Exception ex){if(IsDisposed||list.SelectedItem!=d)return;endpointId="";volumeSlider.Enabled=false;if(route)hint.Text=T("Не удалось выбрать аудиовыход: ","Audio output unavailable: ")+ex.Message;}}
 async Task Monitor(){if(IsDisposed||busy||dialogOpen||startupSequence||refreshing||audioAction)return;if(systemTheme&&dark!=SystemDark())ApplyTheme(SystemDark());if(!Visible&&mode!="tray")return;
 monitorTimer.Interval=Visible?5000:15000;if(resumePending){resumePending=false;await RefreshList();return;}refreshing=true;try{var d=list.SelectedItem as Device;if(d==null){refreshing=false;await RefreshList();return;}var all=await Task.Run(()=>Parse(Run(Audio,"list --all",3500)));if(IsDisposed||busy||dialogOpen||list.SelectedItem!=d)return;var current=all.Find(x=>x.Name==d.Name);if(current==null){d.State="Unknown";RecordObservation(d);endpointId="";volumeSlider.Enabled=false;UpdateState();UpdateTray();return;}d.State=current.State;d.Kind=current.Kind;Observe(d);UpdateState();UpdateTray();
 if(CanRecover(autoRecover,desiredConnection,manualHold,d.Name,watchName,d.State,d.Kind,retries,DateTime.UtcNow,retryAfter)){retries++;retryAfter=DateTime.UtcNow.AddSeconds(30);await Change(true,false);}
 else if(Visible||mini!=null||nightEnabled)await RefreshEndpoint(false);
 }catch(Exception ex){lastFailure=ex.Message;}finally{refreshing=false;}}
 async Task ShowDiagnostics(){if(busy||dialogOpen)return;dialogOpen=true;try{string report=await Task.Run(()=>{var b=new System.Text.StringBuilder();b.AppendLine("Alice Connect "+ReleaseVersion);b.AppendLine(T("Последняя ошибка: ","Last error: ")+(lastFailure==""?"—":lastFailure));try{using(var s=new ManagementObjectSearcher("SELECT Name,Status,ConfigManagerErrorCode FROM Win32_PnPEntity WHERE PNPClass='Bluetooth'"))using(var rows=s.Get()){int count=0;foreach(ManagementObject row in rows){count++;b.AppendLine(Convert.ToString(row["Name"])+" | "+Convert.ToString(row["Status"])+" | code "+Convert.ToString(row["ConfigManagerErrorCode"]));}if(count==0)b.AppendLine(T("Bluetooth-устройства не найдены.","No Bluetooth devices found."));}}catch(Exception ex){b.AppendLine(ex.Message);}b.AppendLine();try{b.AppendLine(Run(Audio,"list --all",5000));}catch(Exception ex){b.AppendLine(ex.Message);}b.AppendLine(T("Активные аудиовыходы:","Active audio outputs:"));try{foreach(var e in WindowsAudio.List())b.AppendLine(" • "+e.Name);}catch(Exception ex){b.AppendLine(ex.Message);}b.AppendLine();b.AppendLine(T("Код 0 — устройство работает; другие коды требуют проверки драйвера. Если колонка не появляется, проверьте режим Bluetooth и сопряжение. Отчёт не отправляется в интернет.","Code 0 means the device is working; other codes may indicate a driver issue. If the speaker is missing, check Bluetooth mode and pairing. This report is not uploaded."));return b.ToString();});using(var f=new ThemedDialog{Text=T("Диагностика Bluetooth","Bluetooth diagnostics"),ClientSize=new Size(620,440),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=Bg,ForeColor=Ink}){var box=new TextBox{Multiline=true,ReadOnly=true,BorderStyle=BorderStyle.None,ScrollBars=ScrollBars.Vertical,Location=new Point(24,22),Size=new Size(572,350),Font=new Font("Segoe UI",10),BackColor=Surface,ForeColor=Ink,Text=report};var copy=new Pill{Text=T("Копировать отчёт","Copy report"),Location=new Point(24,388),Size=new Size(572,35),Fill=Purple,Ink=Color.White};copy.Click+=(s,e)=>{try{Clipboard.SetText(report);}catch{}};f.Controls.AddRange(new Control[]{box,copy});f.ShowDialog(this);}}finally{dialogOpen=false;}}
 Task CheckUpdates(){CheckUpdatePolished();return Task.FromResult(0);}
 void RefreshLanguage(){
 if(on==null)return;on.Text=T("Подключить колонку","Connect speaker");off.Text=T("Отключить колонку","Disconnect speaker");scan.Text=T("Обновить","Refresh");repair.Text=T("Восстановить пару","Repair pairing");settings.Text=T("Настройки Bluetooth","Bluetooth settings");preferences.AccessibleName=T("Настройки приложения","App settings");list.AccessibleName=T("Выбранное Bluetooth-устройство","Selected Bluetooth device");
 foreach(Control c in Controls){var l=c as Label;if(l==null)continue;if(l.Text=="Подключение Яндекс Станции к ПК"||l.Text=="Connect your Yandex Station to PC")l.Text=T("Подключение Яндекс Станции к ПК","Connect your Yandex Station to PC");if(l.Text=="ВЫБРАННОЕ УСТРОЙСТВО"||l.Text=="SELECTED DEVICE")l.Text=T("ВЫБРАННОЕ УСТРОЙСТВО","SELECTED DEVICE");}
 studioButton.Text=T("Режимы и виджет","Modes and widget");mediaButton.Text=T("Медиаплеер","Media player");quickButton.Text=T("Быстрые действия","Quick actions");diagnosticButton.Text=T("Диагностика","Diagnostics");updateButton.Text=T("Обновления","Updates");volumeLabel.Text=T("Громкость","Volume")+(volumeValue>=0?"  "+volumeValue+"%":"");volumeSlider.AccessibleName=volumeLabel.Text;
 trayConnect.Text=T("Подключить","Connect");trayDisconnect.Text=T("Отключить","Disconnect");trayRefresh.Text=T("Обновить","Refresh");var menu=tray.ContextMenuStrip;foreach(ToolStripItem item in menu.Items){if(item.Name=="hub")item.Text=T("Центр управления","Control center");if(item.Name=="media")item.Text=T("Медиаплеер","Media player");if(item.Name=="studio")item.Text=T("Режимы и виджет","Modes and widget");if(item.Name=="quick")item.Text=T("Быстрые действия","Quick actions");if(item.Text=="Открыть Alice Connect"||item.Text=="Open Alice Connect")item.Text=T("Открыть Alice Connect","Open Alice Connect");if(item.Text=="Настройки"||item.Text=="Settings")item.Text=T("Настройки","Settings");if(item.Text=="Выход"||item.Text=="Exit")item.Text=T("Выход","Exit");}LayoutExtras();UpdateState();UpdateTray();}
}
