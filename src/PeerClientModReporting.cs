using System;
using System.Collections.Generic;
using System.Linq;
using EM.Network;
using EM.Network.Lobby;
using Newtonsoft.Json;

public static partial class SanctuaryLobbyState {
 static readonly PeerClientModReportStore peerClientModReports=new PeerClientModReportStore();
 static bool shareClientMods,clientModsEverShared;
 static string sharingScope;
 static long clientModsReportSequence;
 static DateTime nextClientModsReport,nextPeerPrune;
 internal static bool ShareClientModsEnabled {get{return shareClientMods;}}
 internal static bool CanShareClientMods {get{return InLobby&&!IsHost&&PrivateContracts&&hostCapabilityAcknowledged&&choiceHostConfirmed&&SafeTypeChanges&&PeerClientModReportStore.ValidNonce(remoteHostNonce)&&LobbyManager.lobbyGameStatus==0&&LocalPlayer() is LobbyPlayer;}}
 static string ClientShareScope(){return choiceSession.ToString()+"|"+choiceHost.ToString()+"|"+remoteHostNonce;}
 internal static void SetClientModsSharing(bool share){
  if(share&&!CanShareClientMods)return;
  if(share){sharingScope=ClientShareScope();clientModsEverShared=true;}
  shareClientMods=share;nextClientModsReport=DateTime.MinValue;
  TickPeerClientModReports();
 }
 static void ResetPeerClientModReportingConsent(){shareClientMods=false;clientModsEverShared=false;sharingScope=null;clientModsReportSequence=0;nextClientModsReport=DateTime.MinValue;}
 static void ResetPeerClientModReports(){peerClientModReports.Reset();ResetPeerClientModReportingConsent();}
 static Dictionary<ulong,string> LiveClientModPeers(){
  var result=new Dictionary<ulong,string>();var state=AuthoritativeState;
  if(state==null)return result;
  foreach(var p in state.GetPlayers(false,true)){
   if(p==null||!p.IsHumanPlayer||LobbyManager.IsLocalPlayer(p))continue;
   ulong id=Id(p);OverhaulHello hello;
   if(hellos.TryGetValue(id,out hello)&&SanctuaryProtocolRules.ExactHello(hello,SanctuaryOverhauledLobbyPlugin.PluginVersion))result[id]=hello.nonce;
  }
  return result;
 }
 static void ReceivePeerClientModReport(ulong sender,PeerClientModReport report){
  if(!IsHost||!InLobby||!PrivateContracts||LobbyManager.lobbyGameStatus!=0)return;
  var live=LiveClientModPeers();peerClientModReports.Prune(live);
  string nonce;if(!live.TryGetValue(sender,out nonce))return;
  peerClientModReports.Accept(sender,true,true,report,nonce,connectionNonce,DateTime.UtcNow);
 }
 static void TickPeerClientModReports(){
  DateTime now=DateTime.UtcNow;
  if(IsHost){if(now>=nextPeerPrune){nextPeerPrune=now.AddMilliseconds(500);peerClientModReports.Prune(LiveClientModPeers());}return;}
  if(!CanShareClientMods)return;
  if(sharingScope!=null&&sharingScope!=ClientShareScope()){ResetPeerClientModReportingConsent();return;}
  if(!clientModsEverShared||now<nextClientModsReport)return;
  nextClientModsReport=now.AddSeconds(4);
  // Only local, actually-enabled client plugin entries, and only after consent
  // scoped to this host/session. A failed query never means zero enabled mods.
  var report=new PeerClientModReport{nonce=connectionNonce,hostNonce=remoteHostNonce,sequence=++clientModsReportSequence,share=shareClientMods,available=false,mods=new PeerClientModEntry[0]};
  if(shareClientMods)try{
   var all=LobbyClientMods.Snapshot().Where(x=>x!=null&&x.Enabled&&x.CanToggle).OrderBy(x=>x.Id,StringComparer.Ordinal).ToArray();
   if(all.Length<=PeerClientModReport.MaxMods){report.mods=all.Select(x=>new PeerClientModEntry{id=x.Id,name=x.Name,version=x.Version??""}).ToArray();report.available=true;}
  }catch{report.available=false;report.mods=new PeerClientModEntry[0];}
  if(!PeerClientModReportStore.Valid(report,connectionNonce,remoteHostNonce)||System.Text.Encoding.UTF8.GetByteCount(JsonConvert.SerializeObject(report))+16>PeerClientModReport.MaxBytes){report.available=false;report.mods=new PeerClientModEntry[0];}
  try{protocolSend.Invoke(null,new object[]{RequestType,report});}catch{/* Report only, never a match requirement. */}
 }
 internal sealed class PeerClientModView {internal string Name;internal PeerClientModReport Report;}
 internal static PeerClientModView[] PeerClientModViews(){
  if(!InLobby||!IsHost||LobbyManager.lobbyGameStatus!=0)return new PeerClientModView[0];
  var state=AuthoritativeState;if(state==null)return new PeerClientModView[0];
  var live=LiveClientModPeers();peerClientModReports.Prune(live);
  DateTime now=DateTime.UtcNow;
  return state.GetPlayers(false,true).Where(p=>p!=null&&p.IsHumanPlayer&&!LobbyManager.IsLocalPlayer(p)).Select(p=>new PeerClientModView{Name=p.name??"Player",Report=peerClientModReports.Current(Id(p),now)}).ToArray();
 }
}
