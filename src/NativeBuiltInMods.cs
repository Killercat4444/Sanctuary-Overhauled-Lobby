using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using MatchLobby = Sanctuary.ModApi.Lobby;
using ModCatalog = Sanctuary.ModApi.ModCatalog;

public static partial class SanctuaryLobbyUi {
 static RectTransform builtInMods;
 static string builtInModsKey;
 static string builtInModsFeedback;
 static void OpenBuiltInMods(){
  if(rootRect==null)return;
  CloseModal();
  if(UnityEngine.EventSystems.EventSystem.current!=null)UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
  builtInModsFeedback=null;
  builtInMods=Modal("MATCH MODS",Mathf.Min(780,rootRect.rect.width-30),Mathf.Min(460,rootRect.rect.height-30));
  builtInMods.GetComponent<Image>().color=new Color(.047f,.09f,.14f,1);
  builtInModsKey=null;
  RefreshBuiltInMods();
 }
 static void RefreshBuiltInMods(){
  if(refreshShieldOption!=null){refreshShieldOption();return;}
  if(builtInMods==null)return;
  bool edit=CanEditMatchModSelection();
  bool refresh=MatchModCompatibilityRefresh.CanRefresh(edit,MatchLobby.Settling);
  var catalog=ModCatalog.GameplayMods.Where(m=>m!=null).OrderBy(m=>m.Name,StringComparer.OrdinalIgnoreCase).ThenBy(m=>m.Id,StringComparer.Ordinal).ToArray();
  var gameplayIds=new System.Collections.Generic.HashSet<string>(catalog.Select(m=>m.Id),StringComparer.Ordinal);
  string localStatus;var local=LobbyClientMods.DisplaySnapshot(out localStatus);
  var selected=MatchLobby.Selection.Where(m=>m!=null).ToArray();
  var players=MatchLobby.Players.Where(p=>p!=null).ToArray();
  var peerReports=SanctuaryLobbyState.PeerClientModViews();
  bool share=SanctuaryLobbyState.ShareClientModsEnabled,canShare=SanctuaryLobbyState.CanShareClientMods;
  string peerReportKey=Newtonsoft.Json.JsonConvert.SerializeObject(peerReports.Select(p=>new{p.Name,p.Report}).Select(p=>new{p.Name,Shared=p.Report==null?false:p.Report.share,Available=p.Report==null?false:p.Report.available,Mods=p.Report==null?null:p.Report.mods}));
  string reason=MatchLobby.StartBlockedReason;
  string status=builtInModsFeedback??(MatchLobby.Settling?"Synchronizing gameplay mods...":!string.IsNullOrWhiteSpace(reason)?reason:edit?"Host controls | Changes also appear in Remmy's Mods menu":"View only | Only the host can change match mods");
  string key=MatchLobby.ChangeCounter+"|"+ModCatalog.Version+"|"+edit+"|"+refresh+"|"+share+"|"+canShare+"|"+peerReportKey+"|"+status+"|"+string.Join("|",players.Select(p=>p.PlayerId+":"+p.State+":"+p.Detail).ToArray());
  key+="|local:"+LobbyClientMods.Fingerprint(local,localStatus);
  if(key==builtInModsKey)return;
  builtInModsKey=key;
  float w=builtInMods.rect.width,h=builtInMods.rect.height;
  var prior=builtInMods.Find("Match mod contents");
  var oldScroll=prior==null?null:prior.GetComponentInChildren<ScrollRect>();
  float scroll=oldScroll==null?1:oldScroll.verticalNormalizedPosition;
  if(prior!=null){prior.gameObject.SetActive(false);prior.SetParent(null,false);UnityEngine.Object.Destroy(prior.gameObject);}
  var body=Element(builtInMods,"Match mod contents").GetComponent<RectTransform>();Stretch(body);
  var desc=Label(body,status,new Rect(18,48,w-36,31),13,Muted);desc.richText=false;desc.enableWordWrapping=true;
  var pending=selected.Where(s=>!catalog.Any(m=>string.Equals(m.Id,s.Id,StringComparison.Ordinal))).ToArray();
  float rowHeight=48, listHeight=h-145;
  RectTransform viewport;var content=Scroll(body,new Rect(18,83,w-36,listHeight),out viewport,true);
  float width=viewport.rect.width-4,y=0;
  foreach(var m in catalog){
   string id=m.Id;bool on=selected.Any(s=>string.Equals(s.Id,id,StringComparison.Ordinal));bool desired=!on;
   AddMatchModRow(content,width,ref y,rowHeight,m.Name,m.Version,on,edit,()=>SetMatchMod(id,desired),(LobbyAutoEnable.Available&&LobbyAutoEnable.Eligible(id)||HasShieldOption(id))?(Action)(()=>OpenMatchModSettings(id,m.Name)):null);
  }
  foreach(var m in pending)AddMatchModRow(content,width,ref y,rowHeight,m.Name,m.Version,true,false,null,null);
  if(y==0){Label(content,"No gameplay mods available.",new Rect(10,0,width-20,40),14,Muted);y=45;}
  if(local.Length>0){
   Label(content,"INSTALLED LOCAL MODS",new Rect(10,y+5,width-20,24),13,Accent);y+=31;
   Label(content,localStatus??"Local to this PC. Each player controls their own client mods.",new Rect(10,y,width-20,24),12,Muted);y+=28;
   foreach(var m in local){
    var row=Panel(content,"Local mod row",new Rect(0,y,width,rowHeight-4),new Color(.075f,.145f,.21f,1));
    var title=Label(row,m.Name??m.Id,new Rect(10,1,width-167,23),15,Color.white);title.richText=false;title.overflowMode=TextOverflowModes.Ellipsis;
    var version=Label(row,string.IsNullOrWhiteSpace(m.Version)?"Installed":"v"+m.Version,new Rect(10,23,width-167,17),11,Muted);version.richText=false;
    bool editLocal=m.CanToggle&&LobbyClientMods.CanEdit(MatchLobby.InLobby,MatchLobby.MatchUnderway);
    bool desired=!m.Enabled;string localId=m.Id;
    if(m.Known){
     var localButton=Button(row,m.CanToggle?(m.Enabled?"ON":"OFF"):"REQUIRED",new Rect(width-145,7,91,30),()=>SetLocalMod(localId,desired));
     localButton.targetGraphic.color=m.Enabled?new Color(.13f,.40f,.56f,1):new Color(.078f,.14f,.20f,1);localButton.interactable=editLocal;
    }else Label(row,"UNAVAILABLE",new Rect(width-145,6,136,31),11,Muted);
    if(m.CanToggle&&LobbyClientSettings.HasSettings(localId)){
     var gear=Button(row,"",new Rect(width-48,7,36,30),()=>OpenLocalClientSettings(localId,m.Name));gear.interactable=editLocal;gear.gameObject.name="Local mod settings";Glyph(gear.transform,2,new Rect(9,6,18,18),editLocal?Accent:Muted);
    }
    y+=rowHeight;
   }
  }
  if(players.Length>0){
   Label(content,"PLAYER COMPATIBILITY",new Rect(10,y+5,width-122,24),13,Accent);
   var refreshButton=Button(content,"REFRESH",new Rect(width-110,y+3,100,27),RefreshPeerModCompatibility);
   refreshButton.interactable=refresh;y+=35;
   foreach(var p in players){var line=Label(content,(p.Name??"Player")+"   |   "+(string.IsNullOrWhiteSpace(p.Detail)?p.State.ToString():p.Detail),new Rect(10,y,width-20,30),13,Muted);line.richText=false;line.overflowMode=TextOverflowModes.Ellipsis;y+=30;}
  }
  // Client-only mods are a separate voluntary report, never native match compatibility.
  Label(content,"CLIENT MOD REPORTS",new Rect(10,y+8,width-20,24),13,Accent);y+=38;
  if(MatchLobby.IsHost){
   var explainer=Label(content,"Self-reported and unverified. Not a cheat check or match requirement.",new Rect(10,y,width-20,31),12,Muted);explainer.enableWordWrapping=true;y+=34;
   if(peerReports.Length==0){Label(content,"No other players.",new Rect(10,y,width-20,24),12,Muted);y+=27;}
   foreach(var peer in peerReports){
    var heading=Label(content,peer.Name+" | "+(peer.Report==null?"Not shared / unavailable":!peer.Report.available?"Shared | enumeration unavailable":"Shared | "+peer.Report.mods.Length+" enabled client mod(s)"),new Rect(10,y,width-20,29),14,Color.white);heading.richText=false;y+=30;
    if(peer.Report!=null&&peer.Report.available)foreach(var mod in peer.Report.mods){
     var modline=Label(content,"    "+mod.name+(string.IsNullOrEmpty(mod.version)?"":"  v"+mod.version),new Rect(10,y,width-20,24),12,Muted);modline.richText=false;y+=25;
    }
   }
  }else{
   var disclosure=Label(content,"Share enabled client-only mod names and versions with this lobby host? Optional; not required to play.",new Rect(10,y,width-130,48),12,Muted);disclosure.enableWordWrapping=true;
   var shareButton=Button(content,share?"SHARING":"SHARE OFF",new Rect(width-110,y+8,100,30),()=>{SanctuaryLobbyState.SetClientModsSharing(!share);builtInModsKey=null;RefreshBuiltInMods();});
   shareButton.interactable=canShare||share;shareButton.targetGraphic.color=share?new Color(.13f,.40f,.56f,1):new Color(.078f,.14f,.20f,1);y+=54;
  }
  SetHeight(content, Mathf.Max(listHeight,y));
  Canvas.ForceUpdateCanvases();
  content.GetComponentInParent<ScrollRect>().verticalNormalizedPosition=scroll;
  Button(body,"CLOSE",new Rect(w-139,h-45,120,30),CloseModal);
  Label(body,selected.Length+" match mods enabled  |  "+local.Length+" local installed",new Rect(18,h-45,w-175,30),14,Accent);
 }
 static void SetLocalMod(string id,bool desired){
  string reason;builtInModsFeedback=LobbyClientMods.TrySet(id,desired,out reason)?null:reason;
  builtInModsKey=null;Invalidate();RefreshBuiltInMods();
 }
 static void RefreshPeerModCompatibility(){
  string error;
  bool started=MatchModCompatibilityRefresh.TryRefresh(CanEditMatchModSelection(),MatchLobby.Settling,out error);
  builtInModsFeedback=started?null:error;builtInModsKey=null;Invalidate();RefreshBuiltInMods();
 }
 static bool CanEditBuiltInMods(){
  return MatchLobby.IsHost&&MatchLobby.CanChangeSelection&&!MatchLobby.Settling&&!EM.Network.LobbyManager.isLocked&&!LobbyBulkAi.IsRunning&&!LobbyPresetRuntime.IsApplying;
 }
 // Selection may be changed while compatibility is checking or a peer lacks a mod.
 // Native API remains authoritative; never bypass its start or lobby-lock guards.
 static bool CanEditMatchModSelection(){
  return MatchModCompatibilityWarnings.CanSelect(MatchLobby.IsHost,MatchLobby.CanChangeSelection,EM.Network.LobbyManager.isLocked,LobbyBulkAi.IsRunning,LobbyPresetRuntime.IsApplying);
 }
 static void SetMatchMod(string id,bool value){
  if(!CanEditMatchModSelection())return;
  builtInModsFeedback=MatchLobby.SetSelected(id,value)?null:"Mod selection could not be changed. See Remmy's Mods menu for details.";
  builtInModsKey=null;Invalidate();RefreshBuiltInMods();
 }
 static void AddMatchModRow(RectTransform content,float w,ref float y,float height,string name,string version,bool on,bool edit,Action toggle,Action settings){
  var row=Panel(content,"Mod row",new Rect(0,y,w,height-4),new Color(.075f,.145f,.21f,1));
  var title=Label(row,name??"Unnamed mod",new Rect(10,1,w-167,23),15,Color.white);title.richText=false;title.overflowMode=TextOverflowModes.Ellipsis;
  var meta=Label(row,string.IsNullOrWhiteSpace(version)?"Gameplay mod":"v"+version,new Rect(10,23,w-167,17),11,Muted);meta.richText=false;
  var button=Button(row,on?"ON":"OFF",new Rect(w-145,7,91,30),toggle);button.targetGraphic.color=on?new Color(.13f,.40f,.56f,1):new Color(.078f,.14f,.20f,1);button.interactable=edit;
  var gear=Button(row,"",new Rect(w-48,7,36,30),settings);
  gear.gameObject.name="Mod settings";
  Glyph(gear.transform,2,new Rect(9,6,18,18),settings==null?Muted:Accent);
  gear.interactable=settings!=null;
  y+=height;
 }
 const string DycomId="com.dycom.faction", ShieldOption="shieldOverlapFix";
 static Action refreshShieldOption;

