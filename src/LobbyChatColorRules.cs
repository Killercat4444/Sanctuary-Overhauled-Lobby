using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;

// Native messages are strings, but distinct appends have distinct references.
// Never infer actor identity from names or equal message text.
internal sealed class LobbyChatColorRules {
 internal const string NativePrefix="<b><color=#EE9E5B>";
 sealed class IdentityComparer : IEqualityComparer<string> {
  public bool Equals(string a,string b){return ReferenceEquals(a,b);}
  public int GetHashCode(string s){return RuntimeHelpers.GetHashCode(s);}
 }
 sealed class Sender { internal ulong Id;internal string LastColor;internal bool Player; }
 readonly Dictionary<string,Sender> tracked=new Dictionary<string,Sender>(new IdentityComparer());
 internal static bool ValidColor(string hex){return hex!=null&&hex.Length==6&&hex.All(c=>c>='0'&&c<='9'||c>='a'&&c<='f'||c>='A'&&c<='F');}
 internal static string Recolor(string line,string rgb){
  if(line==null||!ValidColor(rgb)||!line.StartsWith(NativePrefix,StringComparison.Ordinal))return line;
  if(line.IndexOf(":</color></b> <color=white>",NativePrefix.Length,StringComparison.Ordinal)<0)return line;
  return "<b><color=#"+rgb.ToUpperInvariant()+">"+line.Substring(NativePrefix.Length);
 }
 internal void Track(string line,ulong sender,string rgb){
  if(line==null)return;
  if(!tracked.ContainsKey(line))tracked.Add(line,new Sender{Id=sender,LastColor=ValidColor(rgb)?rgb:null,Player=true});
 }
 internal int Count {get{return tracked.Count;}}
 internal bool IsPlayer(string line){Sender record;return line!=null&&tracked.TryGetValue(line,out record)&&record.Player;}
 internal void TrackSystem(string line){if(line!=null&&!tracked.ContainsKey(line))tracked.Add(line,new Sender{Player=false});}
 internal void Clear(){tracked.Clear();}
 internal string Display(IList<string> native,Func<ulong,string> lookup,bool? systemView=null){
  if(native==null)return "";
  var live=new HashSet<string>(native.Where(s=>s!=null),new IdentityComparer());
  foreach(var key in tracked.Keys.Where(s=>!live.Contains(s)).ToArray())tracked.Remove(key);
  var result=new StringBuilder();
  foreach(string line in native){
   Sender sender;
   bool isPlayer=IsPlayer(line);
   if(systemView.HasValue&&isPlayer==systemView.Value)continue;
   if(isPlayer&&tracked.TryGetValue(line,out sender)){
    string color=lookup==null?null:lookup(sender.Id);
    // Departed players keep their last known color, not the current occupant
    // of their former slot. Rejoining same player ID can update old messages.
    if(ValidColor(color))sender.LastColor=color;
    result.Append(Recolor(line,sender.LastColor));
   }else result.Append(line);
   result.Append('\n');
  }
  return result.ToString();
 }
}
