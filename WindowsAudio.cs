using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

internal static class WindowsAudio {
 [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerator {}
 [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IEnum { void EnumAudioEndpoints(int flow,int mask,out ICollection devices); void GetDefaultAudioEndpoint(int flow,int role,out IDevice device); void GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id,out IDevice device); }
 [ComImport,Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface ICollection { void GetCount(out uint count); void Item(uint index,out IDevice device); }
 [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IDevice { void Activate(ref Guid iid,int cls,IntPtr p,[MarshalAs(UnmanagedType.IUnknown)]out object obj); void OpenPropertyStore(int mode,out IStore store); void GetId([MarshalAs(UnmanagedType.LPWStr)]out string id); void GetState(out int state); }
 [StructLayout(LayoutKind.Sequential)] struct Key { public Guid fmt; public uint pid; }
 [StructLayout(LayoutKind.Explicit,Size=24)] struct Variant { [FieldOffset(0)]public ushort vt; [FieldOffset(8)]public IntPtr ptr; }
 [DllImport("ole32.dll")] static extern int PropVariantClear(ref Variant p);
 [ComImport,Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IStore { void GetCount(out uint n); void GetAt(uint n,out Key key); void GetValue(ref Key key,out Variant value); }
 [ComImport,Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IVolume { void RegisterControlChangeNotify(IntPtr p);void UnregisterControlChangeNotify(IntPtr p);void GetChannelCount(out uint n);void SetMasterVolumeLevel(float v,ref Guid ctx);void SetMasterVolumeLevelScalar(float v,ref Guid ctx);void GetMasterVolumeLevel(out float v);void GetMasterVolumeLevelScalar(out float v); }
 [ComImport,Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")] class Policy {}
 // Windows internal PolicyConfig ABI; only invoked on explicit opt-in.
 [ComImport,Guid("F8679F50-850A-41CF-9C72-430F290290C8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IPolicy {
 void GetMixFormat();void GetDeviceFormat();void ResetDeviceFormat();void SetDeviceFormat();void GetProcessingPeriod();void SetProcessingPeriod();void GetShareMode();void SetShareMode();void GetPropertyValue();void SetPropertyValue();
 void SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)]string id,int role);
 }
 static void Release(object o){if(o!=null&&Marshal.IsComObject(o))Marshal.ReleaseComObject(o);}
 static string ReadName(IDevice d){IStore s=null;Variant v=new Variant();try{d.OpenPropertyStore(0,out s);var k=new Key{fmt=new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"),pid=14};s.GetValue(ref k,out v);return v.vt==31?Marshal.PtrToStringUni(v.ptr):"";}finally{PropVariantClear(ref v);Release(s);}}
 public sealed class Endpoint {public string Name,Id;}
 public static List<Endpoint> List(){var list=new List<Endpoint>();IEnum e=null;ICollection c=null;try{e=(IEnum)new Enumerator();e.EnumAudioEndpoints(0,1,out c);uint n;c.GetCount(out n);for(uint i=0;i<n;i++){IDevice d=null;try{c.Item(i,out d);string id;d.GetId(out id);list.Add(new Endpoint{Name=ReadName(d),Id=id});}finally{Release(d);}}return list;}finally{Release(c);Release(e);}}
 public static Endpoint Find(string name){if(string.IsNullOrWhiteSpace(name))return null;var all=List();var exact=all.FindAll(x=>string.Equals(x.Name,name,StringComparison.OrdinalIgnoreCase));if(exact.Count==1)return exact[0];var matches=all.FindAll(x=>x.Name!=null&&x.Name.IndexOf(name,StringComparison.OrdinalIgnoreCase)>=0);return matches.Count==1?matches[0]:null;}
 public static bool IsDefault(string id){IEnum e=null;IDevice d=null;try{e=(IEnum)new Enumerator();e.GetDefaultAudioEndpoint(0,1,out d);string current;d.GetId(out current);return current==id;}finally{Release(d);Release(e);}}
 public static void SetDefault(string id){IPolicy p=null;try{p=(IPolicy)new Policy();p.SetDefaultEndpoint(id,0);p.SetDefaultEndpoint(id,1);if(!IsDefault(id))throw new Exception("Windows did not confirm the default output.");}finally{Release(p);}}
 static float Volume(string id,int value){IEnum e=null;IDevice d=null;object raw=null;try{e=(IEnum)new Enumerator();e.GetDevice(id,out d);Guid iid=typeof(IVolume).GUID;d.Activate(ref iid,23,IntPtr.Zero,out raw);var v=(IVolume)raw;if(value>=0){var ctx=Guid.Empty;v.SetMasterVolumeLevelScalar(Math.Max(0,Math.Min(100,value))/100f,ref ctx);}float f;v.GetMasterVolumeLevelScalar(out f);return f;}finally{Release(raw);Release(d);Release(e);}}
 public static int GetVolume(string id){return (int)Math.Round(Volume(id,-1)*100);}
 public static void SetVolume(string id,int n){Volume(id,n);}
 [ComImport,Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IMeter {void GetPeakValue(out float peak);void GetMeteringChannelCount(out int n);void GetChannelsPeakValues(int n,IntPtr values);void QueryHardwareSupport(out int mask);}
 public static float Peak(string id){IEnum e=null;IDevice d=null;object raw=null;try{e=(IEnum)new Enumerator();e.GetDevice(id,out d);Guid iid=typeof(IMeter).GUID;d.Activate(ref iid,23,IntPtr.Zero,out raw);float p;((IMeter)raw).GetPeakValue(out p);return Math.Max(0,Math.Min(1,p));}finally{Release(raw);Release(d);Release(e);}}}