 static bool HasShieldOption(string id){
  if(!string.Equals(id,DycomId,StringComparison.Ordinal))return false;
  var mod=ModCatalog.Find(id);
  return mod!=null&&mod.Manifest.Options.Any(o=>o.Key==ShieldOption&&o.Type==Sanctuary.ModApi.ModOptionType.Toggle);
 }

 // Read the same selection as Remmy's Mods panel, including pending host changes.
 // A missing option is unavailable, not a separate local preference.
 static bool TryReadShieldOption(out bool enabled){
  enabled=false;
  var mod=MatchLobby.Selection.FirstOrDefault(m=>m!=null&&m.Id==DycomId);
  string value;
  return mod!=null&&mod.Options!=null&&mod.Options.TryGetValue(ShieldOption,out value)&&bool.TryParse(value,out enabled);
 }

 static void AddShieldOption(RectTransform panel,float w,float y){
  Label(panel,"Shield overlap fix",new Rect(18,y,w-142,28),14,Color.white);
  var hint=Label(panel,"",new Rect(18,y+27,w-142,34),12,Muted);
  hint.enableWordWrapping=true;
  bool rejected=false;
  var button=Button(panel,"",new Rect(w-112,y+7,92,31),()=>{
   bool current;
   if(!CanEditBuiltInMods()||!TryReadShieldOption(out current))return;
   rejected=!MatchLobby.SetOption(DycomId,ShieldOption,current?"false":"true");
   Invalidate();
   if(refreshShieldOption!=null)refreshShieldOption();
  });
  button.name="Shield overlap fix";
  var text=button.GetComponentInChildren<TextMeshProUGUI>();
  refreshShieldOption=()=>{
   bool enabled;
   bool selected=TryReadShieldOption(out enabled);
   bool editable=selected&&CanEditBuiltInMods();
   button.interactable=editable;
   text.text=!selected?"-":enabled?"ON":"OFF";
   button.targetGraphic.color=enabled?new Color(.13f,.40f,.56f,1):new Color(.078f,.14f,.20f,1);
   hint.text=!selected?"Enable Dycom Faction in Match Mods first.":
    !MatchLobby.IsHost?"Only the host can change this setting.":
    MatchLobby.Settling?"Synchronizing with players...":
    !editable?"Match settings are locked.":
    rejected?"Change failed. Try again in Remmy's Mods menu.":
    "Joins overlapping shield visuals for all factions.";
  };
  refreshShieldOption();
 }

