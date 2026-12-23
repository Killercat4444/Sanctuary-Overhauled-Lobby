using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using EM.Network;
using EM.Network.Lobby;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static class LobbyChatPlayerColors {
 static readonly LobbyChatColorRules colors=new LobbyChatColorRules();
 static readonly LobbyChatTabRules tabs=new LobbyChatTabRules();
 static EM.UI.LobbyInterface owner;
 static FieldInfo chatField,textField,scrollField;
 static bool installed,viewAttached;static string lastError;
 static float nextRepaint;
 static float? pendingScroll;
 const BindingFlags Fields=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 internal static bool Available {get{return installed;}}
 internal static LobbyChatTabRules Tabs {get{return tabs;}}
 internal static bool TryInstall(Harmony harmony){
  if(installed)return true;
  try{
   var t=typeof(EM.UI.LobbyInterface);
   chatField=t.GetField("chatText",Fields);textField=t.GetField("chatOutputText",Fields);scrollField=t.GetField("chatOutput",Fields);
   var add=t.GetMethod("AddPlayerChatMessage",Fields,null,new[]{typeof(LobbyPlayer),typeof(string)},null);
   var system=t.GetMethod("AddChatMessage",Fields,null,new[]{typeof(string)},null);
   var error=t.GetMethod("AddErrorChatMessage",Fields,null,new[]{typeof(string)},null);
   var clear=t.GetMethod("ClearChatOutput",Fields,null,Type.EmptyTypes,null);
   if(chatField==null||chatField.FieldType!=typeof(List<string>)||textField==null||!typeof(TMP_Text).IsAssignableFrom(textField.FieldType)||scrollField==null||scrollField.FieldType!=typeof(ScrollRect)||add==null||system==null||error==null||clear==null)throw new MissingMemberException("Native lobby chat contract changed.");
   Patch(harmony,add,"BeforeAppend","AfterPlayer");
   Patch(harmony,system,"BeforeAppend","AfterSystem");
   Patch(harmony,error,"BeforeAppend","AfterError");
   Patch(harmony,clear,null,"AfterClear");
   installed=true;return true;
  }catch(Exception ex){SanctuaryLobbyState.Warn("Lobby chat tabs unavailable: "+ex.GetBaseException().Message);return false;}
 }
 static void Patch(Harmony h,MethodInfo target,string before,string after){
  const BindingFlags b=BindingFlags.Static|BindingFlags.NonPublic;var t=typeof(LobbyChatPlayerColors);
  h.Patch(target,prefix:before==null?null:new HarmonyMethod(t.GetMethod(before,b)),postfix:new HarmonyMethod(t.GetMethod(after,b)));
 }
 static List<string> Lines(EM.UI.LobbyInterface lobby){return lobby==null||chatField==null?null:chatField.GetValue(lobby) as List<string>;}
 static ScrollRect Scroll(EM.UI.LobbyInterface lobby){return lobby==null||scrollField==null?null:scrollField.GetValue(lobby) as ScrollRect;}
 static void Bind(EM.UI.LobbyInterface lobby){
  if(!ReferenceEquals(owner,lobby)){owner=lobby;colors.Clear();tabs.Reset();pendingScroll=null;}
 }
 internal struct AppendState {internal string Tail;internal float Scroll;}
 static void BeforeAppend(EM.UI.LobbyInterface __instance,out AppendState __state){
  __state=new AppendState();
  if(!installed)return;
  try{Bind(__instance);var lines=Lines(__instance);if(lines!=null&&lines.Count>0)__state.Tail=lines[lines.Count-1];var scroll=Scroll(__instance);if(scroll!=null)__state.Scroll=pendingScroll??scroll.verticalNormalizedPosition;}catch{}
 }
 static void AfterPlayer(EM.UI.LobbyInterface __instance,LobbyPlayer __0,AppendState __state){
  try{
   if(!installed||__0==null)return;
   Append(__instance,__state,true,false,SanctuaryLobbyState.Id(__0));
  }catch{}
 }
 static void AfterSystem(EM.UI.LobbyInterface __instance,AppendState __state){try{Append(__instance,__state,false,false,0);}catch{}}
 static void AfterError(EM.UI.LobbyInterface __instance,AppendState __state){try{Append(__instance,__state,false,true,0);}catch{}}
 static void Append(EM.UI.LobbyInterface lobby,AppendState state,bool player,bool warning,ulong id){
  if(!installed)return;
  Bind(lobby);var lines=Lines(lobby);
  if(lines==null||lines.Count==0)return;
  var last=lines[lines.Count-1];if(ReferenceEquals(last,state.Tail))return;
  if(player)colors.Track(last,id,ColorFor(id));else colors.TrackSystem(last);
  if(tabs.Append(player,warning)&&viewAttached)pendingScroll=Mathf.Clamp01(state.Scroll);else pendingScroll=null;
  Repaint(lobby);
  var scroll=Scroll(lobby);if(pendingScroll.HasValue&&scroll!=null)scroll.verticalNormalizedPosition=pendingScroll.Value;
 }
 static void AfterClear(EM.UI.LobbyInterface __instance){if(!installed)return;Bind(__instance);colors.Clear();tabs.Reset();pendingScroll=null;}
 static string ColorFor(ulong id){
  var state=SanctuaryLobbyState.AuthoritativeState;
  var p=state==null?null:state.GetPlayers(false,true).FirstOrDefault(x=>x!=null&&x.IsHumanPlayer&&SanctuaryLobbyState.Id(x)==id);
  if(p==null||p.armyID<=0)return null;
  return ColorUtility.ToHtmlStringRGB(SanctuaryLobbyState.ColorFor(id,p.armyID));
 }
 static void Repaint(EM.UI.LobbyInterface lobby){
  var lines=Lines(lobby);var label=textField.GetValue(lobby) as TMP_Text;if(lines==null||label==null)return;
  // Use the existing TMP and ScrollRect; keep native message records unchanged.
  string painted=colors.Display(lines,ColorFor,viewAttached?(bool?)tabs.SystemView:null);
  if(label.text!=painted)label.text=painted;
 }
 internal static void AttachView(){
  if(!installed)return;var lobby=EM.UI.LobbyInterface.Instance;if(lobby==null)return;
  Bind(lobby);viewAttached=true;tabs.Select(false,0);pendingScroll=0;Repaint(lobby);
 }
 internal static void DetachView(){
  viewAttached=false;pendingScroll=null;
  if(owner!=null&&installed)try{Repaint(owner);}catch{}
 }
 internal static void SelectView(bool system){
  if(!viewAttached||owner==null||system==tabs.SystemView)return;
  var scroll=Scroll(owner);pendingScroll=tabs.Select(system,scroll==null?0:pendingScroll??scroll.verticalNormalizedPosition);
  Repaint(owner);
 }
 internal static void Tick(){
  if(!installed||Time.unscaledTime<nextRepaint)return;
  nextRepaint=Time.unscaledTime+.15f;
  try{
   if(!SanctuaryLobbyState.InLobby||LobbyManager.lobbyGameStatus!=0){Bind(null);return;}
   var lobby=EM.UI.LobbyInterface.Instance;if(lobby==null)return;
   Bind(lobby);Repaint(lobby);
   if(pendingScroll.HasValue){var scroll=Scroll(lobby);if(scroll!=null){Canvas.ForceUpdateCanvases();scroll.verticalNormalizedPosition=pendingScroll.Value;}pendingScroll=null;}
   lastError=null;
  }catch(Exception ex){string reason=ex.GetBaseException().Message;if(lastError!=reason){lastError=reason;SanctuaryLobbyState.Warn("Lobby chat view unavailable: "+reason);}}
 }
 internal static void Reset(){DetachView();Bind(null);nextRepaint=0;}
}
