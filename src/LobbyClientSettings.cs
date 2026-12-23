using System;
using System.Linq;
using System.Collections.Generic;
using BepInEx.Configuration;
internal static class LobbyClientSettings {
 internal sealed class Setting {
  internal string Section,Key,Description,Value;
  internal Type Type;internal string[] Choices;
 }
 static object[] AcceptableList(ConfigEntryBase entry){
  var av=entry.Description==null?null:entry.Description.AcceptableValues;
  if(av==null)return null;var t=av.GetType();
  if(!t.IsGenericType||t.GetGenericTypeDefinition()!=typeof(AcceptableValueList<>))return null;
  var values=t.GetProperty("AcceptableValues").GetValue(av,null) as Array;
  if(values==null||values.Length>128)return null;
  return values.Cast<object>().ToArray();
 }
 static bool Hidden(ConfigEntryBase entry){
  if(entry==null||entry.Definition==null)return true;
  var desc=entry.Description;
  return LocalClientSettingRules.Sensitive(entry.Definition.Section,entry.Definition.Key,desc==null?null:desc.Description);
 }
 static bool Allowed(ConfigEntryBase entry){
  if(Hidden(entry))return false;
  return LocalClientSettingRules.Supported(entry.SettingType,AcceptableList(entry)!=null);
 }
 internal static bool HasSettings(string id){try{return LobbyClientMods.SettingsEntries(id).Any(Allowed);}catch{return false;}}
 internal static Setting[] Snapshot(string id){
  var entries=LobbyClientMods.SettingsEntries(id).Where(Allowed).OrderBy(x=>x.Definition.Section,StringComparer.Ordinal).ThenBy(x=>x.Definition.Key,StringComparer.Ordinal).Take(256);
  var settings=new List<Setting>();
  foreach(var entry in entries){
   var acceptable=AcceptableList(entry);
   var choices=acceptable!=null?acceptable.Select(LocalClientSettingRules.Format).Distinct(StringComparer.Ordinal).ToArray():entry.SettingType.IsEnum?Enum.GetNames(entry.SettingType):null;
   var current=LocalClientSettingRules.Format(entry.BoxedValue);
   // Do not surface a stored string outside a declared list: it might be a
   // personal value. Closed-list options alone may expose strings.
   if(entry.SettingType==typeof(string)&&(choices==null||!choices.Contains(current,StringComparer.Ordinal)))continue;
   settings.Add(new Setting{Section=entry.Definition.Section,Key=entry.Definition.Key,Description=entry.Description==null?"":entry.Description.Description,Type=entry.SettingType,Value=current,Choices=choices});
  }
  return settings.ToArray();
 }
 internal static bool TrySet(string id,Setting setting,string text,out string reason){
  reason=null;
  try{
   if(setting==null){reason="Setting no longer available.";return false;}
   var matches=LobbyClientMods.SettingsEntries(id).Where(e=>Allowed(e)&&e.Definition.Section==setting.Section&&e.Definition.Key==setting.Key&&e.SettingType==setting.Type).ToArray();
   if(matches.Length!=1){reason="Setting changed or is unavailable.";return false;}
   var entry=matches[0];object value;
   if(!LocalClientSettingRules.TryValue(entry.SettingType,text,out value)){reason="Enter a valid "+entry.SettingType.Name+" value.";return false;}
   var choices=AcceptableList(entry);if(choices!=null&&!choices.Any(x=>object.Equals(x,value))){reason="Choose one of the allowed values.";return false;}
   var av=entry.Description==null?null:entry.Description.AcceptableValues;if(av!=null&&!av.IsValid(value)){reason="Value is outside the mod's allowed range.";return false;}
   entry.BoxedValue=value;
   if(!object.Equals(entry.BoxedValue,value)){reason="The mod did not accept that value.";return false;}
   return true;
  }catch(Exception ex){reason="Setting could not be changed: "+ex.GetBaseException().GetType().Name;return false;}
 }
}
