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
 const int N=2048;const int HistorySize=128;readonly long[] historyTime=new long[HistorySize],historyOnset=new long[HistorySize];readonly float[] historyLevel=new float[HistorySize],historyHit=new float[HistorySize],historySpectrum=new float[HistorySize*24];int historyWrite,historyCount;
 readonly float[] samples=new float[N],bands=new float[24];
 readonly double[] real=new double[N],imag=new double[N],window=new double[N],twiddleR=new double[N/2],twiddleI=new double[N/2];readonly int[] reverse=new int[N],firstBin=new int[24],lastBin=new int[24];int binRate;
 int position; readonly double[] previousLog=new double[24];double fluxMean,fluxVariance;long onsetStamp;long packetCount;double packetMs;public double PacketMs{get{lock(gate)return packetMs;}} public long Onsets{get;private set;}
 double low,sub,energy,baseline,impulse;
 long stamp,frames;
 public long Frames{get{lock(gate)return frames;}}
 public double Age{get{lock(gate)return stamp==0?double.PositiveInfinity:(Stopwatch.GetTimestamp()-stamp)/(double)Stopwatch.Frequency;}}
 public MusicSignal(string endpoint){
  for(int i=0;i<N;i++){window[i]=.5-.5*Math.Cos(2*Math.PI*i/(N-1));int v=i,j=0;for(int bit=N;bit>1;bit>>=1){j=(j<<1)|(v&1);v>>=1;}reverse[i]=j;}for(int i=0;i<N/2;i++){double a=-2*Math.PI*i/N;twiddleR[i]=Math.Cos(a);twiddleI[i]=Math.Sin(a);}
  enumerator=new MMDeviceEnumerator();
  try{device=enumerator.GetDevice(endpoint);capture=new FastLoopback(device);capture.DataAvailable+=Data;capture.RecordingStopped+=(s,e)=>stopped=true;capture.StartRecording();}
  catch{if(capture!=null)capture.Dispose();if(device!=null)device.Dispose();enumerator.Dispose();throw;}
 }
 void Spectrum(int rate){
  if(binRate!=rate){binRate=rate;for(int k=0;k<24;k++){double lo=40*Math.Pow(400,k/24.0),hi=40*Math.Pow(400,(k+1)/24.0);firstBin[k]=Math.Max(1,Math.Min(N/2-1,(int)Math.Floor(lo*N/rate)));lastBin[k]=Math.Min(N/2-1,Math.Max(firstBin[k],(int)Math.Ceiling(hi*N/rate)-1));}}
  for(int i=0;i<N;i++){int j=reverse[i];real[j]=samples[i]*window[i];imag[j]=0;}
  for(int len=2;len<=N;len<<=1){int half=len/2,step=N/len;for(int i=0;i<N;i+=len)for(int j=0;j<half;j++){
   int u=i+j,v=u+half,k=j*step;double wr=twiddleR[k],wi=twiddleI[k];double r=real[v]*wr-imag[v]*wi,q=real[v]*wi+imag[v]*wr;
   real[v]=real[u]-r;imag[v]=imag[u]-q;real[u]+=r;imag[u]+=q;
  }}
  double flux=0;for(int k=0;k<bands.Length;k++){
   double max=0;for(int j=firstBin[k];j<=lastBin[k];j++){double v=real[j]*real[j]+imag[j]*imag[j];if(v>max)max=v;}double m=Math.Sqrt(max)*4/N;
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
   stamp=Stopwatch.GetTimestamp();int slot=historyWrite;historyTime[slot]=stamp;historyOnset[slot]=onsetStamp;historyLevel[slot]=(float)energy;historyHit[slot]=(float)impulse;Array.Copy(bands,0,historySpectrum,slot*24,24);historyWrite=(slot+1)%HistorySize;historyCount=Math.Min(HistorySize,historyCount+1);frames+=count;packetCount++;packetMs+=(1000.0*count/f.SampleRate-packetMs)/Math.Min(32,packetCount);
  }
 }
 public void Read(out float level,out float hit){Read(out level,out hit,null);}
 public void Read(out float level,out float hit,float[] spectrum){float onsetAge;ReadDelayed(0,out level,out hit,spectrum,out onsetAge);}
 public long ReadDelayed(int delayMs,out float level,out float hit,float[] spectrum,out float onsetAge){
  lock(gate){long target=Stopwatch.GetTimestamp()-(long)(Math.Max(0,Math.Min(500,delayMs))*Stopwatch.Frequency/1000.0);int slot=-1;
   for(int i=0;i<historyCount;i++){int j=(historyWrite-1-i+HistorySize)%HistorySize;if(historyTime[j]<=target){slot=j;break;}}
   if(slot<0){level=hit=0;onsetAge=3;if(spectrum!=null)Array.Clear(spectrum,0,spectrum.Length);return 0;}
   double age=Math.Max(0,(target-historyTime[slot])/(double)Stopwatch.Frequency);double decay=age<.25?1:Math.Exp(-(age-.25)*6);
   onsetAge=historyOnset[slot]==0?3:(float)Math.Min(3,Math.Max(0,(target-historyOnset[slot])/(double)Stopwatch.Frequency));
   level=(float)Math.Min(1,historyLevel[slot]*decay);hit=(float)Math.Min(1,Math.Max(historyHit[slot]*.65,Math.Exp(-onsetAge*12))*decay);
   if(spectrum!=null)for(int i=0;i<Math.Min(24,spectrum.Length);i++)spectrum[i]=(float)(historySpectrum[slot*24+i]*decay);return historyTime[slot];
  }
 }
 public void Dispose(){if(disposed)return;disposed=true;capture.DataAvailable-=Data;try{capture.StopRecording();}catch{}try{capture.Dispose();}finally{device.Dispose();enumerator.Dispose();}}
}
