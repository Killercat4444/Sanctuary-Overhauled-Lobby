using System;
using System.Linq;
using System.Reflection;
using Sanctuary.ModApi;

// Native API has no public "refresh" call. This exact 1.10.1 build's
// HostApply is the native path for changing selection, options or mod files.
// It rebuilds the local overlay, increments revision, broadcasts ModSet, and
// invalidates status. Clients evaluate the new revision and report again.
internal static class MatchModCompatibilityRefresh {
 const string ApiMvid="d4003e33-4909-4e8a-b58a-35eeb9aad576";
 static DateTime nextAllowed;
 static readonly MethodInfo hostApply=Resolve(typeof(Lobby),typeof(Lobby).Module.ModuleVersionId.ToString());
 internal static MethodInfo Resolve(Type type,string mvid){
  if(type==null||!string.Equals(mvid,ApiMvid,StringComparison.OrdinalIgnoreCase))return null;
  var method=type.GetMethod("HostApply",BindingFlags.Static|BindingFlags.NonPublic,null,new[]{typeof(string)},null);
  return method!=null&&method.IsStatic&&method.ReturnType==typeof(void)?method:null;
 }
 internal static bool CanRequest(bool editable,bool settling,bool supported,DateTime now,DateTime next){return editable&&supported&&now>=next;}
 internal static bool CanRefresh(bool editable,bool settling){return CanRequest(editable,settling,hostApply!=null,DateTime.UtcNow,nextAllowed);}
 internal static bool AllSelectedPresent(string[] selected,string[] catalog){
  return selected!=null&&catalog!=null&&selected.All(id=>!string.IsNullOrWhiteSpace(id)&&catalog.Contains(id,StringComparer.Ordinal));
 }
 internal static bool RunGuarded(bool editable,bool settling,bool supported,DateTime now,DateTime next,string[] selected,string[] catalog,Action request,out string error){
  error=null;
  if(!CanRequest(editable,settling,supported,now,next)){error="Compatibility refresh is unavailable or on cooldown.";return false;}
  if(!AllSelectedPresent(selected,catalog)){error="A selected mod is no longer installed on the host. Resolve the local mod selection before refreshing compatibility.";return false;}
  if(request==null){error="Compatibility refresh is unavailable for this Mod API version.";return false;}
  try{request();return true;}catch(Exception ex){error="Could not recheck player compatibility: "+ex.GetBaseException().Message;return false;}
 }
 internal static bool TryRefresh(bool editable,bool settling,out string error){
  // Fetch catalog and selection immediately on click. HostApply removes missing
  // host-local IDs, so refuse if any of the existing IDs is absent from the
  // actual gameplay catalog. No new selection or option values are written here.
  if(!CanRefresh(editable,settling)){error="Compatibility refresh is unavailable or on cooldown.";return false;}
  var selected=Lobby.Selection.Where(m=>m!=null).Select(m=>m.Id).ToArray();
  var catalog=ModCatalog.GameplayMods.Where(m=>m!=null).Select(m=>m.Id).ToArray();
  DateTime now=DateTime.UtcNow;
  bool applied=RunGuarded(editable,settling,hostApply!=null,now,nextAllowed,selected,catalog,
   ()=>hostApply.Invoke(null,new object[]{"player compatibility refresh"}),out error);
  nextAllowed=now.AddSeconds(3);
  return applied;
 }
}
