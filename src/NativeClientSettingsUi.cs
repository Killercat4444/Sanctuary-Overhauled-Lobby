using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
public static partial class SanctuaryLobbyUi {
 static void OpenLocalClientSettings(string id,string name){
  float w=Mathf.Min(650,rootRect.rect.width-30),h=Mathf.Min(460,rootRect.rect.height-30);
  var panel=Modal("CLIENT MOD SETTINGS",w,h);
  panel.GetComponent<Image>().color=new Color(.047f,.09f,.14f,1);
  Label(panel,name??"Client mod",new Rect(18,43,w-36,26),15,Color.white);
  Label(panel,"Local to this PC only | Changes apply through the mod's native settings.",new Rect(18,69,w-36,29),12,Muted);
  var status=Label(panel,"",new Rect(18,h-81,w-36,30),12,Muted);status.enableWordWrapping=true;
  RectTransform vp;var content=Scroll(panel,new Rect(18,102,w-36,h-195),out vp,true);
  float width=vp.rect.width-4,y=0;
  LobbyClientSettings.Setting[] settings;
  try{settings=LobbyClientSettings.Snapshot(id);}catch{settings=new LobbyClientSettings.Setting[0];status.text="Native settings are unavailable.";}
  if(settings.Length==0){var empty=Label(content,"No supported non-sensitive settings are available.",new Rect(10,0,width-20,42),13,Muted);empty.enableWordWrapping=true;y+=45;}
  string section=null;
  foreach(var setting in settings){
   if(section!=setting.Section){section=setting.Section;Label(content,section,new Rect(10,y,width-20,27),13,Accent);y+=30;}
   var row=Panel(content,"Client setting",new Rect(0,y,width,52),new Color(.075f,.145f,.21f,1));
   Label(row,setting.Key,new Rect(10,2,width-190,24),14,Color.white);
   Label(row,setting.Description??"",new Rect(10,25,width-190,22),11,Muted);
   var controlRect=new Rect(width-170,9,160,34);
   if(setting.Type==typeof(bool)){
    Button toggle=null;
    toggle=Button(row,setting.Value=="True"?"ON":"OFF",controlRect,()=>{
     bool next=setting.Value!="True";string reason;
     if(!LobbyClientSettings.TrySet(id,setting,next?"True":"False",out reason)){status.text=reason;return;}
     setting.Value=next?"True":"False";toggle.GetComponentInChildren<TextMeshProUGUI>().text=next?"ON":"OFF";toggle.targetGraphic.color=next?new Color(.13f,.40f,.56f,1):new Color(.078f,.14f,.20f,1);status.text="Setting saved.";
    });
    toggle.targetGraphic.color=setting.Value=="True"?new Color(.13f,.40f,.56f,1):new Color(.078f,.14f,.20f,1);
   }else if(setting.Choices!=null&&setting.Choices.Length>0){
    Button picker=null;picker=Button(row,setting.Value,controlRect,()=>OpenChoices(picker.GetComponent<RectTransform>(),setting.Choices.Select(choice=>new Option(choice,()=>{string reason;if(LobbyClientSettings.TrySet(id,setting,choice,out reason)){setting.Value=choice;picker.GetComponentInChildren<TextMeshProUGUI>().text=choice;status.text="Setting saved.";}else status.text=reason;})).ToArray()));
   }else{
    var input=Input(row,setting.Value,new Rect(width-170,9,103,34));input.characterLimit=48;
    Button(row,"SET",new Rect(width-61,9,51,34),()=>{string reason;if(LobbyClientSettings.TrySet(id,setting,input.text,out reason)){setting.Value=input.text;status.text="Setting saved.";}else status.text=reason;});
   }
   y+=56;
  }
  SetHeight(content,Mathf.Max(h-195,y));
  Button(panel,"BACK",new Rect(w-138,h-45,120,30),OpenBuiltInMods);
 }
}
