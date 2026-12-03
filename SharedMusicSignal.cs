using System;
using System.Collections.Generic;
// A reference counted capture pool. Consumers acquire and release on a worker thread.
internal static class SharedMusicSignal {
 sealed class Entry {public string Id;public MusicSignal Signal;public int Users;}
 static readonly object Gate=new object();
 static readonly List<Entry> Entries=new List<Entry>();
 public static MusicSignal Acquire(string id){
  lock(Gate){
   foreach(var e in Entries)if(e.Id==id&&!e.Signal.Stopped){e.Users++;return e.Signal;}
   var s=new MusicSignal(id);Entries.Add(new Entry{Id=id,Signal=s,Users=1});return s;
  }
 }
 public static void Release(MusicSignal signal){
  if(signal==null)return;
  lock(Gate){for(int i=0;i<Entries.Count;i++){var e=Entries[i];if(!object.ReferenceEquals(e.Signal,signal))continue;if(--e.Users==0){Entries.RemoveAt(i);signal.Dispose();}return;}}
 }
 public static void Retire(MusicSignal signal){lock(Gate){foreach(var e in Entries)if(object.ReferenceEquals(e.Signal,signal)){e.Id="";signal.Retire();}}}
 public static int Captures {get{lock(Gate)return Entries.Count;}}
 public static int Consumers {get{lock(Gate){int n=0;foreach(var e in Entries)n+=e.Users;return n;}}}
}