 static void OpenMatchModSettings(string id,string name){
  bool autoAvailable=LobbyAutoEnable.Available&&LobbyAutoEnable.Eligible(id),shield=HasShieldOption(id);
  if(!autoAvailable&&!shield)return;
  float w=Mathf.Min(588,rootRect.rect.width-30);
  float h=shield?(autoAvailable?298:208):196;
  var panel=Modal("MOD SETTINGS",w,h);
  panel.GetComponent<Image>().color=new Color(.047f,.09f,.14f,1);
  var mod=Label(panel,name??"Gameplay mod",new Rect(18,43,w-36,28),15,Muted);mod.richText=false;mod.overflowMode=TextOverflowModes.Ellipsis;
  if(autoAvailable){
   bool on=LobbyAutoEnable.Get(id);
   var question=Label(panel,"Automatically turn on when making a new lobby?",new Rect(18,81,w-142,41),14,Color.white);question.enableWordWrapping=true;
   Button toggle=null;
   toggle=Button(panel,on?"ON":"OFF",new Rect(w-112,85,92,31),()=>{
    LobbyAutoEnable.Set(id,!on);on=!on;
    toggle.GetComponentInChildren<TextMeshProUGUI>().text=on?"ON":"OFF";
    toggle.targetGraphic.color=on?new Color(.13f,.40f,.56f,1):new Color(.078f,.14f,.20f,1);
   });
   toggle.targetGraphic.color=on?new Color(.13f,.40f,.56f,1):new Color(.078f,.14f,.20f,1);
   Label(panel,"Only applies to new lobbies you host.",shield?new Rect(18,120,w-36,26):new Rect(18,133,w-160,37),12,Muted);
  }
  if(shield){
   if(autoAvailable)Panel(panel,"Divider",new Rect(18,155,w-36,1),new Color(.15f,.30f,.40f,1));
   AddShieldOption(panel,w,autoAvailable?169:79);
  }
  Button(panel,"BACK",new Rect(w-130,h-50,110,32),OpenBuiltInMods);
 }
}
