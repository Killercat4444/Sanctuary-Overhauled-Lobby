using System;
using System.IO;
using System.Linq;
using System.Text;
using EM.Network.Lobby;
using Newtonsoft.Json;

public static partial class LobbyPresetRuntime {
 sealed class NativeAiSnapshot {
  [JsonProperty(Required=Required.Always)] public int Version=1;
  [JsonProperty(Required=Required.Always)] public int MaximumUnitCount, RampStartMinute, ExpansionCount, OutpostCount;
  [JsonProperty(Required=Required.Always)] public bool MultiplierEnabled, RampEnabled, Land, Air, Water;
  [JsonProperty(Required=Required.Always)] public float Multiplier, RampPerMinute;
  [JsonProperty(Required=Required.Always)] public string ModName, Difficulty;
 }
 static NativeAiSnapshot CaptureAiSettings(LobbyPlayer p){
  if(p==null||p.aiSettings==null)return null;
  var a=p.aiSettings;
  return new NativeAiSnapshot{MaximumUnitCount=a.maximumUnitCount,MultiplierEnabled=a.multiplierEnabled,Multiplier=a.incomeAndBuildMultiplier,RampEnabled=a.multiplierChangeOverTimeEnabled,RampStartMinute=a.multiplierChangeStartMinute,RampPerMinute=a.multiplierChangePerMinute,ModName=a.modName,Difficulty=a.difficulty,ExpansionCount=a.expansionCount,OutpostCount=a.outpostCount,Land=a.landEnabled,Air=a.airEnabled,Water=a.waterEnabled};
 }
 static LobbyAISettings NativeAiSettings(NativeAiSnapshot s){
  return new LobbyAISettings{maximumUnitCount=s.MaximumUnitCount,multiplierEnabled=s.MultiplierEnabled,incomeAndBuildMultiplier=s.Multiplier,multiplierChangeOverTimeEnabled=s.RampEnabled,multiplierChangeStartMinute=s.RampStartMinute,multiplierChangePerMinute=s.RampPerMinute,modName=s.ModName,difficulty=s.Difficulty,expansionCount=s.ExpansionCount,outpostCount=s.OutpostCount,landEnabled=s.Land,airEnabled=s.Air,waterEnabled=s.Water};
 }
 static void ValidateNativeAiSettings(NativeAiSnapshot s) {
  if(s==null||s.Version!=1||string.IsNullOrWhiteSpace(s.ModName)||s.ModName.Length>128||string.IsNullOrWhiteSpace(s.Difficulty)||s.Difficulty.Length>128||!SafeAiToken(s.ModName)||!SafeAiToken(s.Difficulty)||!NativeAiSettings(s).IsValid())throw new InvalidDataException("Invalid saved AI settings.");
 }
 static string AiSettingsText(NativeAiSnapshot s){ValidateNativeAiSettings(s);return Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(s)));}
 static NativeAiSnapshot ReadAiSettings(string text){
  if(string.IsNullOrEmpty(text)||text.Length>4096)throw new InvalidDataException("Invalid saved AI settings length.");
  try {var s=JsonConvert.DeserializeObject<NativeAiSnapshot>(Encoding.UTF8.GetString(Convert.FromBase64String(text)),new JsonSerializerSettings{MaxDepth=4,TypeNameHandling=TypeNameHandling.None,MissingMemberHandling=MissingMemberHandling.Error});ValidateNativeAiSettings(s);return s;}
  catch(InvalidDataException){throw;}catch(Exception ex){throw new InvalidDataException("Invalid saved AI settings.",ex);}
 }
 static LobbyAISettings ResolveNativeAiSettings(NativeAiSnapshot s){
  var a=NativeAiSettings(s);
  var names=LobbyAISettings.GetAvailableModNames()??new string[0];
  if(!names.Contains(a.modName))a.modName=LobbyAISettings.CreateDefault().modName;
  return a;
 }
 internal static bool SameNativeAiSettings(LobbyAISettings a,LobbyAISettings b){
  return a!=null&&b!=null&&a.maximumUnitCount==b.maximumUnitCount&&a.multiplierEnabled==b.multiplierEnabled&&a.incomeAndBuildMultiplier==b.incomeAndBuildMultiplier&&a.multiplierChangeOverTimeEnabled==b.multiplierChangeOverTimeEnabled&&a.multiplierChangeStartMinute==b.multiplierChangeStartMinute&&a.multiplierChangePerMinute==b.multiplierChangePerMinute&&a.modName==b.modName&&a.difficulty==b.difficulty&&a.expansionCount==b.expansionCount&&a.outpostCount==b.outpostCount&&a.landEnabled==b.landEnabled&&a.airEnabled==b.airEnabled&&a.waterEnabled==b.waterEnabled;
 }
}
