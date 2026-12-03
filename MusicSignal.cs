using System;
using System.Diagnostics;
using NAudio.CoreAudioApi;
using NAudio.Wave;

internal sealed class MusicSignal:IDisposable {
 readonly MMDeviceEnumerator enumerator;
 readonly MMDevice device;
 readonly WasapiCapture capture; sealed class FastLoopback:WasapiCapture{public FastLoopback(MMDevice d):base(d,false,25){}protected override AudioClientStreamFlags GetAudioClientStreamFlags(){return base.GetAudioClientStreamFlags()|AudioClientStreamFlags.Loopback;}}
 readonly object gate=new object();
 volatile bool disposed,stopped;
 public bool Stopped{get{return stopped;}} public void Retire(){stopped=true;}
 const int N=2048;
 readonly float[] samples=new float[N],bands=new float[24];
 readonly double[] real=new double[N],imag=new double[N],window=new double[N];
 int position; readonly double[] previousLog=new double[24];double fluxMean,fluxVariance;long onsetStamp;long packetCount;double packetMs;public double PacketMs{get{lock(gate)return packetMs;}} public long Onsets{get;private set;}
 double low,sub,energy,baseline,impulse;
 long stamp,frames;
 public long Frames{get{lock(gate)return frames;}}
 public double Age{get{lock(gate)return stamp==0?double.PositiveInfinity:(Stopwatch.GetTimestamp()-stamp)/(double)Stopwatch.Frequency;}}
 public MusicSignal(string endpoint){
  for(int i=0;i<N;i++)window[i]=.5-.5*Math.Cos(2*Math.PI*i/(N-1));
  enumerator=new MMDeviceEnumerator();
  try{device=enumerator.GetDevice(endpoint);capture=new FastLoopback(device);capture.DataAvailable+=Data;capture.RecordingStopped+=(s,e)=>stopped=true;capture.StartRecording();}
  catch{if(capture!=null)capture.Dispose();if(device!=null)device.Dispose();enumerator.Dispose();throw;}
 }
 void Spectrum(int rate){
  for(int i=0;i<N;i++){real[i]=samples[i]*window[i];imag[i]=0;}
  for(int i=1,j=0;i<N;i++){int bit=N>>1;for(; (j&bit)!=0;bit>>=1)j^=bit;j^=bit;if(i<j){double a=real[i];real[i]=real[j];real[j]=a;}}
  for(int len=2;len<=N;len<<=1){
   double angle=-2*Math.PI/len,wr0=Math.Cos(angle),wi0=Math.Sin(angle);
   for(int i=0;i<N;i+=len){double wr=1,wi=0;for(int j=0;j<len/2;j++){
    int u=i+j,v=u+len/2;double r=real[v]*wr-imag[v]*wi,q=real[v]*wi+imag[v]*wr;
    real[v]=real[u]-r;imag[v]=imag[u]-q;real[u]+=r;imag[u]+=q;
    double next=wr*wr0-wi*wi0;wi=wr*wi0+wi*wr0;wr=next;
   }}
  }
  double flux=0;for(int k=0;k<bands.Length;k++){
   double lo=40*Math.Pow(400,k/(double)bands.Length),hi=40*Math.Pow(400,(k+1)/(double)bands.Length);
   int first=Math.Max(1,(int)Math.Floor(lo*N/rate)),last=Math.Min(N/2-1,Math.Max(first,(int)Math.Ceiling(hi*N/rate)-1));
   double m=0;for(int j=first;j<=last;j++)m=Math.Max(m,Math.Sqrt(real[j]*real[j]+imag[j]*imag[j])*4/N);
   double log=Math.Log(1+120*m);flux+=Math.Max(0,log-previousLog[k])*(k<7?1.7:1);previousLog[k]=log;float value=(float)Math.Min(1,Math.Sqrt(m)*2.1);
   bands[k]+=(value-bands[k])*(value>bands[k]?.85f:.38f); } double diff=flux-fluxMean;fluxMean+=.075*diff;fluxVariance=.925*fluxVariance+.075*diff*diff;long now=Stopwatch.GetTimestamp();if(flux>Math.Max(.9,fluxMean+1.15*Math.Sqrt(fluxVariance))&&(now-onsetStamp)/(double)Stopwatch.Frequency>.10){onsetStamp=now;Onsets++;impulse=Math.Max(impulse,Math.Min(1,flux/7));}
 }
 void Data(object sender,WaveInEventArgs e){
  if(disposed)return;var f=capture.WaveFormat;int bytes=f.BitsPerSample/8,channels=f.Channels,stride=f.BlockAlign;
  if(bytes<2||stride<bytes*channels||channels<1||f.SampleRate<1)return;
  bool floating=f.Encoding==WaveFormatEncoding.IeeeFloat;var ext=f as WaveFormatExtensible;if(ext!=null)floating=ext.SubFormat==new Guid("00000003-0000-0010-8000-00aa00389b71");
  double sum=0,bass=0;int count=0;double a=1-Math.Exp(-2*Math.PI*180/f.SampleRate),b=1-Math.Exp(-2*Math.PI*35/f.SampleRate);
  lock(gate){
   for(int i=0;i+stride<=e.BytesRecorded;i+=stride){
    double x=0,square=0;
    for(int c=0;c<channels;c++){int p=i+c*bytes;double s=0;
     if(floating&&bytes==4)s=BitConverter.ToSingle(e.Buffer,p);else if(bytes==2)s=BitConverter.ToInt16(e.Buffer,p)/32768.0;
     else if(bytes==3){int v=e.Buffer[p]|e.Buffer[p+1]<<8|e.Buffer[p+2]<<16;if((v&0x800000)!=0)v|=unchecked((int)0xff000000);s=v/8388608.0;}
     else if(bytes==4)s=BitConverter.ToInt32(e.Buffer,p)/2147483648.0;
     if(!double.IsNaN(s)&&!double.IsInfinity(s)){x+=s;square+=s*s;}
    }
    x/=channels;sum+=square/channels;low+=a*(x-low);sub+=b*(x-sub);double v2=low-sub;bass+=v2*v2;count++;
    samples[position++]=(float)x;if(position==N){Spectrum(f.SampleRate);position=0;}
   }
   if(count==0)return;
   double rms=Math.Sqrt(sum/count),lo=Math.Sqrt(bass/count);
   baseline=baseline==0?lo:baseline*.94+lo*.06;
   impulse=Math.Max(impulse*.65,Math.Max(0,lo-baseline*1.08)*20);
   energy=Math.Min(1,Math.Max(Math.Sqrt(rms)*2.5,Math.Sqrt(lo)*2.8));
   stamp=Stopwatch.GetTimestamp();frames+=count;packetCount++;packetMs+=(1000.0*count/f.SampleRate-packetMs)/Math.Min(32,packetCount);
  }
 }
 public void Read(out float level,out float hit){Read(out level,out hit,null);}
 public void Read(out float level,out float hit,float[] spectrum){
  lock(gate){double age=stamp==0?100:(Stopwatch.GetTimestamp()-stamp)/(double)Stopwatch.Frequency;double decay=age<.25?1:Math.Exp(-(age-.25)*6);
   level=(float)Math.Min(1,energy*decay);double onsetAge=(Stopwatch.GetTimestamp()-onsetStamp)/(double)Stopwatch.Frequency;hit=(float)Math.Min(1,Math.Max(impulse*.65,Math.Exp(-onsetAge*12))*decay);
   if(spectrum!=null)for(int i=0;i<Math.Min(bands.Length,spectrum.Length);i++)spectrum[i]=(float)(bands[i]*decay);
  }
 }
 public void Dispose(){if(disposed)return;disposed=true;capture.DataAvailable-=Data;try{capture.StopRecording();}catch{}try{capture.Dispose();}finally{device.Dispose();enumerator.Dispose();}}
}
