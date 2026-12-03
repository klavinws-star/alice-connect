using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
partial class App {
 readonly object mediaWorkerLock=new object();
 Process mediaWorker;
 bool mediaWorkerClosing; volatile bool mediaWorkerWanted;
 void PauseMediaWorker(){mediaWorkerWanted=false;Task.Run(()=>{lock(mediaWorkerLock){if(!mediaWorkerWanted)StopMediaWorker();}});} void CloseMediaWorker(){lock(mediaWorkerLock){mediaWorkerClosing=true;StopMediaWorker();}}
 void StopMediaWorker(){
  var p=mediaWorker;mediaWorker=null;if(p==null)return;
  try{if(!p.HasExited){p.StandardInput.WriteLine("exit");p.StandardInput.Flush();if(!p.WaitForExit(300))p.Kill();}}catch{}finally{p.Dispose();}
 }
 MediaInfo ReadMediaPersistent(string action){
  lock(mediaWorkerLock){
   if(mediaWorkerClosing)throw new ObjectDisposedException("Media worker");
   for(int attempt=0;attempt<2;attempt++){
    try{
     if(mediaWorker==null||mediaWorker.HasExited){
      StopMediaWorker();string script=Path.Combine(Base,"MediaSession.ps1");
      var info=new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),"WindowsPowerShell","v1.0","powershell.exe"),"-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \""+script+"\" -Worker"){
       UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8
      };
      mediaWorker=Process.Start(info);mediaWorker.ErrorDataReceived+=(s,e)=>{};mediaWorker.BeginErrorReadLine();
     }
     mediaWorker.StandardInput.WriteLine(action);mediaWorker.StandardInput.Flush();
     var line=mediaWorker.StandardOutput.ReadLineAsync();
     if(!line.Wait(7000)||string.IsNullOrEmpty(line.Result))throw new IOException("Media worker unavailable");
     return new JavaScriptSerializer{MaxJsonLength=2100000}.Deserialize<MediaInfo>(line.Result);
    }catch{StopMediaWorker();if(action!="status"||attempt==1)throw;}
   }
   throw new IOException("Media worker unavailable");
  }
 }
}
