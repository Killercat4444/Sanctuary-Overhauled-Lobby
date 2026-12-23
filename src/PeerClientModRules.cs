using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
public sealed class PeerClientModEntry {
 public string id,name,version;
}
public sealed class PeerClientModReport {
 internal const int Kind=3,MaxBytes=32768,MaxMods=64;
 public int kind=Kind;public string nonce,hostNonce;public long sequence;public bool share,available;public PeerClientModEntry[] mods;
}
internal sealed class PeerClientModReportStore {
 internal enum Result {Rejected,Accepted,Revoked}
 sealed class Record { internal string Nonce;internal long Sequence;internal DateTime At;internal PeerClientModReport Report; }
 readonly Dictionary<ulong,Record> records=new Dictionary<ulong,Record>();
 internal static bool Valid(PeerClientModReport r,string senderNonce,string hostNonce){
  if(r==null||r.kind!=PeerClientModReport.Kind||r.sequence<1||!ValidNonce(senderNonce)||!ValidNonce(hostNonce)||r.nonce!=senderNonce||r.hostNonce!=hostNonce||r.mods==null||r.mods.Length>PeerClientModReport.MaxMods)return false;
  if(!r.share||!r.available)return r.mods.Length==0&&(!r.available||r.share);
  var ids=new HashSet<string>(StringComparer.Ordinal);
  foreach(var m in r.mods)if(m==null||!ValidText(m.id,128,false)||!ValidText(m.name,160,false)||!ValidText(m.version,64,true)||!ids.Add(m.id))return false;
  return true;
 }
 internal static bool ValidNonce(string n){return n!=null&&n.Length==32&&n.All(c=>c>='0'&&c<='9'||c>='a'&&c<='f');}
 static bool ValidText(string s,int max,bool empty){return s!=null&&s.Length<=max&&(empty||!string.IsNullOrWhiteSpace(s))&&!s.Any(c=>char.IsControl(c));}
 internal Result Accept(ulong actor,bool liveHuman,bool exactHello,PeerClientModReport r,string senderNonce,string hostNonce,DateTime now){
  if(actor==0||!liveHuman||!exactHello||!Valid(r,senderNonce,hostNonce))return Result.Rejected;
  Record previous;
  if(records.TryGetValue(actor,out previous)&&previous.Nonce==senderNonce){
   if(r.sequence<=previous.Sequence)return Result.Rejected;
   if(r.share&&now<previous.At.AddSeconds(1))return Result.Rejected;
  }
  if(records.Count>=64&&!records.ContainsKey(actor))return Result.Rejected;
  records[actor]=new Record{Nonce=senderNonce,Sequence=r.sequence,At=now,Report=r.share?r:null};
  return r.share?Result.Accepted:Result.Revoked;
 }
 internal void Prune(IDictionary<ulong,string> live){foreach(var id in records.Keys.Where(id=>live==null||!live.ContainsKey(id)||live[id]!=records[id].Nonce).ToArray())records.Remove(id);}
 internal PeerClientModReport Current(ulong id,DateTime now){
  Record r;if(!records.TryGetValue(id,out r)||r.At.AddSeconds(15)<now)return null;
  return r.Report;
 }
 internal void Reset(){records.Clear();}
}
