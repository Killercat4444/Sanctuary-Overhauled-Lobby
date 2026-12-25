using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Sanctuary.ModApi;
internal static class LobbyModChatDelta {
 internal sealed class Pick {internal string Id,Name,Version;internal Dictionary<string,string> Values=new Dictionary<string,string>(StringComparer.Ordinal);internal Dictionary<string,string> Labels=new Dictionary<string,string>(StringComparer.Ordinal);internal Dictionary<string,string> Defaults=new Dictionary<string,string>(StringComparer.Ordinal);}
 static Dictionary<string,Pick> previous;
 static object lastLobby;
 internal static string[] Changes(Dictionary<string,Pick> before,Dictionary<string,Pick> after){
  var lines=new List<string>();if(before==null)return lines.ToArray();
  foreach(var old in before.Values.Where(x=>!after.ContainsKey(x.Id)))lines.Add(old.Name+" disabled");
  foreach(var m in after.Values){
   Pick old;if(!before.TryGetValue(m.Id,out old)){if(m.Id!="com.sanctuary.overhauled-lobby"||!m.Values.Any(v=>v.Value=="true"||v.Key=="units"&&!string.IsNullOrWhiteSpace(v.Value)))lines.Add(m.Name+" enabled");}
   else if(old.Version!=m.Version)lines.Add(m.Name+" updated to "+m.Version);
   foreach(var v in m.Values.OrderBy(x=>x.Key,StringComparer.Ordinal)){
    string baseline;if(old==null||!old.Values.TryGetValue(v.Key,out baseline)){if(!m.Defaults.TryGetValue(v.Key,out baseline))continue;}
    if(baseline==v.Value)continue;
    string label;if(!m.Labels.TryGetValue(v.Key,out label))label=v.Key;
    if(m.Id=="com.sanctuary.overhauled-lobby"){switch(v.Key){case "noAir":label="No Air";break;case "noLand":label="No Land";break;case "noNaval":label="No Naval";break;case "noNukes":label="No Nukes";break;case "noExperimental":label="No Experimentals";break;}}
    if(v.Key=="units"){lines.Add("Restricted units updated");continue;}
    if(v.Value=="true"||v.Value=="false")lines.Add(label+(v.Value=="true"?" enabled":" disabled"));else lines.Add(label+" changed to "+v.Value);
   }
  }
  return lines.Distinct().ToArray();
 }
 internal static void Reset(){previous=null;lastLobby=null;}
 internal static bool TryInstall(Harmony harmony){
  try{
   string reason;var page=RestrictionTypeResolver.Resolve(AppDomain.CurrentDomain.GetAssemblies(),"SanctuaryHud.ModsPage",LobbyUnitRestrictions.ManagerMvid,LobbyUnitRestrictions.PageActive,out reason);
   if(page==null){return false;}var method=page.GetMethod("AnnounceSelection",BindingFlags.Instance|BindingFlags.NonPublic,null,new[]{typeof(EM.UI.LobbyInterface)},null);
   if(method==null||method.ReturnType!=typeof(void))return false;harmony.Patch(method,prefix:new HarmonyMethod(typeof(LobbyModChatDelta).GetMethod("Announce",BindingFlags.Static|BindingFlags.NonPublic)));return true;
  }catch(Exception ex){SanctuaryLobbyState.Warn("Condensed lobby announcements unavailable: "+ex.GetBaseException().Message);return false;}
 }
 static bool Announce(EM.UI.LobbyInterface __0){
  try{
   if(!Lobby.HostHasModSupport||Lobby.Settling||!Lobby.InLobby)return false;
   if(lastLobby!=__0){previous=null;lastLobby=__0;}
   var current=new Dictionary<string,Pick>(StringComparer.Ordinal);
   foreach(var mod in Lobby.Selection.Where(x=>x!=null)){
    var p=new Pick{Id=mod.Id,Name=mod.Name??mod.Id,Version=mod.Version};
    if(mod.Options!=null)foreach(var opt in mod.Options)p.Values[opt.Key]=opt.Value;
    if(mod.OptionDefinitions!=null)foreach(var opt in mod.OptionDefinitions){p.Labels[opt.Key]=opt.Label??opt.Key;p.Defaults[opt.Key]=opt.Default;}
    current[p.Id]=p;
   }
   foreach(var line in Changes(previous,current))__0.AddChatMessage(line);
   previous=current;return false;
  }catch{return true;} // Unsupported contract preserves native behavior.
 }
}
