using System;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Collections.Generic;

partial class App {
 bool nightEnabled, globalKeys, audioAction;
 int nightStart=22, nightEnd=7, nightLimit=30;
 DateTime sleepDue=DateTime.MinValue;
 string sleepDevice="";
 Form mini;
 Label miniStatus;
 Button miniToggle, miniMute;
 SmoothSlider miniVolume;
 Button studioButton;
 System.Windows.Forms.Timer studioTimer;
 readonly List<int> registeredKeys=new List<int>();
 [DllImport("user32.dll",SetLastError=true)] static extern bool RegisterHotKey(IntPtr hwnd,int id,uint modifiers,uint key);
 [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd,int id);
 static int Bounded(int v,int lo,int hi){return Math.Max(lo,Math.Min(hi,v));}
 int PrefInt(string key,int fallback,int lo,int hi){int v;return int.TryParse(ReadPref(key,""),out v)?Bounded(v,lo,hi):fallback;}
 static bool InNight(int hour,int start,int end){return start!=end&&(start<end?hour>=start&&hour<end:hour>=start||hour<end);}
 static int LimitVolume(int value,bool enabled,int hour,int start,int end,int cap){return Math.Min(Bounded(value,0,100),enabled&&InNight(hour,start,end)?Bounded(cap,0,100):100);}
 static bool StudioTest(){return InNight(23,22,7)&&InNight(6,22,7)&&!InNight(7,22,7)&&!InNight(22,22,22)&&InNight(13,9,17)&&!InNight(18,9,17)&&LimitVolume(90,true,23,22,7,30)==30&&LimitVolume(90,true,12,22,7,30)==90&&LimitVolume(-5,false,0,0,0,0)==0&&LimitVolume(10,true,23,22,7,30)==10;}
 int Capped(int n){return LimitVolume(n,nightEnabled,DateTime.Now.Hour,nightStart,nightEnd,nightLimit);}
 void LoadStudio(){nightEnabled=ReadFlag("NightEnabled");globalKeys=ReadFlag("GlobalKeys");nightStart=PrefInt("NightStart",22,0,23);nightEnd=PrefInt("NightEnd",7,0,23);nightLimit=PrefInt("NightLimit",30,0,100);}
 void InitStudio(){
 LoadStudio();studioButton=B(T("Режимы и виджет","Modes and widget"),444,466,212,34,Card);studioButton.Click+=(s,e)=>ShowStudio();
 var item=new ToolStripMenuItem(T("Режимы и виджет","Modes and widget"));item.Name="studio";item.Click+=(s,e)=>{if(!Visible){Opacity=1;ShowInTaskbar=true;Show();WindowState=FormWindowState.Normal;Activate();}ShowStudio();};tray.ContextMenuStrip.Items.Insert(4,item);
 studioTimer=new System.Windows.Forms.Timer{Interval=1000};studioTimer.Tick+=async(s,e)=>await StudioTick();studioTimer.Start();
 Shown+=(s,e)=>{if(previewRendering)return;if(globalKeys&&!SetHotkeys(true)){globalKeys=false;SaveExtra("GlobalKeys","0");EventLog(T("Горячие клавиши заняты","Hotkeys unavailable"));}};
 FormClosed+=(s,e)=>{studioTimer.Stop();studioTimer.Dispose();ClearHotkeys();if(mini!=null&&!mini.IsDisposed)mini.Close();};
 }
 void ClearHotkeys(){if(IsHandleCreated)foreach(int id in registeredKeys)UnregisterHotKey(Handle,id);registeredKeys.Clear();}
 bool SetHotkeys(bool enabled){ClearHotkeys();if(!enabled)return true;if(!IsHandleCreated)return false;
 uint mods=0x4000|0x0001|0x0002;Keys[] keys={Keys.A,Keys.M,Keys.Up,Keys.Down,Keys.W};
 for(int i=0;i<keys.Length;i++){int id=1300+i;if(!RegisterHotKey(Handle,id,mods,(uint)keys[i])){ClearHotkeys();return false;}registeredKeys.Add(id);}return true;}
 protected override void WndProc(ref Message m){if(m.Msg==0x0312){int id=m.WParam.ToInt32();if(registeredKeys.Contains(id)){if(!busy&&!dialogOpen&&!audioAction)HandleGlobal(id);return;}}base.WndProc(ref m);}
 async void HandleGlobal(int id){if(id==1304){ShowMini();return;}var d=list.SelectedItem as Device;if(d==null)return;if(id==1300){await Change(d.State!="Connected");return;}if(id==1301){await ToggleMute();return;}if(id==1302||id==1303)await ApplyVolumeDelta(id==1302?5:-5);}
 async Task ApplyVolumeDelta(int delta){await SetSpeakerVolume(null,delta);}
 async Task SetSpeakerVolume(int? value,int delta=0){if(audioAction||busy||IsDisposed||dialogOpen)return;var d=list.SelectedItem as Device;if(d==null||d.State!="Connected")return;audioAction=true;try{var e=await Task.Run(()=>WindowsAudio.Find(d.Name));if(e==null||IsDisposed||list.SelectedItem!=d||d.State!="Connected")return;int n=value.HasValue?value.Value:await Task.Run(()=>WindowsAudio.GetVolume(e.Id))+delta;if(IsDisposed||list.SelectedItem!=d||d.State!="Connected")return;n=Capped(n);await Ramp(e.Id,n,240);await RefreshEndpoint(false);UpdateMini();}catch(Exception ex){lastFailure=ex.Message;hint.Text=ex.Message;}finally{audioAction=false;}}
 void ArmSleep(int minutes){var d=list.SelectedItem as Device;if(d==null||d.State!="Connected"){MessageBox.Show(this,T("Сначала подключите колонку.","Connect the speaker first."),"Alice Connect");return;}sleepDevice=d.Name;sleepDue=DateTime.UtcNow.AddMinutes(minutes);EventLog(T("Таймер отключения: ","Sleep timer: ")+minutes+" min");}
 void CancelSleep(){sleepDue=DateTime.MinValue;sleepDevice="";EventLog(T("Таймер отменён","Sleep timer cancelled"));}
 string SleepText(){if(sleepDue==DateTime.MinValue)return T("Таймер выключен","Timer off");var left=sleepDue-DateTime.UtcNow;if(left<TimeSpan.Zero)left=TimeSpan.Zero;return T("Отключение через ","Disconnect in ")+((int)left.TotalMinutes).ToString("00")+":"+left.Seconds.ToString("00");}
 async Task StudioTick(){if(IsDisposed)return;UpdateMini();if(busy||refreshing||audioAction||startupSequence)return;await FadeTimerStep();if(IsDisposed||busy||audioAction)return;
 if(sleepDue!=DateTime.MinValue&&DateTime.UtcNow>=sleepDue){string target=sleepDevice;sleepDue=DateTime.MinValue;sleepDevice="";var d=list.SelectedItem as Device;if(d!=null&&d.Name==target){RecordConnection(false,d);if(d.State=="Connected"){EventLog(T("Таймер: отключение","Timer: disconnect"));await Change(false,false);}}else EventLog(T("Таймер отменён: устройство изменилось","Timer cancelled: device changed"));}
 }
 void ShowMini(){CreateMini(true);} void CreateMini(bool show){if(mini!=null&&!mini.IsDisposed){if(show){mini.Show();mini.Activate();peakTimer.Start();}return;}mini=new ThemedDialog{Text="Alice Connect",ClientSize=new Size(316,146),FormBorderStyle=FormBorderStyle.FixedToolWindow,StartPosition=FormStartPosition.Manual,ShowInTaskbar=false,TopMost=true,BackColor=Bg,ForeColor=Ink};var screen=Screen.FromControl(this).WorkingArea;mini.Location=new Point(screen.Right-338,screen.Bottom-184);
 var icon=new LiveSpeaker(this){Location=new Point(8,4),Size=new Size(64,62)};miniStatus=new Label{Location=new Point(71,13),Size=new Size(232,51),ForeColor=Ink,BackColor=Color.Transparent,Font=new Font("Segoe UI",10,FontStyle.Bold)};
 miniVolume=new SmoothSlider{Location=new Point(16,65),Size=new Size(284,28),Enabled=false,AccessibleName=T("Громкость","Volume")};miniVolume.Scroll+=(s,e)=>{if(audioAction||busy||dialogOpen||endpointId=="")return;try{int n=Capped(miniVolume.Value);WindowsAudio.SetVolume(endpointId,n);volumeValue=n;miniVolume.Value=n;volumeSlider.Value=n;volumeLabel.Text=T("Громкость","Volume")+"  "+n+"%";}catch(Exception ex){lastFailure=ex.Message;}};
 miniToggle=new Pill{Location=new Point(16,102),Size=new Size(181,32),Fill=Purple,Ink=Color.White,Text=T("Подключить","Connect")};miniToggle.Click+=async(s,e)=>{var d=list.SelectedItem as Device;if(d!=null)await Change(d.State!="Connected");UpdateMini();};
 miniMute=new Pill{Location=new Point(206,102),Size=new Size(94,32),Fill=Card,Ink=Ink,Text=T("Звук","Mute")};miniMute.Click+=async(s,e)=>{if(!busy&&!dialogOpen&&!audioAction)await ToggleMute();UpdateMini();};
 mini.Controls.AddRange(new Control[]{icon,miniStatus,miniVolume,miniToggle,miniMute});mini.FormClosed+=(s,e)=>{if(peakTimer!=null)peakTimer.Stop();mini=null;miniStatus=null;miniVolume=null;miniToggle=null;miniMute=null;};UpdateMini();if(show){mini.Show();peakTimer.Start();}}
 void UpdateMini(){if(mini==null||mini.IsDisposed)return;var d=list.SelectedItem as Device;bool connected=d!=null&&d.State=="Connected";miniStatus.Text=(d==null?T("Нет устройства","No device"):d.Name)+"\n"+(connected?T("Подключено","Connected"):T("Не подключено","Disconnected"));if(sleepDue!=DateTime.MinValue&&d!=null&&d.Name==sleepDevice)miniStatus.Text+=" · "+SleepText();miniStatus.ForeColor=connected?Good:Ink;miniToggle.Text=connected?T("Отключить","Disconnect"):T("Подключить","Connect");miniToggle.Enabled=!busy&&!dialogOpen&&!audioAction&&d!=null&&d.Kind=="Audio";miniMute.Enabled=connected&&!busy&&!dialogOpen&&!audioAction;miniVolume.Enabled=connected&&endpointId!=""&&!busy&&!dialogOpen;if(!miniVolume.Capture&&!audioAction&&volumeValue>=0)miniVolume.Value=volumeValue;((Pill)miniToggle).Fill=Purple;((Pill)miniMute).Fill=Card;((Pill)miniMute).Ink=Ink;mini.Invalidate(true);}
 NumericUpDown Number(int x,int y,int w,int min,int max,int value){return new NumericUpDown{Location=new Point(x,y),Size=new Size(w,30),Minimum=min,Maximum=max,Value=value,BackColor=Surface,ForeColor=Ink,Font=new Font("Segoe UI",11)};}
 Label StudioLabel(string text,int x,int y,int w,int h){return new Label{Text=text,Location=new Point(x,y),Size=new Size(w,h),BackColor=Color.Transparent,ForeColor=Ink,Font=new Font("Segoe UI",10)};}
 Pill StudioPill(string text,int x,int y,int w,int h,bool primary=false){return new Pill{Text=text,Location=new Point(x,y),Size=new Size(w,h),Fill=primary?Purple:Card,Ink=primary?Color.White:Ink,Font=new Font("Segoe UI",10,FontStyle.Bold)};}
 async void ShowStudio(){if(busy||dialogOpen||refreshing)return;dialogOpen=true;int profile=-1;bool openMini=false,appearance=false;try{using(var f=new ThemedDialog{Text=T("Режимы Alice Connect","Alice Connect modes"),ClientSize=new Size(640,490),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=Bg,ForeColor=Ink}){
 var title=StudioLabel(T("Ваш звук, ваши правила","Your sound, your rules"),24,16,590,40);title.Font=new Font("Segoe UI",20,FontStyle.Bold);
 var night=new ChoiceButton{Text=T("Ночной лимит громкости","Night volume limit"),Location=new Point(24,70),Size=new Size(592,34),Checked=nightEnabled,BackColor=Color.Transparent,ForeColor=Ink};
 var start=Number(24,135,90,0,23,nightStart);var end=Number(130,135,90,0,23,nightEnd);var cap=Number(236,135,90,0,100,nightLimit);
 var keys=new ChoiceButton{Text=T("Глобальные клавиши Ctrl+Alt","Global Ctrl+Alt shortcuts"),Location=new Point(24,185),Size=new Size(592,32),Checked=globalKeys,BackColor=Color.Transparent};
 var keyText=StudioLabel(T("A — связь · M — звук · ↑/↓ — громкость · W — виджет","A — connection · M — mute · ↑/↓ — volume · W — widget"),24,222,592,30);keyText.ForeColor=Muted;
 var profileLabel=StudioLabel(T("Профили громкости (не эквалайзер)","Volume presets (not equalizer)"),24,258,590,25);
 string[] labels={T("Работа 25%","Work 25%"),T("Музыка 50%","Music 50%"),T("Фильмы 65%","Movies 65%"),T("Игры 40%","Games 40%")};int[] levels={25,50,65,40};for(int i=0;i<4;i++){int level=levels[i];var b=StudioPill(labels[i],24+i*149,287,141,34);b.Click+=(s,e)=>{profile=level;f.Close();};f.Controls.Add(b);}
 var minutes=Number(24,368,90,1,480,30);var timer=StudioPill(T("Запустить таймер","Start timer"),130,366,220,36);var cancel=StudioPill(T("Отменить","Cancel"),366,366,110,36);var sleep=StudioLabel(SleepText(),24,336,592,25);var countdown=new System.Windows.Forms.Timer{Interval=1000};countdown.Tick+=(s,e)=>sleep.Text=SleepText();countdown.Start();f.FormClosed+=(s,e)=>{countdown.Stop();countdown.Dispose();};timer.Click+=(s,e)=>{ArmSleep((int)minutes.Value);sleep.Text=SleepText();};cancel.Click+=(s,e)=>{CancelSleep();sleep.Text=SleepText();};
 var personalize=StudioPill(T("Персонализация","Personalization"),342,135,274,30);personalize.Click+=(s,e)=>{appearance=true;f.Close();};f.Controls.Add(personalize);var widget=StudioPill(T("Открыть мини-виджет","Open mini widget"),24,432,285,40);widget.Click+=(s,e)=>{openMini=true;f.Close();};var save=StudioPill(T("Сохранить режимы","Save modes"),325,432,291,40,true);
 save.Click+=(s,e)=>{if(night.Checked&&start.Value==end.Value){MessageBox.Show(f,T("Начало и конец должны отличаться.","Start and end must differ."));return;}if(!SetHotkeys(keys.Checked)){globalKeys=false;SaveExtra("GlobalKeys","0");keys.Checked=false;MessageBox.Show(f,T("Горячие клавиши заняты другим приложением. Они отключены.","Hotkeys are already in use. They have been disabled."));return;}globalKeys=keys.Checked;nightEnabled=night.Checked;nightStart=(int)start.Value;nightEnd=(int)end.Value;nightLimit=(int)cap.Value;SaveExtra("GlobalKeys",globalKeys?"1":"0");SaveExtra("NightEnabled",nightEnabled?"1":"0");SaveExtra("NightStart",nightStart.ToString());SaveExtra("NightEnd",nightEnd.ToString());SaveExtra("NightLimit",nightLimit.ToString());f.Close();};
 f.Controls.AddRange(new Control[]{title,night,StudioLabel(T("С (час)","From (hour)"),24,109,90,22),StudioLabel(T("До (час)","Until (hour)"),130,109,90,22),StudioLabel(T("Макс. %","Max %"),236,109,100,22),start,end,cap,keys,keyText,profileLabel,minutes,timer,cancel,sleep,widget,save});f.ShowDialog(this);}}finally{dialogOpen=false;}if(profile>=0)await SetSpeakerVolume(profile);if(openMini)ShowMini();if(appearance)ShowAppearance();}
}
