using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using EM.Core;
using EM.Network;
using EM.Network.Lobby;
using UnityEngine;

// Native catalogs and native-managed artwork; AI changes use only the game's
// checked settings request. No mod-specific paths or registration edits.
internal static class LobbyRosterNativeData {
 static readonly object visualGate=new object();
 static readonly Dictionary<ulong,object> avatarCache=new Dictionary<ulong,object>();
 static readonly Dictionary<ulong,System.DateTime> avatarPending=new Dictionary<ulong,System.DateTime>();
 static readonly Dictionary<ulong,int> avatarRequests=new Dictionary<ulong,int>();
 static readonly Dictionary<ulong,System.DateTime> avatarRetry=new Dictionary<ulong,System.DateTime>();
 static EventInfo avatarEvent;static System.Delegate avatarHandler;
 static readonly System.TimeSpan AvatarPendingTimeout=System.TimeSpan.FromSeconds(8);
 internal static string[] AiNames(){
  try{return LobbyAISettings.GetAvailableModNames()??new string[0];}catch{return new string[0];}
 }
 internal static string AiLabel(LobbyPlayer player){
  string name=player==null||player.aiSettings==null?null:player.aiSettings.modName;
  return string.IsNullOrEmpty(name)?"AI":"AI ("+name+")";
 }
 internal static bool SelectAi(LobbyPlayer expected,string modName){
  try{
   if(!SanctuaryLobbyState.InLobby||!SanctuaryLobbyState.IsHost||!SanctuaryLobbyState.CanEdit||LobbyManager.isLocked||LobbyBulkAi.IsRunning||LobbyPresetRuntime.IsApplying||expected==null||expected.type!=PlayerType.AI)return false;
   var state=LobbyManager.CurrentState;
   if(state==null||expected.armyID<1||expected.armyID>state.MaxPlayers)return false;
   var current=state.GetPlayerAtSlot(expected.armyID);
   // AI IDs can be None, so comparing IDs alone cannot identify an AI. A stale
   // popup must never change a replacement occupant after a roster refresh.
   if(!ReferenceEquals(current,expected)||current.id!=expected.id||current.type!=PlayerType.AI||!AiNames().Contains(modName))return false;
   var settings=current.aiSettings==null?LobbyAISettings.CreateDefault():current.aiSettings.Copy();
   settings.modName=modName;
   return LobbyManager.SetAISettings(current.armyID,settings);
  }catch{return false;}
 }
 internal static string CommanderUnit(SanctuaryLobbyState.FactionChoice choice){
  if(choice==null)return null;
  // Stock initialUnit values verified in common/systems/factions.lua. Mod
  // commander units are always resolved from the current exact registration.
  switch(choice.Identity){
   case "stock:eda:uel0000":return "uel0000";
   case "stock:chosen:ucl0000":return "ucl0000";
   case "stock:guard:ugl0000":return "ugl0000";
  }
  try{
   var entries=SanctuaryLobbyState.FindType("Sanctuary.ModApi.Factions").GetProperty("Current",SanctuaryLobbyState.StaticAll).GetValue(null,null) as IEnumerable;
   if(entries==null)return null;
   var matches=entries.Cast<object>().Where(e=>LobbyFactionIcons.MatchesIdentity(choice,e)).ToArray();
   if(matches.Length!=1)return null;
   var commander=matches[0].GetType().GetProperty("Commander").GetValue(matches[0],null);
   string unit=System.Convert.ToString(commander.GetType().GetProperty("Unit").GetValue(commander,null));
   return ValidUnit(unit)?unit:null;
  }catch{return null;}
 }
 static bool ValidUnit(string unit){return !string.IsNullOrEmpty(unit)&&unit.Length<=128&&Regex.IsMatch(unit,@"\A[A-Za-z0-9_-]+\z");}
 // Unit portraits must also work before the match asset index has been mounted.
 // Stock icons live in the installed native Unity bundle. Registered mods may
 // provide a portrait PNG in their own icons/commanders directory.
 static readonly Dictionary<string,Sprite> commanderPortraits=new Dictionary<string,Sprite>(StringComparer.Ordinal);
 static readonly Dictionary<string,DateTime> portraitRetry=new Dictionary<string,DateTime>(StringComparer.Ordinal);
 static readonly List<UnityEngine.Object> ownedPortraits=new List<UnityEngine.Object>();
 internal static string StockPortraitAsset(string unit){
  if(unit!="uel0000"&&unit!="ucl0000"&&unit!="ugl0000")return null;
  return "assets/content/sanctuary/ui/sprites/icons/units/"+unit+".png";
 }
 internal static string ModPortraitPath(string folder,string unit){
  if(string.IsNullOrEmpty(folder)||!ValidUnit(unit))return null;
  return Path.Combine(folder,"icons","commanders",unit.ToLowerInvariant()+".png");
 }
 internal static Sprite CommanderPortrait(SanctuaryLobbyState.FactionChoice choice){
  var unit=CommanderUnit(choice);if(unit==null)return null;
  string key=choice.Identity;
  Sprite cached;if(commanderPortraits.TryGetValue(key,out cached)&&cached!=null)return cached;
  DateTime retry;if(portraitRetry.TryGetValue(key,out retry)&&DateTime.UtcNow<retry)return null;
  portraitRetry[key]=DateTime.UtcNow.AddSeconds(2);
  Sprite sprite=LoadUnitPortrait(unit);
  if(sprite==null){
   if(choice.FactionId.StartsWith("stock:",StringComparison.Ordinal)){
    var asset=StockPortraitAsset(unit);
    if(asset!=null)sprite=LoadStockCommanderPortrait(asset);
   }else{
    // Resolve the owner's folder from the actual current Mod API registration,
    // never from display names, dynamic faction bytes, or an untrusted path.
    try{
     var entry=SanctuaryLobbyState.FindType("Sanctuary.ModApi.Factions").GetProperty("Current",SanctuaryLobbyState.StaticAll).GetValue(null,null) as IEnumerable;
     if(entry!=null){
      var matches=entry.Cast<object>().Where(e=>LobbyFactionIcons.MatchesIdentity(choice,e)).ToArray();
      if(matches.Length==1){
       var mod=matches[0].GetType().GetProperty("Mod").GetValue(matches[0],null);
       sprite=LoadModCommanderPortrait(ModPortraitPath(Convert.ToString(mod.GetType().GetProperty("Folder").GetValue(mod,null)),unit));
      }
     }
    }catch{}
   }
  }
  if(sprite!=null){commanderPortraits[key]=sprite;portraitRetry.Remove(key);}
  return sprite;
 }
 internal static Sprite LoadModCommanderPortrait(string path){
  if(path==null)return null;
  Texture2D tex=null;
  try{
   var info=new FileInfo(path);if(!info.Exists||info.Length<=0||info.Length>4*1024*1024)return null;
   byte[] data=File.ReadAllBytes(path);
   // Refuse oversized dimensions before asking Unity to allocate.
   if(data.Length<24||data[0]!=137||data[1]!=80||data[2]!=78||data[3]!=71||data[12]!=73||data[13]!=72||data[14]!=68||data[15]!=82)return null;
   uint width=((uint)data[16]<<24)|((uint)data[17]<<16)|((uint)data[18]<<8)|data[19],height=((uint)data[20]<<24)|((uint)data[21]<<16)|((uint)data[22]<<8)|data[23];
   if(width==0||height==0||width>2048||height>2048)return null;
   tex=new Texture2D(2,2,TextureFormat.RGBA32,false);
   var decode=typeof(ImageConversion).GetMethod("LoadImage",new[]{typeof(Texture2D),typeof(byte[]),typeof(bool)});if(decode==null||!(bool)decode.Invoke(null,new object[]{tex,data,false}))return null;
   tex.filterMode=FilterMode.Bilinear;tex.wrapMode=TextureWrapMode.Clamp;
   var sprite=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,.5f));
   if(sprite!=null){ownedPortraits.Add(tex);ownedPortraits.Add(sprite);tex=null;}
   return sprite;
  }catch{return null;}finally{if(tex!=null)UnityEngine.Object.Destroy(tex);}
 }
 internal static Sprite LoadStockCommanderPortrait(string asset){
  // Avoid creating a second instance of a bundle already owned by the game.
  // Reflection keeps the existing Build.ps1 reference contract unchanged.
  try{
   var bundleType=Type.GetType("UnityEngine.AssetBundle, UnityEngine.AssetBundleModule",false);
   if(bundleType==null)return null;
   var names=bundleType.GetMethod("GetAllAssetNames",Type.EmptyTypes);
   var load=bundleType.GetMethod("LoadAssetWithSubAssets",new[]{typeof(string),typeof(Type)});
   var all=bundleType.GetMethod("GetAllLoadedAssetBundles",BindingFlags.Public|BindingFlags.Static);
   if(names==null||load==null||all==null)return null;
   foreach(var bundle in (IEnumerable)all.Invoke(null,null)){
    if(((string[])names.Invoke(bundle,null)).Any(n=>string.Equals(n,asset,StringComparison.OrdinalIgnoreCase))){
     var sprites=load.Invoke(bundle,new object[]{asset,typeof(Sprite)}) as UnityEngine.Object[];
     return sprites==null?null:sprites.OfType<Sprite>().FirstOrDefault(x=>x!=null);
    }
   }
   string path=Path.Combine(Application.dataPath,"Gamedata","Sanctuary","Windows","UI","Sprites","Icons","Units","Units.bundle");
   if(!File.Exists(path))return null;
   var open=bundleType.GetMethod("LoadFromFile",new[]{typeof(string)});var unload=bundleType.GetMethod("Unload",new[]{typeof(bool)});
   if(open==null||unload==null)return null;
   var owned=open.Invoke(null,new object[]{path});
   if(owned==null)return null;
   try{
    var sprites=load.Invoke(owned,new object[]{asset,typeof(Sprite)}) as UnityEngine.Object[];
    var result=sprites==null?null:sprites.OfType<Sprite>().FirstOrDefault(x=>x!=null);
    // A successful local load has its Unity texture and Sprite owned by the
    // returned references. Release only the archive, not those objects.
    if(result!=null){ownedPortraits.Add(result.texture);ownedPortraits.Add(result);}
    return result;
   }finally{unload.Invoke(owned,new object[]{false});}
  }catch{return null;}
 }
 internal static Sprite LoadUnitPortrait(string unit){
  string path=UnitRestrictionsUiRules.PortraitPath(unit);
  if(path==null)return null;
  // Native index path preferred if the relevant bundles are already mounted.
  try{return EM.Content.AssetBundleLoader.Load<Sprite>(path);}catch{return null;}
 }

 // The game's supported avatar path is asynchronous: SteamLobbyBackend asks
 // Steam for the large friend image and publishes the Texture2D through
 // LobbyManager.OnLobbyAvatarTextureLoad. Keep the API object-typed here so
 // this adapter remains backend-neutral; NativeLobbyUi validates/casts it to
 // Texture2D on the Unity main thread.
 internal static object PlayerAvatar(LobbyPlayer player){
  if(player==null||(player.type!=PlayerType.Player&&player.type!=PlayerType.Observer))return null;
  ulong key=NativeId(player.id);if(key==0)return null;
  lock(visualGate){
   object cached;if(avatarCache.TryGetValue(key,out cached)&&cached!=null)return cached;
   var now=System.DateTime.UtcNow;System.DateTime pending;if(avatarPending.TryGetValue(key,out pending)){if(now<pending)return null;avatarPending.Remove(key);}
   System.DateTime retry;if(avatarRetry.TryGetValue(key,out retry)&&now<retry)return null;
   int requests;avatarRequests.TryGetValue(key,out requests);if(requests>=2||!EnsureAvatarSubscription())return null;
   avatarRequests[key]=requests+1;avatarPending[key]=now+AvatarPendingTimeout;
  }
  try{
   var backend=SanctuaryLobbyState.FindType("EM.Network.SteamLobbyBackend");
   var instance=backend.GetField("Instance",BindingFlags.Public|BindingFlags.Static).GetValue(null);
   var load=backend.GetMethod("LoadAvatar",BindingFlags.Public|BindingFlags.Instance);
   if(instance==null||load==null)throw new System.MissingMemberException("Native avatar loader unavailable.");
   load.Invoke(instance,new object[]{player.id});
  }catch{lock(visualGate){avatarPending.Remove(key);avatarRetry[key]=System.DateTime.UtcNow.AddSeconds(2);}}
  return null;
 }
 static ulong NativeId(object id){
  if(id==null)return 0;try{if(id is ulong)return (ulong)id;var field=id.GetType().GetField("value",BindingFlags.Public|BindingFlags.Instance);return field==null?0:System.Convert.ToUInt64(field.GetValue(id));}catch{return 0;}
 }
 static bool EnsureAvatarSubscription(){
  if(avatarHandler!=null)return true;
  try{
   avatarEvent=typeof(LobbyManager).GetEvent("OnLobbyAvatarTextureLoad",BindingFlags.Public|BindingFlags.Static);
   var invoke=avatarEvent==null?null:avatarEvent.EventHandlerType.GetMethod("Invoke");var parameters=invoke==null?null:invoke.GetParameters();
   if(parameters==null||parameters.Length!=3||parameters[0].ParameterType!=typeof(bool))return false;
   var method=typeof(LobbyRosterNativeData).GetMethod("AvatarLoaded",BindingFlags.NonPublic|BindingFlags.Static).MakeGenericMethod(parameters[1].ParameterType,parameters[2].ParameterType);
   avatarHandler=System.Delegate.CreateDelegate(avatarEvent.EventHandlerType,method);avatarEvent.AddEventHandler(null,avatarHandler);return true;
  }catch{avatarEvent=null;avatarHandler=null;return false;}
 }
 static void AvatarLoaded<TId,TTexture>(bool success,TId id,TTexture texture){
  ulong key=NativeId(id);if(key==0)return;
  lock(visualGate){
   // Native requests can finish out of order. Accept a successful completion
   // from either of our two bounded attempts even if an earlier failure already
   // cleared the current pending deadline.
   if(!avatarRequests.ContainsKey(key))return;
   if(success&&texture!=null){avatarCache[key]=texture;avatarPending.Remove(key);avatarRetry.Remove(key);}
   else{avatarPending.Remove(key);avatarRetry[key]=System.DateTime.UtcNow.AddSeconds(2);}
  }
 }
 internal static void ResetVisualCache(){
  commanderPortraits.Clear();portraitRetry.Clear();
  foreach(var asset in ownedPortraits)if(asset!=null)UnityEngine.Object.Destroy(asset);
  ownedPortraits.Clear();
  lock(visualGate){
   if(avatarEvent!=null&&avatarHandler!=null)try{avatarEvent.RemoveEventHandler(null,avatarHandler);}catch{}
   avatarEvent=null;avatarHandler=null;avatarCache.Clear();avatarPending.Clear();avatarRequests.Clear();avatarRetry.Clear();
  }
 }
}

