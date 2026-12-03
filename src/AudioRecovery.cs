using System;
using System.Threading.Tasks;
using System.Windows.Forms;
partial class App {
 bool endpointReading,volumeWriting;
 int volumeGeneration,queuedVolume=-1;
 string queuedDevice="",confirmedDevice="";
 DateTime endpointLastGood,endpointLastDiscovery;
 Timer audioPoll;
 string AudioName(){var d=list.SelectedItem as Device;return d==null?lastDevice:d.Kind=="Audio"?d.Name:"";}
 bool SameAudio(string name){return !string.IsNullOrEmpty(name)&&string.Equals(AudioName(),name,StringComparison.OrdinalIgnoreCase);}
 bool AudioAvailable{get{return endpointId!=""&&SameAudio(confirmedDevice);}}
 void InitAudioRecovery(){
 audioPoll=new Timer{Interval=1000};
 audioPoll.Tick+=async(s,e)=>{if(!IsDisposed&&!audioAction&&!volumeWriting&&(Visible||FlyoutVisible||MusicWidgetVisible||mini!=null))await RefreshEndpoint(false);};
 audioPoll.Start();FormClosed+=(s,e)=>{audioPoll.Stop();audioPoll.Dispose();};
 }
 void PresentVolume(int n){
 bool changed=volumeValue!=n||volumeSlider.Enabled!=AudioAvailable;volumeValue=n;volumeLoading=true;
 try{if(!volumeSlider.Capture)volumeSlider.Value=n;volumeSlider.Enabled=AudioAvailable;volumeLabel.Text=T("Громкость","Volume")+"  "+n+"%";}finally{volumeLoading=false;}
 if(changed){UpdateFlyout();UpdateMini();SyncMusicWidget();}
 }
 async Task RecoverEndpoint(bool route){
 if(endpointReading||volumeWriting||IsDisposed)return;
 string name=AudioName();if(string.IsNullOrEmpty(name))return;
 endpointReading=true;int version=volumeGeneration;
 try{
 string cached=AudioAvailable&&!route&&(DateTime.UtcNow-endpointLastDiscovery).TotalSeconds<10?endpointId:"";
 bool setRoute=route&&autoOutput;
 var result=await Task.Run(()=>{
  if(cached!="")try{return Tuple.Create(cached,WindowsAudio.GetVolume(cached),false);}catch{}
  var ep=WindowsAudio.Find(name);if(ep==null)throw new InvalidOperationException("Audio endpoint not ready");
  if(setRoute&&!WindowsAudio.IsDefault(ep.Id))WindowsAudio.SetDefault(ep.Id);
  return Tuple.Create(ep.Id,WindowsAudio.GetVolume(ep.Id),true);
 });
 if(IsDisposed||!SameAudio(name)||version!=volumeGeneration||volumeWriting)return;
 endpointId=result.Item1;confirmedDevice=name;endpointLastGood=DateTime.UtcNow;if(result.Item3)endpointLastDiscovery=endpointLastGood;int n=result.Item2;
 if(nightEnabled&&n>Capped(n)&&!audioAction){RequestVolume(Capped(n));return;}
 PresentVolume(n);
 }catch(Exception ex){
 if(IsDisposed||!SameAudio(name))return;lastFailure=ex.Message;
 if(!SameAudio(confirmedDevice)||(DateTime.UtcNow-endpointLastGood).TotalSeconds>8){endpointId="";volumeSlider.Enabled=false;UpdateFlyout();SyncMusicWidget();}
 if(route)hint.Text=ex.Message;
 }finally{endpointReading=false;}
 }
 async void RequestVolume(int value){
 if(IsDisposed||audioAction)return;string name=AudioName();if(name=="")return;
 queuedDevice=name;queuedVolume=Capped(value);volumeGeneration++;
 PresentVolume(queuedVolume);if(volumeWriting)return;volumeWriting=true;
 try{
 while(queuedVolume>=0&&!IsDisposed){
 int n=queuedVolume;string target=queuedDevice;queuedVolume=-1;
 if(!SameAudio(target))break;
 var result=await Task.Run(()=>{var ep=WindowsAudio.Find(target);if(ep==null)throw new InvalidOperationException("Audio endpoint unavailable");WindowsAudio.SetVolume(ep.Id,n);int actual=WindowsAudio.GetVolume(ep.Id);return Tuple.Create(ep.Id,actual);});
 if(IsDisposed||!SameAudio(target))break;
 endpointId=result.Item1;confirmedDevice=target;endpointLastGood=DateTime.UtcNow;
 if(queuedVolume<0)PresentVolume(result.Item2);
 }
 }catch(Exception ex){lastFailure=ex.Message;hint.Text=ex.Message;}
 finally{volumeWriting=false;queuedVolume=-1;}
 if(!IsDisposed)await RecoverEndpoint(false);
 }
}
