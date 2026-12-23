using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using EM.Core;
using EM.Network;
using Sanctuary.ModApi;
using Newtonsoft.Json;
public static partial class LobbyPresetRuntime {
 sealed class PresetMod {
  public string Id,Name;
  public SortedDictionary<string,string> Options=new SortedDictionary<string,string>(StringComparer.Ordinal);
 }
 sealed class PresetConfig {
  public int Version=1,Teams;
  public List<PresetMod> Mods=new List<PresetMod>();
 }
 public sealed class PresetModRow { public string Id,Name,Version; }
 const string PresetLobbyMod="com.sanctuary.overhauled-lobby";
 static Preset configPending;
 static string[] desiredMods;
 static DateTime configDeadline;
 static int configPhase;
 static PresetConfig CapturePresetConfig(){
  var selection=Lobby.Selection;
  if(selection==null||Lobby.Settling)throw new InvalidOperationException("Wait for match mods to finish changing before saving.");
  return new PresetConfig{Teams=(int)SanctuaryLobbyState.TeamPolicy,Mods=selection.Where(m=>m!=null).Select(m=>new PresetMod{Id=m.Id,Name=m.Name,Options=new SortedDictionary<string,string>((m.Options??new Dictionary<string,string>()).ToDictionary(x=>x.Key,x=>x.Value),StringComparer.Ordinal)}).ToList()};
 }
 static string ConfigText(PresetConfig c){return c==null?"":Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(c)));}
 static PresetConfig ReadPresetConfig(string value){
  if(value.Length>1400000)throw new InvalidDataException("Preset configuration is too large.");
  var c=JsonConvert.DeserializeObject<PresetConfig>(Encoding.UTF8.GetString(Convert.FromBase64String(value)),new JsonSerializerSettings{MaxDepth=8,TypeNameHandling=TypeNameHandling.None});
  if(c==null||c.Version!=1||c.Teams<0||c.Teams>3||c.Mods==null||c.Mods.Count>128||c.Mods.Any(m=>m==null||!SafeAiToken(m.Id)||m.Options==null||m.Options.Count>128||m.Options.Any(o=>string.IsNullOrEmpty(o.Key)||o.Key.Length>256||o.Value==null||o.Value.Length>65536))||c.Mods.Select(m=>m.Id).Distinct(StringComparer.Ordinal).Count()!=c.Mods.Count)throw new InvalidDataException("Invalid saved match configuration.");
  return c;
 }
 static string SeatMod(Seat s){
  if(string.Equals(s.Faction,"Dycom",StringComparison.OrdinalIgnoreCase)||string.Equals(s.Faction,"DycomMech",StringComparison.OrdinalIgnoreCase))return "com.dycom.faction";
  string mod,key,unit;
  if(TryCommanderIdentity(LegacyCommanderIdentity(s.Faction,s.Commander),out mod,out key,out unit))return string.Equals(mod,"stock",StringComparison.OrdinalIgnoreCase)?null:mod;
  var bits=(s.Faction??"").Split(':');return bits.Length==2&&!string.Equals(bits[0],"stock",StringComparison.OrdinalIgnoreCase)?bits[0]:null;
 }
 static List<PresetMod> RequiredMods(Preset p){
  var mods=p.Config==null?new List<PresetMod>():p.Config.Mods.ToList();
  foreach(var id in p.Seats.SelectMany(s=>new[]{SeatMod(s),s.AiMod}).Where(x=>!string.IsNullOrEmpty(x)).Distinct(StringComparer.Ordinal))
   if(!mods.Any(m=>m.Id==id)){var info=ModCatalog.Find(id);mods.Add(new PresetMod{Id=id,Name=info==null?id:info.Name});}
  if(p.Mode=="Overhauled"&&!mods.Any(m=>m.Id==PresetLobbyMod))mods.Add(new PresetMod{Id=PresetLobbyMod,Name="Sanctuary Overhauled Lobby"});
  return mods;
 }
 static string ModName(PresetMod m){return string.IsNullOrWhiteSpace(m.Name)?m.Id:m.Name;}
 static string[] PresetIssues(Preset p){
  try{
   var present=new HashSet<string>(ModCatalog.GameplayMods.Where(m=>m!=null).Select(m=>m.Id),StringComparer.Ordinal);
   var issues=RequiredMods(p).Where(m=>!present.Contains(m.Id)).Select(m=>"Warning, "+ModName(m)+" is no longer installed.").ToList();
   string legacy=PresetHoverRules.LegacyWarning(p.Config!=null);if(legacy!=null)issues.Add(legacy);
   if(p.Seats.Any(s=>!s.Host&&s.AiSettings==null))issues.Add("AI settings not saved in this older preset. Update it to capture them.");
   var aiNames=EM.Network.Lobby.LobbyAISettings.GetAvailableModNames()??new string[0];
   foreach(var name in p.Seats.Where(s=>s.AiSettings!=null).Select(s=>s.AiSettings.ModName).Distinct(StringComparer.Ordinal).Where(n=>!aiNames.Contains(n)))issues.Add("AI implementation "+name+" is unavailable; the native default will be used if still unavailable when applying.");
   if(p.Config!=null)foreach(var m in p.Config.Mods.Where(m=>present.Contains(m.Id))){
    var info=ModCatalog.Find(m.Id);if(info!=null)foreach(var key in m.Options.Keys.Where(k=>!info.Manifest.Options.Any(o=>o.Key==k)))issues.Add(ModName(m)+": option "+key+" is no longer available.");
   }
   return issues.ToArray();
  }catch{return new[]{"Match mod catalog is unavailable."};}
 }
 static string PresetDetails(Preset p){
  try{
   var mods=RequiredMods(p);
   var output=new List<string>{"Auto Teams: "+(p.Config==null?"Not saved":SanctuaryLobbyState.TeamNames[p.Config.Teams]),(p.Config==null?"Required mods (inferred): ":"Mods: ")+(mods.Count==0?"None":string.Join(", ",mods.Select(ModName)))};
   var ai=p.Seats.Where(s=>!s.Host&&s.AiSettings!=null).GroupBy(s=>s.AiSettings.ModName+" / "+s.AiSettings.Difficulty).Select(g=>g.Key+" ("+g.Count()+")");
   output.Add("AI settings: "+(p.Seats.Any(s=>!s.Host&&s.AiSettings==null)?"Some not saved; ":"")+string.Join(", ",ai));
   if(p.Config==null){output.Add("Unit restrictions: Not saved");return string.Join("\n",output);}
   var own=mods.FirstOrDefault(m=>m.Id==PresetLobbyMod);
   var restrictions=new List<string>();
   if(own!=null){
    foreach(var pair in new[]{new[]{"noLand","No Land"},new[]{"noAir","No Air"},new[]{"noNaval","No Naval"},new[]{"noExperimental","No Experimentals"},new[]{"noNukes","No Nukes"}}){string v;if(own.Options.TryGetValue(pair[0],out v)&&v=="true")restrictions.Add(pair[1]);}
    string raw;if(own.Options.TryGetValue("units",out raw)&&!string.IsNullOrWhiteSpace(raw))restrictions.AddRange(ModOption.SplitUnits(raw));
   }
   output.Add("Unit restrictions: "+(restrictions.Count==0?"None":string.Join(", ",restrictions)));
   return string.Join("\n",output);
  }catch{return "Preset details unavailable.";}
 }
 static bool CheckRosterForConfig(Preset p){
  var state=LobbyManager.CurrentState;var host=LocalHost();
  if(state==null||host==null||host.type!=PlayerType.Player||p.Seats.Count(s=>s.Host)>1||p.Seats.Select(s=>s.Army).Distinct().Count()!=p.Seats.Count)return false;
  var savedHost=p.Seats.FirstOrDefault(s=>s.Host);int army=savedHost==null?(int)host.armyID:(int)savedHost.Army;
  if(army<1||army>state.MaxPlayers)return false;
  foreach(var s in p.Seats){
   if(s.Army<1||s.Army>state.MaxPlayers||!s.Host&&s.Army==army)return false;
   var occupant=AtArmy(s.Army);if(occupant!=null&&occupant.IsHumanPlayer&&!LobbyManager.IsLocalPlayer(occupant))return false;
  }
  return true;
 }
 static void RequestPreset(int number){
  if(IsApplying||!InLobby()||!IsHost()||!ApiAllowsEditing()||LobbyBulkAi.IsRunning)return;
  var p=LoadPresets().FirstOrDefault(x=>x.Number==number);
  if(p==null){Chat("No preset is assigned to Ctrl+"+number+".");return;}
  if(!CheckRosterForConfig(p)){Chat("Preset cannot use the current map or occupied human slots; nothing changed.");return;}
  var catalog=new HashSet<string>(ModCatalog.GameplayMods.Where(m=>m!=null).Select(m=>m.Id),StringComparer.Ordinal);
  var required=RequiredMods(p);
  var missing=required.Where(m=>!catalog.Contains(m.Id)).Select(m=>m.Id).ToArray();
  
  var extras=p.Config==null?new PresetModRow[0]:Lobby.Selection.Where(m=>m!=null&&!required.Any(x=>x.Id==m.Id)).Select(m=>new PresetModRow{Id=m.Id,Name=m.Name,Version=m.Version}).ToArray();
  string[] issues=PresetIssues(p);
  foreach(var s in p.Seats.Where(s=>missing.Contains(SeatMod(s))))issues=issues.Concat(new[]{"Army "+s.Army+" will use EDA instead of its unavailable faction."}).ToArray();
  string signature=FileVersion();var lobby=LobbyManager.CurrentState;var map=lobby.mapPath;
  if(issues.Length>0||extras.Length>0){
   SanctuaryLobbyUi.OpenPresetWarning(issues,extras,keep=>{
    if(!InLobby()||!IsHost()||!ApiAllowsEditing()||IsApplying||LobbyBulkAi.IsRunning||FileVersion()!=signature||LobbyManager.CurrentState==null||LobbyManager.CurrentState.mapPath!=map||LobbyManager.CurrentState.hostID!=lobby.hostID||!CheckRosterForConfig(p)){Chat("Lobby or preset changed; reopen the preset.");return;}
    var now=RequiredMods(p).Where(m=>!ModCatalog.GameplayMods.Any(x=>x!=null&&x.Id==m.Id)).Select(m=>m.Id).ToArray();
    var currentExtras=p.Config==null?new string[0]:Lobby.Selection.Where(m=>m!=null&&!required.Any(x=>x.Id==m.Id)).Select(m=>m.Id).OrderBy(x=>x).ToArray();
    if(!now.OrderBy(x=>x).SequenceEqual(missing.OrderBy(x=>x))||!currentExtras.SequenceEqual(extras.Select(m=>m.Id).OrderBy(x=>x))){Chat("Match mod configuration changed; reopen the preset.");return;}
    StartPresetConfig(p,missing,keep);
   });
  }else StartPresetConfig(p,missing,new string[0]);
 }
 static string[] ChoosePresetMods(IEnumerable<string> required,IEnumerable<string> available,IEnumerable<string> keep){
  var installed=new HashSet<string>(available,StringComparer.Ordinal);
  return required.Concat(keep).Where(id=>installed.Contains(id)).Distinct(StringComparer.Ordinal).ToArray();
 }
 static void ReplaceUnavailableSeats(Preset p,string[] missing){
  foreach(var s in p.Seats){
   if(missing.Contains(SeatMod(s))){s.Faction="EDA";s.Commander=null;}
   if(missing.Contains(s.AiMod)){s.AiMod=null;s.AiKey=null;}
  }
 }
 static void StartPresetConfig(Preset p,string[] missing,string[] keep){
  var required=RequiredMods(p).Select(m=>m.Id).ToArray();
  ReplaceUnavailableSeats(p,missing);
  var add=p.Config==null?Lobby.Selection.Where(m=>m!=null).Select(m=>m.Id):keep;
  desiredMods=ChoosePresetMods(p.Config==null?add:required,ModCatalog.GameplayMods.Where(m=>m!=null).Select(m=>m.Id),p.Config==null?required:add);
  // Allow incomplete legacy configs without disabling existing selections.
  configPending=p;configPhase=0;configDeadline=DateTime.UtcNow.AddSeconds(45);SetSelectorInteractable(false);
 }
 static void StopPresetConfig(string message){configPending=null;desiredMods=null;SetSelectorInteractable(true);ResetSelector();Chat(message);}
 static void ContinuePresetConfig(){
  if(!InLobby()||!IsHost()||!ApiAllowsEditing()||LobbyBulkAi.IsRunning){StopPresetConfig("Preset configuration cancelled; lobby is no longer editable.");return;}
  if(DateTime.UtcNow>configDeadline){StopPresetConfig("Timed out waiting for match configuration; no seats have been changed.");return;}
  if(configPhase==0){
   if(!Lobby.SetSelection(desiredMods)){StopPresetConfig("Match mod selection was rejected; no seats changed.");return;}
   configPhase=1;return;
  }
  if(configPhase<3&&!Lobby.Selection.Select(m=>m.Id).SequenceEqual(desiredMods,StringComparer.Ordinal)){StopPresetConfig("Match selection differs from the requested mods; no seats changed.");return;}
  if(configPhase==1){
   foreach(var m in configPending.Config==null?new List<PresetMod>():configPending.Config.Mods){
    if(!desiredMods.Contains(m.Id))continue;var info=ModCatalog.Find(m.Id);if(info==null)continue;
    foreach(var opt in m.Options.Where(o=>info.Manifest.Options.Any(x=>x.Key==o.Key)))if(!Lobby.SetOption(m.Id,opt.Key,opt.Value)){StopPresetConfig("A saved option could not be restored: "+ModName(m)+" / "+opt.Key);return;}
   }
   configPhase=2;return;
  }
  if(Lobby.Settling)return;
  if(configPhase==2){
   foreach(var m in configPending.Config==null?new List<PresetMod>():configPending.Config.Mods){
    if(!desiredMods.Contains(m.Id))continue;
    var selected=Lobby.Selection.FirstOrDefault(x=>x.Id==m.Id);var info=ModCatalog.Find(m.Id);
    if(selected==null||info==null){StopPresetConfig("Saved mod is no longer selected: "+ModName(m));return;}
    foreach(var opt in m.Options){
     var definition=info.Manifest.Options.FirstOrDefault(x=>x.Key==opt.Key);if(definition==null)continue;
     string actual;if(selected.Options==null||!selected.Options.TryGetValue(opt.Key,out actual)||actual!=definition.Normalize(opt.Value)){StopPresetConfig("Saved mod option did not synchronize: "+ModName(m)+" / "+opt.Key);return;}
    }
   }
   if(!SanctuaryLobbyState.SetModeFromPreset(configPending.Mode)){StopPresetConfig("Preset mode could not be applied; no seats changed.");return;}
   configPhase=3;return;
  }
  var p=configPending;configPending=null;desiredMods=null;
  try{StartPresetSeats(p,true);}catch(Exception ex){Fail("Preset seats could not be applied: "+RootMessage(ex));}
  if(pending==null)SetSelectorInteractable(true);
 }
}
