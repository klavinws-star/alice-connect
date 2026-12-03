using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading.Tasks;
[assembly: System.Reflection.AssemblyVersion("1.4.1.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.4.1.0")]
class Setup:Form{
 [System.Runtime.InteropServices.DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);try{int light=1,caption=29|(25<<8)|(40<<16),text=249|(245<<8)|(255<<16),round=2;DwmSetWindowAttribute(Handle,20,ref light,4);DwmSetWindowAttribute(Handle,19,ref light,4);DwmSetWindowAttribute(Handle,35,ref caption,4);DwmSetWindowAttribute(Handle,36,ref text,4);DwmSetWindowAttribute(Handle,33,ref round,4);}catch{}} Label note; Button install; bool installed; CheckBox startMenu,desktop;
 static string Target=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Alice Connect");
 static string Shortcut=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"Alice Connect.lnk");
 Setup(){Text="Установка Alice Connect";ClientSize=new Size(490,355);StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;BackColor=Color.FromArgb(29,25,40);ForeColor=Color.FromArgb(249,245,255);Font=new Font("Segoe UI",10);Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 Controls.Add(new Label{Text="Alice Connect 1.4.1",Location=new Point(28,24),Size=new Size(430,30),Font=new Font("Segoe UI",12,FontStyle.Bold),ForeColor=Color.FromArgb(188,151,248)});
 Controls.Add(new Label{Text="Звук там, где вы.",Location=new Point(26,60),Size=new Size(430,50),Font=new Font("Segoe UI",25,FontStyle.Bold)});
 note=new Label{Text="Установим приложение в папку вашего пользователя. Выберите, где создать ярлыки. Права администратора не нужны.",Location=new Point(28,128),Size=new Size(430,80),ForeColor=Color.FromArgb(190,181,206)};Controls.Add(note); startMenu=new CheckBox{Text="Ярлык в меню «Пуск»",Checked=true,Location=new Point(28,209),Size=new Size(430,27)}; desktop=new CheckBox{Text="Ярлык на рабочем столе",Location=new Point(28,242),Size=new Size(430,27)};Controls.Add(startMenu);Controls.Add(desktop);
 install=new Button{Text="Установить",Location=new Point(28,285),Size=new Size(434,48),FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(145,108,222),ForeColor=Color.White,Font=new Font("Segoe UI",12,FontStyle.Bold)};install.FlatAppearance.BorderSize=0;Controls.Add(install);
 install.Click+=async(s,e)=>{if(installed){Process.Start(Path.Combine(Target,"AliceConnect.exe"));Close();return;}install.Enabled=false;note.Text="Устанавливаем…";try{bool menu=startMenu.Checked,desk=desktop.Checked;await Task.Run(()=>Install(menu,desk));startMenu.Enabled=desktop.Enabled=false;note.Text="Готово! Alice Connect установлен.";install.Text="Открыть Alice Connect";install.Enabled=true;installed=true;}catch(Exception ex){note.Text="Не удалось установить: "+ex.Message;install.Enabled=true;}};
 }
 static void Install(bool menu,bool desk){foreach(var process in Process.GetProcessesByName("AliceConnect")){using(process){try{if(string.Equals(process.MainModule.FileName,Path.Combine(Target,"AliceConnect.exe"),StringComparison.OrdinalIgnoreCase))throw new IOException("Alice Connect уже работает. Закройте приложение, включая трей, и повторите обновление. Настройки сохранятся.");}catch(System.ComponentModel.Win32Exception){}}}Directory.CreateDirectory(Target);using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip"))using(var archive=new ZipArchive(stream,ZipArchiveMode.Read)){foreach(var entry in archive.Entries){if(string.IsNullOrEmpty(entry.Name))continue;string dest=Path.GetFullPath(Path.Combine(Target,entry.FullName));if(!dest.StartsWith(Target+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new Exception("Invalid archive");Directory.CreateDirectory(Path.GetDirectoryName(dest));entry.ExtractToFile(dest,true);}}if(menu)CreateShortcut(Shortcut);if(desk)CreateShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"Alice Connect.lnk"));} static void CreateShortcut(string path){dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));dynamic link=shell.CreateShortcut(path);link.TargetPath=Path.Combine(Target,"AliceConnect.exe");link.WorkingDirectory=Target;link.Save();}
 [STAThread]static void Main(){Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new Setup());}
}