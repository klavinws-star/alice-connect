// Based on Bluetooth Audio Switch v1.0.3 by Chris Poulter (MIT).
// Adapted for .NET Framework 4.8. No runtime bundle, no external process.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using BluetoothAudioSwitch.Interop;

internal static class LiteBluetooth {
 internal sealed class Endpoint {
  public string Name,Filter;public Guid? Container;public bool Active;
 }
 static void Release(object obj){if(obj!=null&&Marshal.IsComObject(obj))Marshal.ReleaseComObject(obj);}
 static IMMDeviceEnumerator Open(){return (IMMDeviceEnumerator)Activator.CreateInstance(Type.GetTypeFromCLSID(ComIds.MMDeviceEnumeratorClsid,true));}
 static string FilterId(IMMDevice endpoint){
  object top=null;IConnector connector=null;
  try{Guid iid=ComIds.DeviceTopologyIid;endpoint.Activate(ref iid,ComIds.ClsCtxAll,IntPtr.Zero,out top);((IDeviceTopology)top).GetConnector(0,out connector);string id;connector.GetDeviceIdConnectedTo(out id);return id;}
  catch(COMException){return null;}finally{Release(connector);Release(top);}
 }
 static bool BluetoothFilter(string id){return id!=null&&(id.IndexOf(@"\\?\bthenum",StringComparison.OrdinalIgnoreCase)>=0||id.IndexOf(@"\\?\bthhfenum",StringComparison.OrdinalIgnoreCase)>=0);}
 static T Property<T>(IPropertyStore store,PropertyKey key,Func<PropVariant,T> read){
  try{PropVariant v;store.GetValue(ref key,out v);try{return read(v);}finally{NativeMethods.PropVariantClear(ref v);}}catch(COMException){return default(T);}
 }
 public static List<Endpoint> List(){
  var result=new List<Endpoint>();var enumerator=Open();IMMDeviceCollection collection=null;
  try{
   enumerator.EnumAudioEndpoints(EDataFlow.Render,DeviceState.Active|DeviceState.Unplugged,out collection);uint count;collection.GetCount(out count);
   for(uint i=0;i<count;i++){
    IMMDevice endpoint=null;IPropertyStore store=null;
    try{
     collection.Item(i,out endpoint);string filter=FilterId(endpoint);if(!BluetoothFilter(filter))continue;
     endpoint.OpenPropertyStore(ComIds.StgmRead,out store);string name=Property(store,PropertyKeys.DeviceInterfaceFriendlyName,v=>v.AsString());
     if(string.IsNullOrWhiteSpace(name))continue;
     DeviceState state;endpoint.GetState(out state);var container=Property(store,PropertyKeys.DeviceContainerId,v=>v.AsGuid());
     result.Add(new Endpoint{Name=name,Filter=filter,Container=container,Active=state==DeviceState.Active});
    }catch(COMException){}finally{Release(store);Release(endpoint);}
   }
  }finally{Release(collection);Release(enumerator);}
  return result;
 }
 public static void Change(string name,bool enable){
  var matches=List().Where(x=>String.Equals(x.Name,name,StringComparison.OrdinalIgnoreCase)).ToArray();
  if(matches.Length==0)throw new InvalidOperationException("Аудиовыход не найден. Проверьте сопряжение в Windows.");
  if(matches.Select(x=>x.Container).Distinct().Count()>1||(!matches[0].Container.HasValue&&matches.Length>1))throw new InvalidOperationException("Найдено несколько устройств с одним именем.");
  var enumerator=Open();int accepted=0;var errors=new List<string>();
  try{
   foreach(string id in matches.Select(x=>x.Filter).Distinct(StringComparer.OrdinalIgnoreCase)){
    IMMDevice device=null;object instance=null;
    try{
     enumerator.GetDevice(id,out device);Guid iid=ComIds.KsControlIid;device.Activate(ref iid,ComIds.ClsCtxAll,IntPtr.Zero,out instance);
     var property=new KsProperty{Set=KsBluetoothAudio.PropertySet,Id=enable?KsBluetoothAudio.OneShotReconnect:KsBluetoothAudio.OneShotDisconnect,Flags=KsBluetoothAudio.KsPropertyTypeGet};
     uint returned;int hr=((IKsControl)instance).KsProperty(ref property,(uint)Marshal.SizeOf(typeof(KsProperty)),IntPtr.Zero,0,out returned);
     if(hr>=0)accepted++;else errors.Add(hr.ToString("X8"));
    }catch(COMException e){errors.Add(e.ErrorCode.ToString("X8"));}finally{Release(instance);Release(device);}
   }
  }finally{Release(enumerator);}
  if(accepted==0)throw new InvalidOperationException("Windows отклонила команду: "+string.Join(", ",errors));
 }
}
