using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx.Configuration;
using EM.Network;
using EM.Network.Lobby;
using MatchLobby = Sanctuary.ModApi.Lobby;
using ModCatalog = Sanctuary.ModApi.ModCatalog;

internal static class LobbyAutoEnable {
 static ConfigFile config;
 static EventInfo created;
 static Action<bool,LobbyState,string> handler;
 static bool pending;
 static PlayerID session;
 static DateTime expires;

 internal static void Install(ConfigFile cfg){
  config=cfg;
  try{
   var evt=typeof(LobbyManager).GetEvent("OnLobbyCreated",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static);
   if(evt==null||evt.EventHandlerType!=typeof(Action<bool,LobbyState,string>))throw new MissingMemberException("LobbyManager.OnLobbyCreated");
   handler=OnCreated;evt.GetAddMethod(true).Invoke(null,new object[]{handler});created=evt;
  }catch(Exception e){SanctuaryOverhauledLobbyPlugin.Log.LogWarning("Auto-enable unavailable: "+SanctuaryLobbyState.Root(e));}
 }
 internal static bool Available {get{return created!=null&&config!=null;}}
 internal static void Shutdown(){
  pending=false;
  try{if(created!=null)created.GetRemoveMethod(true).Invoke(null,new object[]{handler});}
  catch(Exception e){SanctuaryOverhauledLobbyPlugin.Log.LogWarning("Auto-enable shutdown: "+SanctuaryLobbyState.Root(e));}
  finally{created=null;handler=null;config=null;}
 }
 static ConfigEntry<bool> Entry(string id){
  if(!Available||string.IsNullOrEmpty(id)||id.Any(c=>!char.IsLetterOrDigit(c)&&c!='.'&&c!='_'&&c!='-'))throw new InvalidOperationException("This mod has no available auto-enable preference.");
  return config.Bind("AutoEnableOnNewHostedLobby",id,false,"Automatically turn on when making a new lobby.");
 }
 internal static bool Eligible(string id){return !string.Equals(id,SanctuaryLobbyState.SyncModId,StringComparison.Ordinal);}
 internal static bool Get(string id){return Eligible(id)&&Entry(id).Value;}
 internal static void Set(string id,bool value){if(!Eligible(id))return;Entry(id).Value=value;config.Save();}
 static void OnCreated(bool success,LobbyState state,string error){
  if(!success||state==null)return;
  session=LobbyManager.currentSessionID;expires=DateTime.UtcNow.AddSeconds(20);pending=true;
 }
 internal static string[] Merge(IEnumerable<string> selection,IEnumerable<string> enabled){
  return selection.Concat(enabled.Where(Eligible).OrderBy(id=>id,StringComparer.Ordinal)).Distinct(StringComparer.Ordinal).ToArray();
 }
 internal static bool Allowed(bool sameSession,bool inLobby,bool host,bool ladder,bool started,bool settled,bool canChange){
  return sameSession&&inLobby&&host&&!ladder&&!started&&settled&&canChange;
 }
 internal static void Tick(){
  if(!pending)return;
  if(DateTime.UtcNow>=expires||!session.Equals(LobbyManager.currentSessionID)||MatchLobby.MatchUnderway||MatchLobby.IsLadderLobby){pending=false;return;}
  if(!Allowed(true,MatchLobby.InLobby,MatchLobby.IsHost,MatchLobby.IsLadderLobby,MatchLobby.MatchUnderway,!MatchLobby.Settling,MatchLobby.CanChangeSelection))return;
  pending=false; // once per successful creation; never re-enable a manual OFF
  try{
   var on=ModCatalog.GameplayMods.Where(m=>m!=null&&Get(m.Id)).Select(m=>m.Id).ToArray();
   if(on.Length==0)return;
   var before=MatchLobby.Selection.Select(m=>m.Id).ToArray();var combined=Merge(before,on);
   if(!combined.SequenceEqual(before))MatchLobby.SetSelection(combined);
  }catch(Exception e){SanctuaryOverhauledLobbyPlugin.Log.LogWarning("Could not apply auto-enabled mods: "+SanctuaryLobbyState.Root(e));}
 }
}
