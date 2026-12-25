using System;
using System.Collections.Generic;
using System.Linq;
using EM.Network;
using EM.Network.Lobby;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static partial class SanctuaryLobbyUi {
 static Button fillPersonality,editAllAi;
 static TextMeshProUGUI personalityLabel;
 static void BuildAiToolbar(RectTransform roster,float width){
  fillAi=Button(roster,"FILL AI",new Rect(12,402,104,30),()=>{LobbyBulkAi.StartFill();Invalidate();});
  fillPersonality=Dropdown(roster,"Game default",new Rect(121,402,226,30),OpenFillPersonality);
  personalityLabel=fillPersonality.GetComponentInChildren<TextMeshProUGUI>();
  editAllAi=Button(roster,"EDIT ALL AI SETTINGS",new Rect(361,402,188,30),OpenAllAi);
  removeAi=Button(roster,"REMOVE AI",new Rect(557,402,114,30),()=>{LobbyBulkAi.StartRemove();Invalidate();});
  bulkStatus=Label(roster,"",new Rect(685,402,width-697,30),12,Muted);
  bulkStatus.enableWordWrapping=true;
 }
 static void RefreshAiToolbar(bool host){
  fillAi.gameObject.SetActive(host);fillPersonality.gameObject.SetActive(host);
  editAllAi.gameObject.SetActive(host);removeAi.gameObject.SetActive(host);
  bulkStatus.text=host?LobbyBulkAi.Status??"":"";
  if(!host)return;
  fillAi.interactable=LobbyBulkAi.CanFill;
  editAllAi.interactable=removeAi.interactable=LobbyBulkAi.CanRemove;
  fillPersonality.interactable=!LobbyBulkAi.IsRunning&&!LobbyPresetRuntime.IsApplying&&SanctuaryLobbyState.CanEdit&&!LobbyManager.isLocked;
  personalityLabel.text=LobbyBulkAi.FillPersonality??"Game default AI";
 }
 static string[] PersonalityNames(){
  return LobbyRosterNativeData.AiNames().Where(n=>!string.IsNullOrWhiteSpace(n)).Distinct(StringComparer.Ordinal).ToArray();
 }
 static void OpenFillPersonality(){
  var items=new string[]{null}.Concat(PersonalityNames()).Select(n=>new Option(n??"Game default AI",()=>{
   if(!LobbyBulkAi.ChoosePersonality(n))Message("That personality is no longer available.");
   Invalidate();
  })).ToArray();
  OpenChoices(fillPersonality.GetComponent<RectTransform>(),items);
 }

 static void OpenAllAi(){
  var opened=LobbyBulkAi.BeginEdit();
  if(opened==null){Message("Wait for the AI roster to synchronize.");return;}
  var current=opened.Actors.OfType<LobbyPlayer>().Where(a=>a.type==EM.Core.PlayerType.AI).Select(a=>a.aiSettings).ToArray();
  if(current.Any(a=>a==null)){Message("Wait for AI settings to synchronize.");return;}
  var p=Modal("EDIT ALL AI SETTINGS",864,572);
  Label(p,"Only settings you change will apply to all "+current.Length+" AI players. Mixed values stay separate until changed.",new Rect(20,48,824,26),14,Muted);
  var changes=new SortedDictionary<int,Action<LobbyAISettings>>();
  var status=Label(p,"",new Rect(20,474,824,28),14,Muted);
  var apply=Button(p,"APPLY TO ALL ("+current.Length+")",new Rect(630,516,214,36),()=>{
   var edits=changes.Values.ToArray();
   if(edits.Length==0)return;
   if(!LobbyBulkAi.StartEdit(opened,a=>{foreach(var edit in edits)edit(a);})){
    status.text="Roster or AI settings changed. Reopen this panel and check the available personalities.";return;
   }
   CloseModal();Invalidate();
  });
  Action update=()=>{
   apply.interactable=changes.Count>0;
   status.text=changes.Count==0?"No changes selected.":changes.Count+(changes.Count==1?" setting":" settings")+" selected. Choose Keep to undo an individual change.";
  };
  Action<int,string,string[],Func<LobbyAISettings,string>,Action<LobbyAISettings,int>> field=(id,title,values,read,write)=>{
   float x=id<7?20:444,y=111+(id%7)*49;
   Label(p,title,new Rect(x,y,166,34),14,Color.white);
   var distinct=current.Select(read).Distinct().ToArray();
   string keep="Keep ("+(distinct.Length==1?distinct[0]:"mixed")+")";
   Button control=null;
   control=Dropdown(p,keep,new Rect(x+168,y,232,34),()=>{
    var menu=new[]{keep}.Concat(values).Select((value,i)=>new Option(value,()=>{
     if(i==0)changes.Remove(id);else changes[id]=a=>write(a,i-1);
     var label=control.GetComponentInChildren<TextMeshProUGUI>();
     label.text=value;label.color=i==0?Muted:Accent;update();
    })).ToArray();
    OpenChoices(control.GetComponent<RectTransform>(),menu);
   });
   var text=control.GetComponentInChildren<TextMeshProUGUI>();text.fontSize=13;text.color=Muted;
  };
  Label(p,"PERSONALITY AND FORCES",new Rect(20,79,400,25),14,Accent);
  Label(p,"ECONOMY AND BASES",new Rect(444,79,400,25),14,Accent);
  var names=PersonalityNames();var levels=new[]{"easy","medium","hard"};
  var toggle=new[]{"Off","On"};var counts=Enumerable.Range(0,6).Select(n=>n.ToString()).ToArray();
  field(0,"Personality",names,a=>a.modName,(a,i)=>a.modName=names[i]);
  field(1,"Difficulty",new[]{"Easy","Medium","Hard"},a=>a.difficulty,(a,i)=>a.difficulty=levels[i]);
  field(2,"Unit limit",new[]{"Unlimited"}.Concat(Enumerable.Range(1,30).Select(n=>(n*100).ToString())).ToArray(),a=>a.maximumUnitCount==0?"Unlimited":a.maximumUnitCount.ToString(),(a,i)=>a.maximumUnitCount=i*100);
  field(3,"Land",toggle,a=>a.landEnabled?"On":"Off",(a,i)=>a.landEnabled=i==1);
  field(4,"Air",toggle,a=>a.airEnabled?"On":"Off",(a,i)=>a.airEnabled=i==1);
  field(5,"Water",toggle,a=>a.waterEnabled?"On":"Off",(a,i)=>a.waterEnabled=i==1);
  field(7,"Use multiplier",toggle,a=>a.multiplierEnabled?"On":"Off",(a,i)=>a.multiplierEnabled=i==1);
  field(8,"Income and build",Enumerable.Range(1,60).Select(n=>(n*10)+"%").ToArray(),a=>Mathf.RoundToInt(a.incomeAndBuildMultiplier*100)+"%",(a,i)=>a.incomeAndBuildMultiplier=(i+1)/10f);
  field(9,"Increase over time",toggle,a=>a.multiplierChangeOverTimeEnabled?"On":"Off",(a,i)=>a.multiplierChangeOverTimeEnabled=i==1);
  field(10,"Start at minute",Enumerable.Range(2,11).Select(n=>(n*5).ToString()).ToArray(),a=>a.multiplierChangeStartMinute.ToString(),(a,i)=>a.multiplierChangeStartMinute=10+i*5);
  field(11,"Gain per minute",Enumerable.Range(0,51).Select(n=>n+"%").ToArray(),a=>Mathf.RoundToInt(a.multiplierChangePerMinute*100)+"%",(a,i)=>a.multiplierChangePerMinute=i/100f);
  field(12,"Expansions",counts,a=>a.expansionCount.ToString(),(a,i)=>a.expansionCount=i);
  field(13,"Outposts",counts,a=>a.outpostCount.ToString(),(a,i)=>a.outpostCount=i);
  Button(p,"CANCEL",new Rect(20,516,130,36),CloseModal);
  update();
 }
}
