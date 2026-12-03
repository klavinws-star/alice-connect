using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading.Tasks;
class Setup:Form{
 [System.Runtime.InteropServices.DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);try{int light=0,caption=248|(246<<8)|(252<<16),text=48|(38<<8)|(66<<16),round=2;DwmSetWindowAttribute(Handle,20,ref light,4);DwmSetWindowAttribute(Handle,19,ref light,4);DwmSetWindowAttribute(Handle,35,ref caption,4);DwmSetWindowAttribute(Handle,36,ref text,4);DwmSetWindowAttribute(Handle,33,ref round,4);}catch{}} Label note; Button install; bool installed;
 static string Target=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Alice Connect");
 static string Shortcut=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"Alice Connect.lnk");
 Setup(){Text="Установка Alice Connect";ClientSize=new Size(490,300);StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;BackColor=Color.FromArgb(248,246,252);ForeColor=Color.FromArgb(48,38,66);Font=new Font("Segoe UI",10);Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 Controls.Add(new Label{Text="alice connect",Location=new Point(28,24),Size=new Size(430,30),Font=new Font("Segoe UI",12,FontStyle.Bold),ForeColor=Color.FromArgb(113,81,191)});
 Controls.Add(new Label{Text="Звук там, где вы.",Location=new Point(26,60),Size=new Size(430,50),Font=new Font("Segoe UI",25,FontStyle.Bold)});
 note=new Label{Text="Установим приложение в папку вашего пользователя и добавим ярлык в меню «Пуск». Права администратора не нужны.",Location=new Point(28,128),Size=new Size(430,80),ForeColor=Color.FromArgb(111,102,128)};Controls.Add(note);
 install=new Button{Text="Установить",Location=new Point(28,224),Size=new Size(434,48),FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(113,81,191),ForeColor=Color.White,Font=new Font("Segoe UI",12,FontStyle.Bold)};install.FlatAppearance.BorderSize=0;Controls.Add(install);
 install.Click+=async(s,e)=>{if(installed){Process.Start(Path.Combine(Target,"AliceConnect.exe"));Close();return;}install.Enabled=false;note.Text="Устанавливаем…";try{await Task.Run(()=>Install());note.Text="Готово! Alice Connect установлен.";install.Text="Открыть Alice Connect";install.Enabled=true;installed=true;}catch(Exception ex){note.Text="Не удалось установить: "+ex.Message;install.Enabled=true;}};
 }
 static void Install(){Directory.CreateDirectory(Target);using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip"))using(var archive=new ZipArchive(stream,ZipArchiveMode.Read)){foreach(var entry in archive.Entries){if(string.IsNullOrEmpty(entry.Name))continue;string dest=Path.GetFullPath(Path.Combine(Target,entry.FullName));if(!dest.StartsWith(Target+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new Exception("Invalid archive");Directory.CreateDirectory(Path.GetDirectoryName(dest));entry.ExtractToFile(dest,true);}}dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));dynamic link=shell.CreateShortcut(Shortcut);link.TargetPath=Path.Combine(Target,"AliceConnect.exe");link.WorkingDirectory=Target;link.Save();}
 [STAThread]static void Main(){Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new Setup());}
}