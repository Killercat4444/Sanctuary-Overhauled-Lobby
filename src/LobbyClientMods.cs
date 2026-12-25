using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using UnityEngine;
using ModCatalog = Sanctuary.ModApi.ModCatalog;
using ModInfo = Sanctuary.ModApi.ModInfo;

internal static class LobbyClientMods {
 internal sealed class Entry {
  internal string Id,Name,Version;
  internal bool Enabled,CanToggle,Known;
 }
 const string ManagerGuid="com.sanctuarydb.modmanager",LobbyGuid="com.sanctuary.overhauled-lobby",LoaderGuid="com.sanctuarydb.modloader",ApiGuid="com.sanctuarydb.modapi";
 const string ManagerMvid="4914e1ee-6c5f-4549-b609-00c04b6eae49";
 const BindingFlags All=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
 sealed class Native {
  internal object Owner;internal IEnumerable Plugins;internal MethodInfo SetEnabled;internal int Version;
 }
 internal static bool Protected(string id){return new[]{ManagerGuid,LobbyGuid,LoaderGuid,ApiGuid}.Contains(id,StringComparer.OrdinalIgnoreCase);}
 internal static bool ClientOnly(string modId,bool ui,bool gameplay,bool gameplayDll){return ui&&!gameplay&&!gameplayDll&&!string.IsNullOrWhiteSpace(modId)&&!Protected(modId);}
 static Native GetNative(){
  var pages=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("SanctuaryHud.ModsPage",false)).Where(candidate=>candidate!=null&&candidate.Module.ModuleVersionId.ToString()==ManagerMvid).ToArray();
  var owners=new List<object>();
  foreach(var page in pages){
   var current=page.GetField("_current",All).GetValue(null);if(current==null)continue;
   var unity=current as UnityEngine.Object;if(!ReferenceEquals(unity,null)&&unity==null)continue;
   var owner=page.GetField("_owner",All).GetValue(current);var component=owner as UnityEngine.Object;
   if(!ReferenceEquals(component,null)&&component!=null&&owner.GetType().Module.ModuleVersionId.ToString()==ManagerMvid)owners.Add(owner);
  }
  if(owners.Count!=1)throw new InvalidOperationException("Remmy's local plugin controls are not available yet.");
  var instance=owners[0];var t=instance.GetType();var entry=t.GetNestedType("PluginEntry",All);
  var plugins=t.GetProperty("Plugins",All).GetValue(instance,null) as IEnumerable;
  var setter=t.GetMethod("SetPluginEnabled",All,null,new[]{entry,typeof(bool),typeof(bool)},null);
  if(plugins==null||setter==null)throw new InvalidOperationException("Native local plugin controls changed.");
  return new Native{Owner=instance,Plugins=plugins,SetEnabled=setter,Version=(int)t.GetProperty("PluginsVersion",All).GetValue(instance,null)};
 }
 internal static bool Available{get{try{GetNative();return true;}catch{return false;}}}
 static string Text(object entry,string field){return Convert.ToString(entry.GetType().GetField(field,All).GetValue(entry));}
 static ModInfo OwnerMod(object entry){return entry.GetType().GetField("Mod",All).GetValue(entry) as ModInfo;}
 static bool IsEnabled(object entry){return (bool)entry.GetType().GetProperty("Enabled",All).GetValue(entry,null);}
 static bool IsClientEntry(object entry,HashSet<string> gameplay){
  var mod=OwnerMod(entry);
  return mod!=null&&!Protected(Text(entry,"Guid"))&&ClientOnly(mod.Id,mod.Kind==Sanctuary.ModApi.ModKind.Ui,gameplay.Contains(mod.Id),mod.DllsAreGameplay);
 }
 static HashSet<string> GameplayIds(){return new HashSet<string>(ModCatalog.GameplayMods.Where(m=>m!=null).Select(m=>m.Id),StringComparer.OrdinalIgnoreCase);}
 internal static Entry[] Snapshot(){
  var native=GetNative();var gameplay=GameplayIds();
  var entries=new List<Entry>();
  var included=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(var entry in native.Plugins.Cast<object>().Where(x=>x!=null)){
   if(!IsClientEntry(entry,gameplay))continue;
   var mod=OwnerMod(entry);var id=Text(entry,"Guid");
   if(string.IsNullOrWhiteSpace(id)||!included.Add(id))throw new InvalidOperationException("Native plugin identity is ambiguous.");
   entries.Add(new Entry{Id=id,Name=Text(entry,"Name"),Version=mod.Version,Enabled=IsEnabled(entry),Known=true,CanToggle=true});
  }
  // A manager entry is intentionally excluded by native Track(). Keep the
  // catalog's infrastructure or unsupported UI rows visible without a toggle.
  foreach(var mod in ModCatalog.Mods.Where(m=>m!=null&&m.Kind==Sanctuary.ModApi.ModKind.Ui&&!gameplay.Contains(m.Id))){
   if(entries.Any(e=>native.Plugins.Cast<object>().Any(p=>p!=null&&Text(p,"Guid")==e.Id&&OwnerMod(p)!=null&&OwnerMod(p).Id==mod.Id)))continue;
   if(included.Add(mod.Id))entries.Add(new Entry{Id=mod.Id,Name=mod.Name,Version=mod.Version,Enabled=string.Equals(mod.Id,ManagerGuid,StringComparison.OrdinalIgnoreCase),Known=string.Equals(mod.Id,ManagerGuid,StringComparison.OrdinalIgnoreCase),CanToggle=false});
  }
  return entries.OrderBy(e=>e.Name,StringComparer.OrdinalIgnoreCase).ThenBy(e=>e.Id,StringComparer.Ordinal).ToArray();
 }
 internal static Entry[] DisplaySnapshot(out string status){
  try{status=null;return Snapshot();}catch(Exception ex){
   status=ex.GetBaseException().Message;
   var gameplay=GameplayIds();
   return ModCatalog.Mods.Where(m=>m!=null&&m.Kind==Sanctuary.ModApi.ModKind.Ui&&!gameplay.Contains(m.Id)).Select(m=>new Entry{Id=m.Id,Name=m.Name,Version=m.Version}).OrderBy(m=>m.Name,StringComparer.OrdinalIgnoreCase).ToArray();
  }
 }
 internal static string Fingerprint(IEnumerable<Entry> entries,string status){
  // Render invalidation observes real native state changes made in either menu.
  int version;try{version=GetNative().Version;}catch{version=-1;}
  return version+"|"+status+"|"+string.Join(";",entries.Select(e=>e.Id+":"+e.Enabled+":"+e.Known+":"+e.CanToggle));
 }
 internal static bool CanEdit(bool inLobby,bool gameStarted){return inLobby&&!gameStarted;}
 internal static BepInEx.Configuration.ConfigEntryBase[] SettingsEntries(string id){
  if(!CanEdit(Sanctuary.ModApi.Lobby.InLobby,Sanctuary.ModApi.Lobby.MatchUnderway)||Protected(id))return new BepInEx.Configuration.ConfigEntryBase[0];
  var native=GetNative();var gameplay=GameplayIds();
  var matches=native.Plugins.Cast<object>().Where(p=>p!=null&&string.Equals(Text(p,"Guid"),id,StringComparison.OrdinalIgnoreCase)&&IsClientEntry(p,gameplay)).ToArray();
  if(matches.Length!=1)return new BepInEx.Configuration.ConfigEntryBase[0];
  var entry=matches[0];
  var method=native.Owner.GetType().GetMethod("ConfigEntriesOf",All,null,new[]{entry.GetType()},null);
  if(method==null||method.ReturnType!=typeof(BepInEx.Configuration.ConfigEntryBase[]))throw new InvalidOperationException("Native plugin settings contract changed.");
  return (BepInEx.Configuration.ConfigEntryBase[])method.Invoke(method.IsStatic?null:native.Owner,new[]{entry})??new BepInEx.Configuration.ConfigEntryBase[0];
 }
 internal static bool TrySet(string id,bool desired,out string reason){
  reason=null;
  try{
   if(!CanEdit(Sanctuary.ModApi.Lobby.InLobby,Sanctuary.ModApi.Lobby.MatchUnderway)||Protected(id)){reason="This local plugin cannot be changed here.";return false;}
   // Resolve again at click time: never invoke a stale object after rescan.
   var native=GetNative();var gameplay=GameplayIds();
   var matches=native.Plugins.Cast<object>().Where(p=>p!=null&&string.Equals(Text(p,"Guid"),id,StringComparison.OrdinalIgnoreCase)&&IsClientEntry(p,gameplay)).ToArray();
   if(matches.Length!=1){reason="This is not an available client-only plugin.";return false;}
   var entry=matches[0];if(IsEnabled(entry)==desired)return true;
   native.SetEnabled.Invoke(native.Owner,new object[]{entry,desired,true});
   if(IsEnabled(entry)!=desired){reason="Remmy's Mod Manager could not change the local plugin.";return false;}
   return true;
  }catch(Exception ex){reason=ex.GetBaseException().Message;return false;}
 }
}

