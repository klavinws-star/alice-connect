using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32.SafeHandles;

// Per-widget high-resolution waitable timer. No global timer resolution changes.
internal sealed class FrameScheduler:IDisposable {
 [DllImport("kernel32.dll",SetLastError=true,CharSet=CharSet.Unicode)]
 static extern IntPtr CreateWaitableTimerEx(IntPtr attributes,string name,uint flags,uint access);
 [DllImport("kernel32.dll",SetLastError=true)]
 static extern bool SetWaitableTimer(IntPtr handle,ref long due,int period,IntPtr callback,IntPtr arg,bool resume);
 [DllImport("kernel32.dll")]static extern bool CancelWaitableTimer(IntPtr h);
 readonly EventWaitHandle wake;
 readonly ManualResetEvent stop=new ManualResetEvent(false);
 readonly Thread thread;
 readonly Control owner;readonly Action tick;
 int interval=22,pending,disposed;
 public FrameScheduler(Control owner,Action tick){
  this.owner=owner;this.tick=tick;
  IntPtr h=CreateWaitableTimerEx(IntPtr.Zero,null,2,0x1F0003);
  if(h==IntPtr.Zero){stop.Dispose();throw new NotSupportedException("High resolution timer unavailable");}
  wake=new EventWaitHandle(false,EventResetMode.AutoReset);
  wake.SafeWaitHandle=new SafeWaitHandle(h,true);
  thread=new Thread(Loop){IsBackground=true,Name="Alice frame scheduler"};
  thread.Start();
 }
 public int Interval{get{return Volatile.Read(ref interval);}set{Volatile.Write(ref interval,Math.Max(15,Math.Min(120,value)));}}
 void Loop(){
  try{
   var handles=new WaitHandle[]{stop,wake};
   while(Volatile.Read(ref disposed)==0){
    long due=-10000L*Interval;
    if(!SetWaitableTimer(wake.SafeWaitHandle.DangerousGetHandle(),ref due,0,IntPtr.Zero,IntPtr.Zero,false)){
     if(stop.WaitOne(Interval))break;
    }else if(WaitHandle.WaitAny(handles)==0)break;
    if(Volatile.Read(ref disposed)!=0||Interlocked.Exchange(ref pending,1)!=0)continue;
    try{owner.BeginInvoke((Action)(()=>{try{if(Volatile.Read(ref disposed)==0)tick();}finally{Interlocked.Exchange(ref pending,0);}}));}
    catch(InvalidOperationException){Interlocked.Exchange(ref pending,0);}
   }
  }finally{CancelWaitableTimer(wake.SafeWaitHandle.DangerousGetHandle());wake.Dispose();stop.Dispose();}
 }
 public void Dispose(){if(Interlocked.Exchange(ref disposed,1)!=0)return;try{stop.Set();}catch(ObjectDisposedException){}thread.Join(500);}
}
