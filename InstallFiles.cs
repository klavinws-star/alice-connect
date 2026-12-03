using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using Microsoft.Win32;

internal static class InstallFiles {
 public static void CheckPath(string path) {
  if(Directory.Exists(path)&&(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException("Installation directory is a link. Choose a normal directory.");
 }
 public static void Replace(string target,Stream payload) {
  target=Path.GetFullPath(target).TrimEnd(Path.DirectorySeparatorChar);
  string parent=Path.GetDirectoryName(target);
  Directory.CreateDirectory(parent);CheckPath(target);
  string stage=target+".stage-"+Guid.NewGuid().ToString("N"),backup=target+".backup-"+Guid.NewGuid().ToString("N");
  Directory.CreateDirectory(stage);
  bool moved=false,done=false;
  try {
   using(var zip=new ZipArchive(payload,ZipArchiveMode.Read,true)) {
    foreach(var entry in zip.Entries) {
     if(string.IsNullOrEmpty(entry.Name))continue;
     string dest=Path.GetFullPath(Path.Combine(stage,entry.FullName));
     if(!dest.StartsWith(stage+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new IOException("Invalid archive path");
     Directory.CreateDirectory(Path.GetDirectoryName(dest));entry.ExtractToFile(dest,false);
    }
   }
   foreach(string item in new[]{"AliceConnect.exe","NAudio.dll","MediaSession.ps1","Uninstall.cmd","Uninstall.ps1","tools\\btaudio.exe","tools\\BluetoothDevicePairing.exe"})
    if(!File.Exists(Path.Combine(stage,item)))throw new IOException("Missing component: "+item);
   if(Directory.Exists(target)){Directory.Move(target,backup);moved=true;}
   Directory.Move(stage,target);done=true;
  } finally {
   if(!done&&moved&&!Directory.Exists(target))Directory.Move(backup,target);
   if(Directory.Exists(stage))try{Directory.Delete(stage,true);}catch{}
   if(done&&moved){
    // Retain a previous copy if it contains files not present in the new package.
    // Never delete arbitrary files or follow links.
    try{if(IsKnownTree(backup,backup,target))Directory.Delete(backup,true);}catch{}
   }
  }
 }
 static bool IsKnownTree(string dir,string root,string target){
  if((File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)return false;
  foreach(string file in Directory.GetFiles(dir)){
   if((File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)return false;
   if(!File.Exists(Path.Combine(target,file.Substring(root.Length+1))))return false;
  }
  foreach(string child in Directory.GetDirectories(dir))if(!IsKnownTree(child,root,target))return false;
  return true;
 }
 public static void RepairStartup(string target) {
  using(var k=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run",true)){
   if(k==null)return;string value=Convert.ToString(k.GetValue("AliceConnect",""));
   string exe=Path.Combine(target,"AliceConnect.exe");
   if(value.StartsWith("\""+exe+"\"",StringComparison.OrdinalIgnoreCase))k.SetValue("AliceConnect","\""+exe+"\" --startup");
  }
 }
}
