using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;

internal static class WindowsAudio {
 [ComImport,Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")] class Policy {}
 [ComImport,Guid("F8679F50-850A-41CF-9C72-430F290290C8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IPolicy {
 void GetMixFormat();void GetDeviceFormat();void ResetDeviceFormat();void SetDeviceFormat();void GetProcessingPeriod();void SetProcessingPeriod();void GetShareMode();void SetShareMode();void GetPropertyValue();void SetPropertyValue();
 void SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)]string id,int role);
 }
 public sealed class Endpoint{public string Name,Id;}
 public static List<Endpoint> List(){
  var list=new List<Endpoint>();using(var e=new MMDeviceEnumerator()){
   foreach(var d in e.EnumerateAudioEndPoints(DataFlow.Render,DeviceState.Active))using(d){list.Add(new Endpoint{Name=d.FriendlyName,Id=d.ID});}
  }return list;
 }
 public static Endpoint Find(string name){
  if(string.IsNullOrWhiteSpace(name))return null;var all=List();
  var exact=all.FindAll(x=>string.Equals(x.Name,name,StringComparison.OrdinalIgnoreCase));if(exact.Count==1)return exact[0];
  var matches=all.FindAll(x=>x.Name!=null&&x.Name.IndexOf(name,StringComparison.OrdinalIgnoreCase)>=0);return matches.Count==1?matches[0]:null;
 }
 public static bool IsDefault(string id){using(var e=new MMDeviceEnumerator())using(var d=e.GetDefaultAudioEndpoint(DataFlow.Render,Role.Multimedia))return d.ID==id;}
 public static void SetDefault(string id){IPolicy p=null;try{p=(IPolicy)new Policy();p.SetDefaultEndpoint(id,0);p.SetDefaultEndpoint(id,1);if(!IsDefault(id))throw new Exception("Windows did not confirm the default output.");}finally{if(p!=null)Marshal.ReleaseComObject(p);}}
 public static int GetVolume(string id){using(var e=new MMDeviceEnumerator())using(var d=e.GetDevice(id))return (int)Math.Round(d.AudioEndpointVolume.MasterVolumeLevelScalar*100);}
 public static void SetVolume(string id,int n){using(var e=new MMDeviceEnumerator())using(var d=e.GetDevice(id))d.AudioEndpointVolume.MasterVolumeLevelScalar=Math.Max(0,Math.Min(100,n))/100f;}
 public static float Peak(string id){using(var e=new MMDeviceEnumerator())using(var d=e.GetDevice(id))return Math.Max(0,Math.Min(1,d.AudioMeterInformation.MasterPeakValue));}
}
