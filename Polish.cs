using System;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Web.Script.Serialization;

partial class App {
 Button hubButton,widgetButton;
 Label versionLabel;
 void InitPolish(){
 hubButton=B(T("Управление","Control center"),444,466,212,40,Card);
 ((Pill)hubButton).Glyph="grid";hubButton.Click+=(s,e)=>ShowHub();
 ((Pill)mediaButton).Glyph="music";((Pill)compactButton).Glyph="screen";
 widgetButton=B(T("Музыкальный виджет","Music widget"),32,454,382,35,Card);((Pill)widgetButton).Glyph="music";widgetButton.Click+=(s,e)=>{if(MusicWidgetVisible)musicWidget.Close();else ShowMusicWidget();UpdateWidgetButton();};versionLabel=L("v"+ReleaseVersion,32,520,382,22,9,Muted);versionLabel.TextAlign=ContentAlignment.MiddleLeft;
 var item=new ToolStripMenuItem(T("Центр управления","Control center"));item.Name="hub";item.Click+=(s,e)=>{if(!Visible){Show();Opacity=1;ShowInTaskbar=true;Activate();}ShowHub();};tray.ContextMenuStrip.Items.Insert(3,item);
 }
 void LayoutPolish(){
 if(hubButton==null)return;SuspendLayout();try{ResetCaptionOffset();AutoSize=false;MinimumSize=Size.Empty;MaximumSize=Size.Empty;
 // Keep the original controls alive so the connection logic and accessibility remain intact.
 scan.Visible=repair.Visible=settings.Visible=diagnosticButton.Visible=updateButton.Visible=quickButton.Visible=studioButton.Visible=false;
 hubButton.Text=T("Управление","Control center");compactButton.Text=compact?T("Полный вид","Full view"):T("Компактный вид","Compact view");
 mediaButton.Text=T("Медиаплеер","Media player");
 foreach(Control c in Controls){var l=c as Label;if(l==null)continue;if(l.Text=="Alice Connect"){l.Location=new Point(86,19);l.Size=new Size(326,50);if(l.Font.Size!=24){l.Font=new Font("Segoe UI",24,FontStyle.Bold);}}else if(l.Text==T("Подключение Яндекс Станции к ПК","Connect your Yandex Station to PC")){l.Visible=!compact;l.Location=new Point(32,79);l.Size=new Size(382,25);}else if(l.Text==T("ВЫБРАННОЕ УСТРОЙСТВО","SELECTED DEVICE")){l.Visible=!compact;l.Location=new Point(32,121);l.Size=new Size(382,22);}}
 list.Location=new Point(32,147);list.Size=new Size(382,45);
 state.Location=new Point(32,201);state.Size=new Size(382,30);
 on.Location=off.Location=new Point(32,241);on.Size=off.Size=new Size(314,52);preferences.Location=new Point(358,241);preferences.Size=new Size(56,52);
 volumeLabel.Location=new Point(32,312);volumeLabel.Size=new Size(172,30);volumeSlider.Location=new Point(201,310);volumeSlider.Size=new Size(213,32);
 hint.Location=new Point(32,350);hint.Size=new Size(382,36);
 if(compact){art.Visible=false;list.Location=new Point(32,86);state.Location=new Point(32,140);on.Location=off.Location=new Point(32,178);preferences.Location=new Point(358,178);volumeLabel.Location=new Point(32,246);volumeSlider.Location=new Point(201,244);hint.Location=new Point(32,282);hint.Size=new Size(382,32);mediaButton.Location=new Point(32,323);mediaButton.Size=new Size(185,40);hubButton.Location=new Point(229,323);hubButton.Size=new Size(185,40);compactButton.Location=new Point(32,375);compactButton.Size=new Size(382,35);versionLabel.Visible=false;ClientSize=new Size(446,426);}
 else{versionLabel.Visible=true;art.Visible=!HasWideScene;art.Location=new Point(444,16);art.Size=new Size(440,410);mediaButton.Location=new Point(32,406);mediaButton.Size=new Size(185,42);hubButton.Location=new Point(229,406);hubButton.Size=new Size(185,42);compactButton.Location=new Point(668,442);compactButton.Size=new Size(216,42);versionLabel.Location=new Point(32,462);ClientSize=new Size(900,506);}
 LayoutInlinePlayer();if(widgetButton!=null){widgetButton.Bounds=compact?new Rectangle(32,playerExpanded?539:418,382,35):new Rectangle(444,442,212,42);UpdateWidgetButton();}var target=compact?new Size(446,playerExpanded?589:467):new Size(900,506);FitCaption(target);SyncWideScene(); }finally{ResumeLayout(false);}Invalidate(true);
 }
 Pill HubTile(string title,string glyph,int x,int y,int w){var b=StudioPill(title,x,y,w,42);b.Glyph=glyph;return b;}
 async void ShowHub(){if(busy||dialogOpen)return;dialogOpen=true;int choice=0;
 try{using(var f=new ThemedDialog{Text=T("Центр управления","Control center"),ClientSize=new Size(620,520),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=Bg,ForeColor=Ink,Font=new Font("Segoe UI",11)}){
 var title=StudioLabel(T("Центр управления","Control center"),26,18,568,42);title.Font=new Font("Segoe UI Semibold",21);f.Controls.Add(title);
 var desc=StudioLabel(T("Всё для подключения, звука и внешнего вида.","Connection, sound and appearance in one place."),26,64,568,25);desc.ForeColor=Muted;f.Controls.Add(desc);
 string[] headers={T("ЗВУК И ВНЕШНИЙ ВИД","SOUND & APPEARANCE"),T("УСТРОЙСТВА","DEVICES"),T("ПРИЛОЖЕНИЕ","APPLICATION")};
 string[] names={T("Режимы и таймер","Modes and timer"),T("Быстрые действия","Quick actions"),T("Мини-виджет","Mini widget"),T("Персонализация","Appearance"),T("Обновить список","Refresh devices"),T("Восстановить пару","Repair pairing"),T("Настройки Bluetooth","Bluetooth settings"),T("Диагностика","Diagnostics"),T("Настройки приложения","App settings"),T("Проверить обновления","Check updates")};
 string[] glyphs={"clock","sound","screen","palette","refresh","link","bluetooth","info","gear","download"};
 int[] rows={0,0,1,1,2,2,3,3,4,4};int[] yy={126,178,276,328,426};
 for(int h=0;h<3;h++){var l=StudioLabel(headers[h],26,new[]{101,251,401}[h],568,20);l.ForeColor=Muted;l.Font=new Font("Segoe UI",9,FontStyle.Bold);f.Controls.Add(l);}
 for(int i=0;i<names.Length;i++){int index=i+1;var b=HubTile(names[i],glyphs[i],26+(i%2)*288,yy[rows[i]],280);b.Click+=(s,e)=>{choice=index;f.Close();};f.Controls.Add(b);}
 var note=StudioLabel("Alice Connect "+ReleaseVersion,26,482,568,22);note.ForeColor=Muted;f.Controls.Add(note);f.ShowDialog(this);
 }}finally{dialogOpen=false;}
 switch(choice){case 1:ShowStudio();break;case 2:ShowQuick();break;case 3:ShowMini();break;case 4:ShowAppearance();break;case 5:await RefreshList();break;case 6:await RepairPair();break;case 7:Process.Start("ms-settings:bluetooth");break;case 8:await ShowDiagnostics();break;case 9:ShowPrefs();break;case 10:await CheckUpdates();break;}
 }
 sealed class StepNumber:Control{
 readonly TextBox edit;readonly Button minus,plus;int min,max,value;bool changing;
 public decimal Value{get{int n;if(int.TryParse(edit.Text,out n))value=Math.Max(min,Math.Min(max,n));return value;}set{this.value=Math.Max(min,Math.Min(max,(int)value));changing=true;edit.Text=this.value.ToString();changing=false;Invalidate();}}
 public StepNumber(int lo,int hi,int n){min=lo;max=hi;SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);
 edit=new TextBox{BorderStyle=BorderStyle.None,BackColor=Surface,ForeColor=Ink,TextAlign=HorizontalAlignment.Center,Font=new Font("Segoe UI",11),MaxLength=3,AccessibleName="Value"};
 minus=new Pill{Text="−",Fill=Card,Ink=Ink,Font=new Font("Segoe UI",12,FontStyle.Bold),AccessibleName="Decrease"};
 plus=new Pill{Text="+",Fill=Card,Ink=Ink,Font=new Font("Segoe UI",12,FontStyle.Bold),AccessibleName="Increase"};
 minus.Click+=(s,e)=>Value=Value-1;plus.Click+=(s,e)=>Value=Value+1;
 edit.KeyPress+=(s,e)=>{if(!char.IsControl(e.KeyChar)&&!char.IsDigit(e.KeyChar))e.Handled=true;};
 edit.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Up){Value=Value+1;e.SuppressKeyPress=true;}else if(e.KeyCode==Keys.Down){Value=Value-1;e.SuppressKeyPress=true;}};
 edit.Validated+=(s,e)=>{if(!changing)Value=Value;};
 Controls.AddRange(new Control[]{minus,edit,plus});Value=n;Height=36;Width=130;
 }
 protected override void OnResize(EventArgs e){base.OnResize(e);if(edit==null)return;minus.Bounds=new Rectangle(2,2,30,Height-4);plus.Bounds=new Rectangle(Width-32,2,30,Height-4);edit.Bounds=new Rectangle(34,Math.Max(2,(Height-edit.PreferredHeight)/2),Math.Max(20,Width-68),edit.PreferredHeight);}
 protected override void OnPaintBackground(PaintEventArgs e){PaintControlBackdrop(e.Graphics,this);e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;using(var p=Round(new RectangleF(1,1,Width-2,Height-2),10)){using(var b=new SolidBrush(Surface))e.Graphics.FillPath(b,p);using(var pen=new Pen(dark?Color.FromArgb(59,50,78):Color.FromArgb(213,202,233)))e.Graphics.DrawPath(pen,p);}}
 }
 sealed class EventList:Control{
 string[] entries;int first;
 public EventList(string[] items){entries=items;first=0;SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.Selectable,true);TabStop=true;AccessibleName="Session history";}
 protected override void OnMouseDown(MouseEventArgs e){Focus();base.OnMouseDown(e);}
 protected override void OnMouseWheel(MouseEventArgs e){first=Math.Max(0,Math.Min(Math.Max(0,entries.Length-Math.Max(1,(Height-14)/34)),first+(e.Delta<0?1:-1)));Invalidate();base.OnMouseWheel(e);}
 protected override bool IsInputKey(Keys k){return k==Keys.Up||k==Keys.Down||base.IsInputKey(k);}
 protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode==Keys.Up||e.KeyCode==Keys.Down){first=Math.Max(0,Math.Min(Math.Max(0,entries.Length-Math.Max(1,(Height-14)/34)),first+(e.KeyCode==Keys.Down?1:-1)));Invalidate();e.Handled=true;}base.OnKeyDown(e);}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;PaintControlBackdrop(g,this);g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;using(var p=Round(new RectangleF(1,1,Width-2,Height-2),12)){using(var b=new SolidBrush(Surface))g.FillPath(b,p);using(var pen=new Pen(dark?Color.FromArgb(59,50,78):Color.FromArgb(213,202,233)))g.DrawPath(pen,p);}
 using(var dot=new SolidBrush(Purple))using(var time=new Font("Segoe UI",9))using(var body=new Font("Segoe UI",10)){
 if(entries.Length==0){TextRenderer.DrawText(g,"—",body,ClientRectangle,Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);return;}
 for(int j=first,y=7;j<entries.Length&&y+28<Height;j++,y+=34){string line=entries[j],stamp=line.Length>=8?line.Substring(0,8):"",msg=line.Length>10?line.Substring(10):line;Color mark=Purple;string low=msg.ToLowerInvariant();if(low.Contains("отключ")||low.Contains("disconnected"))mark=Muted;else if(low.Contains("подключено")||low.Contains("connected"))mark=Good;else if(low.Contains("ошибка")||low.Contains("error")||low.Contains("failed"))mark=dark?Color.FromArgb(240,149,152):Color.FromArgb(180,63,80);using(var eventDot=new SolidBrush(mark))g.FillEllipse(eventDot,13,y+12,7,7);TextRenderer.DrawText(g,stamp,time,new Rectangle(31,y,72,30),Muted,TextFormatFlags.VerticalCenter);TextRenderer.DrawText(g,msg,body,new Rectangle(110,y,Width-134,30),Ink,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);}
 int shown=Math.Max(1,(Height-14)/34);if(entries.Length>shown){float h=Math.Max(12,(Height-18)*shown/(float)entries.Length);float y=9+(Height-18-h)*first/(float)(entries.Length-shown);using(var bar=new SolidBrush(Muted))g.FillRectangle(bar,Width-7,y,3,h);}
 }}
 }
 public sealed class ReleaseItem{public string tag_name{get;set;}public bool prerelease{get;set;}public bool draft{get;set;}}
 static Version ParseRelease(string tag){Version v;return Version.TryParse((tag??"").TrimStart('v','V'),out v)?v:null;}
 static readonly object updateLock=new object(); static string cachedVersion; static DateTime cachedAt;
 static HttpWebRequest UpdateRequest(string url){var req=(HttpWebRequest)WebRequest.Create(url);req.UserAgent="AliceConnect/"+ReleaseVersion;req.Timeout=7000;req.ReadWriteTimeout=7000;return req;}
 static string FetchFeed(){var req=UpdateRequest("https://github.com/klavinws-star/alice-connect/releases.atom");req.Accept="application/atom+xml";using(var response=req.GetResponse())using(var stream=response.GetResponseStream())using(var reader=System.Xml.XmlReader.Create(stream,new System.Xml.XmlReaderSettings{DtdProcessing=System.Xml.DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=4000000})){var doc=new System.Xml.XmlDocument{XmlResolver=null};doc.Load(reader);var ns=new System.Xml.XmlNamespaceManager(doc.NameTable);ns.AddNamespace("a","http://www.w3.org/2005/Atom");Version best=null;foreach(System.Xml.XmlNode node in doc.SelectNodes("/a:feed/a:entry/a:id",ns)){string id=node.InnerText;int slash=id.LastIndexOf('/');var v=ParseRelease(slash>=0?id.Substring(slash+1):id);if(v!=null&&(best==null||v>best))best=v;}if(best==null)throw new Exception("No release found in GitHub feed");return best.ToString();}}
 static string FetchUpdate(){lock(updateLock){if(cachedVersion!=null&&DateTime.UtcNow-cachedAt<TimeSpan.FromMinutes(5))return cachedVersion;ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;string result;try{result=FetchFeed();}catch{var req=UpdateRequest("https://api.github.com/repos/klavinws-star/alice-connect/releases?per_page=30");req.Accept="application/vnd.github+json";using(var response=req.GetResponse())using(var reader=new StreamReader(response.GetResponseStream())){var releases=new JavaScriptSerializer().Deserialize<ReleaseItem[]>(reader.ReadToEnd());Version best=null;foreach(var r in releases){if(r.draft)continue;var v=ParseRelease(r.tag_name);if(v!=null&&(best==null||v>best))best=v;}if(best==null)throw new Exception("No release found");result=best.ToString();}}cachedVersion=result;cachedAt=DateTime.UtcNow;return result;}}
 void CheckUpdatePolished(){if(dialogOpen||busy)return;dialogOpen=true;try{
 using(var f=new ThemedDialog{Text=T("Обновления","Updates"),ClientSize=new Size(460,245),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=Bg,ForeColor=Ink}){
 var title=StudioLabel(T("Обновления Alice Connect","Alice Connect updates"),24,18,412,40);title.Font=new Font("Segoe UI Semibold",18);var version=StudioLabel(T("Установлено: ","Installed: ")+ReleaseVersion,24,64,412,24);version.ForeColor=Muted;
 var status=StudioLabel(T("Проверяем GitHub…","Checking GitHub…"),24,101,412,67);status.Font=new Font("Segoe UI",11);
 var link=StudioPill(T("Открыть релизы GitHub","Open GitHub releases"),24,182,412,40,true);link.Click+=(s,e)=>Process.Start("https://github.com/klavinws-star/alice-connect/releases");
 f.Controls.AddRange(new Control[]{title,version,status,link});
 f.Shown+=async(s,e)=>{try{var v=await Task.Run(()=>FetchUpdate());if(f.IsDisposed)return;bool newer=new Version(v)>new Version(ReleaseVersion);status.Text=newer?T("Доступна версия ","Available version ")+v:T("Установлена актуальная версия.","You have the latest version.");status.ForeColor=newer?Purple:Good;}catch(Exception ex){if(!f.IsDisposed){status.Text=T("Не удалось проверить обновления. Откройте релизы вручную.","Could not check updates. Open releases manually.");lastFailure=ex.Message;}}};
 f.ShowDialog(this);
 }}finally{dialogOpen=false;}}
}
