// Installer for the small .NET Framework edition. No elevation or runtime bundle.
using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
[assembly:AssemblyVersion("1.1.0.0")]
[assembly:AssemblyFileVersion("1.1.0.0")]
internal sealed class LiteSetup:Form {
 static readonly string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Alice Connect Lite");
 static readonly string Reg=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\AliceConnectLite";
 static readonly string[] Files={"AliceConnectLite.exe","README.md","BluetoothAudioSwitch-LICENSE.txt","Uninstall-Lite.ps1"};
 static string Exe(string root){return Path.Combine(root,"AliceConnectLite.exe");}
 static void Check(string root){if(Directory.Exists(root)&&(File.GetAttributes(root)&FileAttributes.ReparsePoint)!=0)throw new IOException("Папка установки является ссылкой.");foreach(string n in Files){string p=Path.Combine(root,n);if(File.Exists(p)&&(File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)throw new IOException("Файл установки является ссылкой.");}}
 static void InstallPayload(string root){
  Check(root);Directory.CreateDirectory(root);
  var stage=Path.Combine(root,".setup-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(stage);
  var backup=Path.Combine(stage,"backup");Directory.CreateDirectory(backup);var done=new List<string>();
  try{
   using(var payload=Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip"))
   using(var zip=new ZipArchive(payload,ZipArchiveMode.Read)){
    foreach(string n in Files){var entry=zip.GetEntry(n);if(entry==null||entry.Length>2000000)throw new IOException("Ошибка комплекта: "+n);entry.ExtractToFile(Path.Combine(stage,n));}
   }
   if(FileVersionInfo.GetVersionInfo(Exe(stage)).FileVersion!="1.1.0.0")throw new IOException("Неверная версия.");
   foreach(string n in Files){
    string dst=Path.Combine(root,n);if(File.Exists(dst))File.Replace(Path.Combine(stage,n),dst,Path.Combine(backup,n));else File.Move(Path.Combine(stage,n),dst);
    done.Add(n);
   }
  }catch{for(int i=done.Count-1;i>=0;i--){string n=done[i],dst=Path.Combine(root,n),old=Path.Combine(backup,n);if(File.Exists(old))File.Replace(old,dst,null);else if(File.Exists(dst))File.Delete(dst);}throw;}
  finally{try{Directory.Delete(stage,true);}catch{}}
 }
 static void Shortcut(string folder,string name,string arg){
  string path=Path.Combine(folder,name+".lnk");object shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")),link=null;
  try{
   link=shell.GetType().InvokeMember("CreateShortcut",BindingFlags.InvokeMethod,null,shell,new object[]{path});var t=link.GetType();
   if(File.Exists(path)){string target=Convert.ToString(t.InvokeMember("TargetPath",BindingFlags.GetProperty,null,link,null));if(!String.Equals(target,Exe(Root),StringComparison.OrdinalIgnoreCase)&&!String.Equals(Path.GetFileName(target),"AliceConnectLite.exe",StringComparison.OrdinalIgnoreCase))throw new IOException("Ярлык уже используется другой программой: "+name);}
   Action<string,string> set=(k,v)=>t.InvokeMember(k,BindingFlags.SetProperty,null,link,new object[]{v});
   set("TargetPath",Exe(Root));set("Arguments",arg);set("WorkingDirectory",Root);set("IconLocation",Exe(Root)+",0");t.InvokeMember("Save",BindingFlags.InvokeMethod,null,link,null);
  }finally{if(link!=null)Marshal.FinalReleaseComObject(link);Marshal.FinalReleaseComObject(shell);}
 }
 static void Install(bool desktop,bool tray,bool menu){
  foreach(var p in Process.GetProcessesByName("AliceConnectLite"))using(p){try{if(String.Equals(p.MainModule.FileName,Exe(Root),StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Сначала выйдите из установленного Lite в трее.");}catch(System.ComponentModel.Win32Exception){}}
  InstallPayload(Root);
  using(var k=Registry.CurrentUser.CreateSubKey(Reg)){
   k.SetValue("DisplayName","Alice Connect Lite");k.SetValue("DisplayVersion","1.1.0");k.SetValue("Publisher","Alice Connect");k.SetValue("InstallLocation",Root);k.SetValue("DisplayIcon",Exe(Root));k.SetValue("NoModify",1,RegistryValueKind.DWord);k.SetValue("NoRepair",1,RegistryValueKind.DWord);
   k.SetValue("UninstallString","\""+Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),"WindowsPowerShell","v1.0","powershell.exe")+"\" -NoProfile -ExecutionPolicy Bypass -File \""+Path.Combine(Root,"Uninstall-Lite.ps1")+"\"");k.SetValue("QuietUninstallString",Convert.ToString(k.GetValue("UninstallString"))+" -Silent");
  }
  if(desktop)Shortcut(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"Alice Connect Lite — подключить","--connect");
  if(tray)Shortcut(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"Alice Connect Lite — трей","--tray");
  if(menu){var dir=Environment.GetFolderPath(Environment.SpecialFolder.Programs);Shortcut(dir,"Alice Connect Lite — подключить","--connect");Shortcut(dir,"Alice Connect Lite — трей","--tray");Shortcut(dir,"Alice Connect Lite — отключить","--disconnect");Shortcut(dir,"Alice Connect Lite — выбрать колонку","--choose");}
 }
 bool installed;readonly CheckBox desktop,tray,menu;readonly Button install;readonly Label status;
 Label LabelAt(string text,int x,int y,int w,int h,float font,bool heading=false){var l=new Label{Text=text,Bounds=new Rectangle(x,y,w,h),ForeColor=heading?Color.White:Color.FromArgb(196,187,214),Font=new Font(heading?"Segoe UI Semibold":"Segoe UI",font),BackColor=Color.Transparent};Controls.Add(l);return l;}
 CheckBox Option(string text,int y,bool enabled){var c=new CheckBox{Text=text,Bounds=new Rectangle(24,y,350,28),Checked=enabled,ForeColor=Color.White,Font=new Font("Segoe UI",10),BackColor=Color.Transparent};Controls.Add(c);return c;}
 public LiteSetup(){
  Text="Установка Alice Connect Lite";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);AutoScaleMode=AutoScaleMode.Dpi;ClientSize=new Size(400,326);FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;StartPosition=FormStartPosition.CenterScreen;BackColor=Color.FromArgb(28,23,39);DoubleBuffered=true;
  LabelAt("Alice Connect Lite",24,20,350,38,21,true);LabelAt("Только Bluetooth. Ничего лишнего.",24,65,350,28,10);
  desktop=Option("Ярлык подключения на рабочем столе",108,true);tray=Option("Отдельный ярлык для режима трея",145,true);menu=Option("Ярлыки в меню «Пуск»",182,true);
  status=LabelAt("Без автозапуска и прав администратора.",24,226,350,38,9);
  install=new Button{Text="Установить",Bounds=new Rectangle(24,277,352,34),FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(142,103,209),ForeColor=Color.White,Font=new Font("Segoe UI Semibold",11)};install.FlatAppearance.BorderSize=0;Controls.Add(install);AcceptButton=install;
  install.Click+=(s,e)=>{if(installed){Close();return;}install.Enabled=false;try{Install(desktop.Checked,tray.Checked,menu.Checked);status.Text="Установлено. Подключение доступно с ярлыка.";install.Text="Готово";install.Enabled=true;installed=true;desktop.Enabled=tray.Enabled=menu.Enabled=false;AcceptButton=install;}catch(Exception ex){status.Text=ex.Message;install.Enabled=true;}};
 }
 [STAThread]static int Main(string[] args){
  if(args.Contains("--self-test")){
   string root=Path.Combine(Path.GetDirectoryName(Application.ExecutablePath),"qa","install-"+Guid.NewGuid().ToString("N"));
   try{InstallPayload(root);File.WriteAllText(Path.Combine(root,"keep.txt"),"preserve");InstallPayload(root);if(File.ReadAllText(Path.Combine(root,"keep.txt"))!="preserve")return 3;return 0;}catch{return 2;}finally{try{Directory.Delete(root,true);}catch{}}
  }
  Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);using(var f=new LiteSetup())Application.Run(f);return 0;
 }
}
