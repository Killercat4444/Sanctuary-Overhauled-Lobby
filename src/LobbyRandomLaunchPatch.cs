using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using EM.Core;
using EM.Network;
using EM.Network.Lobby;
using HarmonyLib;

// Replace only the roster enumerator, keeping native client assignment,
// faction copy, serialization, status and transport code intact.
[HarmonyPatch]
static class LobbyRandomLaunchPatch {
 static MethodBase TargetMethod(){
  var method=AccessTools.Method(typeof(EM.Network.NetworkManager),"HostStartGame",Type.EmptyTypes);
  if(method==null||!method.IsStatic||method.ReturnType!=typeof(void))
   throw new MissingMethodException("Unsupported HostStartGame signature.");
  return method;
 }

 internal static bool Installed(){
  var info=Harmony.GetPatchInfo(TargetMethod());
  return info!=null&&info.Transpilers.Any(p=>p.owner==SanctuaryOverhauledLobbyPlugin.PluginId&&
   p.PatchMethod.DeclaringType==typeof(LobbyRandomLaunchPatch));
 }

 static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions){
  var code=instructions.ToList();
  var get=AccessTools.Method(typeof(LobbyState),"GetPlayers",new[]{typeof(bool),typeof(bool)});
  var current=AccessTools.PropertyGetter(typeof(LobbyManager),"CurrentState");
  var read=AccessTools.Method(typeof(SanctuaryLobbyState),"LaunchPlayers");
  int i=code.FindIndex(c=>c.opcode==OpCodes.Callvirt&&Equals(c.operand,get));
  if(i<3||code.Count(c=>Equals(c.operand,get))!=1||code[i-3].opcode!=OpCodes.Call||!Equals(code[i-3].operand,current)||
     code[i-2].opcode!=OpCodes.Ldc_I4_1||code[i-1].opcode!=OpCodes.Ldc_I4_1||read==null||read.ReturnType!=get.ReturnType)
   throw new InvalidOperationException("Expected one native CurrentState.GetPlayers(true,true) for launch.");
  code[i].opcode=OpCodes.Call;
  code[i].operand=read;
  return code;
 }
}

public static partial class SanctuaryLobbyState {
 static readonly Guid RandomLaunchModApiMvid=new Guid(LobbyUnitRestrictions.ApiMvid);
 [ThreadStatic] static LobbyPlayer[] launchRows;
 [ThreadStatic] static bool startingHost;

 internal static IEnumerable<LobbyPlayer> LaunchPlayers(LobbyState state,bool observers,bool ais){
  if(launchRows!=null)return launchRows;
  return state.GetPlayers(observers,ais);
 }

 // Only the Start handler which owns this scope may clear it. Status
 // broadcasts and nested non-Start packets must leave the launch copy alone.
 internal static bool HandleGuardedRandomLaunch(PlayerID sender,bool complete,out bool ownsStart){
  ownsStart=false;
  var roster=AuthoritativeState;
  if(startingHost||!IsHost||roster==null||LobbyManager.currentSessionID==PlayerID.None||sender!=roster.hostID||LobbyManager.isLocked)return false;
  startingHost=true;
  try{
   LobbyPlayer[] rows;
   if(!complete){CancelStart("Invalid Start message.");return false;}
   if(!PrepareRandomLaunch(sender,out rows)){CancelStart(null);return false;}
   if(rows!=null&&!LobbyRandomLaunchPatch.Installed()){
    CancelStart("Random launch support is unavailable. Choose explicit factions and commanders.");return false;
   }
   launchRows=rows;ownsStart=true;return true;
  }catch(Exception ex){CancelStart("Launch preparation failed: "+Root(ex));return false;}
  finally{if(!ownsStart)EndPreparedRandomLaunch();}
 }

 internal static void EndPreparedRandomLaunch(){launchRows=null;startingHost=false;}

 static void CancelStart(string reason){
  try{ReleaseFailedRandomStart();}catch(Exception cleanup){Warn("Random start recovery is unavailable: "+Root(cleanup));}
  if(reason!=null)Chat(reason);
 }

 static void ReleaseFailedRandomStart(){
  var api=FindType("Sanctuary.ModApi.Lobby");
  if(api.Assembly.ManifestModule.ModuleVersionId!=RandomLaunchModApiMvid)
   throw new InvalidOperationException("Unsupported Mod API start-recovery contract.");
  var methods=api.GetMethods(StaticAll).Where(m=>m.Name=="HostStartFailed"&&m.IsStatic&&m.IsAssembly&&m.ReturnType==typeof(void)&&m.GetParameters().Length==0).ToArray();
  if(methods.Length!=1)throw new MissingMethodException("Unsupported Mod API start-recovery signature.");
  methods[0].Invoke(null,null);
 }
}
