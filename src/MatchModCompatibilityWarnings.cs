using System;
using System.Collections.Generic;
using System.Linq;
using Sanctuary.ModApi;

internal static class MatchModCompatibilityWarnings {
 internal sealed class Mod {
  public string Id,Name,Version;
 }
 internal sealed class Peer {
  public ulong Id;public string Name,State,Detail;
 }
 internal sealed class Tracker {
  // Keep prior observations while compatibility is Pending on the next revision.
  readonly HashSet<string> announced=new HashSet<string>(StringComparer.Ordinal);
  static string Key(ulong player,string mod){return player+"|"+mod;}
  static string Safe(string raw,string fallback){
   var value=new string((raw??"").Where(c=>!char.IsControl(c)).Take(160).ToArray()).Replace('<','[').Replace('>',']').Trim();
   return value.Length==0?fallback:value;
  }
  // Native Mod API emits comma-separated "missing NAME VERSION" entries.
  // Require exact named selected-mod evidence, not a guessed dynamic mod ID.
  static bool IsMissing(string detail,Mod mod){
   string expected=("missing "+mod.Name+" "+mod.Version).TrimEnd();
   return (", "+(detail??"")+", ").Contains(", "+expected+", ");
  }
  internal void Reset(){announced.Clear();}
  internal string[] Observe(Mod[] mods,Peer[] peers){
   mods=mods??new Mod[0];peers=peers??new Peer[0];
   var available=new HashSet<string>(peers.SelectMany(peer=>mods.Select(mod=>Key(peer.Id,mod.Id))),StringComparer.Ordinal);
   announced.RemoveWhere(key=>!available.Contains(key));
   var warnings=new List<string>();
   foreach(var peer in peers){
    // Pending does not imply absent or resolved.
    if(peer.State=="Pending")continue;
    foreach(var mod in mods){
     var key=Key(peer.Id,mod.Id);
     bool missing=peer.State=="Problem"&&IsMissing(peer.Detail,mod);
     bool vanilla=peer.State=="Vanilla"&&peer.Detail=="no mod support installed";
     if(!missing&&!vanilla){announced.Remove(key);continue;}
     if(!announced.Add(key))continue;
     string name=Safe(peer.Name,"Player "+peer.Id),title=Safe(mod.Name,mod.Id);
     warnings.Add((vanilla?"Warning: "+name+" has no mod support installed and cannot use "+title+".":"Warning: "+name+" does not have "+title+" installed.")+" Disable the mod or all players must have it installed.");
    }
   }
   return warnings.ToArray();
  }
 }
 static readonly Tracker tracker=new Tracker();
 static DateTime nextProbe;static string lastError;
 internal static bool CanSelect(bool host,bool apiEditable,bool locked,bool bulk,bool preset){return host&&apiEditable&&!locked&&!bulk&&!preset;}
 internal static void Tick(){
  if(DateTime.UtcNow<nextProbe)return;nextProbe=DateTime.UtcNow.AddMilliseconds(750);
  try{
   if(!Lobby.InLobby||Lobby.MatchUnderway||!SanctuaryLobbyState.InLobby){tracker.Reset();return;}
   var mods=Lobby.Selection.Where(m=>m!=null).Select(m=>new Mod{Id=m.Id,Name=m.Name,Version=m.Version}).ToArray();
   var peers=Lobby.Players.Where(p=>p!=null).Select(p=>new Peer{Id=p.PlayerId,Name=p.Name,State=p.State.ToString(),Detail=p.Detail}).ToArray();
   // The stock API propagates the compatibility report to all players. Render
   // locally using the existing native red/system chat entry point, never
   // impersonate a player or broadcast a public chat packet ourselves.
   var lobby=EM.UI.LobbyInterface.Instance;if(lobby==null)return;
   foreach(var warning in tracker.Observe(mods,peers))lobby.AddErrorChatMessage(warning);
   lastError=null;
  }catch(Exception ex){string reason=ex.GetBaseException().Message;if(reason!=lastError){lastError=reason;SanctuaryLobbyState.Warn("Compatibility chat warning unavailable: "+reason);}}
 }
}
