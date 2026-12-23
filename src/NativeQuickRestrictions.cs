using UnityEngine;
using UnityEngine.UI;
using TMPro;

public static partial class SanctuaryLobbyUi {
 static readonly string[] quickRestrictionKeys={"noAir","noLand","noNaval","noNukes"};
 static readonly string[] quickRestrictionLabels={"No Air","No Land","No Naval","No Nukes"};
 static readonly Button[] quickRestrictionButtons=new Button[4];
 static void BuildQuickRestrictions(float w){
  Label(settingsContent,"UNIT RESTRICTIONS",new Rect(8,310,w-16,23),18,Accent);
  float width=(w-24)/2;
  for(int i=0;i<quickRestrictionKeys.Length;i++){
   string key=quickRestrictionKeys[i];
   var button=Button(settingsContent,quickRestrictionLabels[i],new Rect(8+(i%2)*(width+8),337+(i/2)*33,width,30),()=>{
    string reason;
    if(!LobbyUnitRestrictions.SetQuickRestriction(key,!LobbyUnitRestrictions.QuickRestrictionOn(key),out reason))Message(reason);
    RefreshQuickRestrictions();Invalidate();
   });
   quickRestrictionButtons[i]=button;
  }
  RefreshQuickRestrictions();
 }
 static void RefreshQuickRestrictions(){
  for(int i=0;i<quickRestrictionKeys.Length;i++){
   var button=quickRestrictionButtons[i];if(button==null)continue;
   bool on=LobbyUnitRestrictions.QuickRestrictionOn(quickRestrictionKeys[i]);
   StableRestrictionButton(button,button.GetComponentInChildren<TextMeshProUGUI>(),on,LobbyUnitRestrictions.CanToggleQuick(quickRestrictionKeys[i]),quickRestrictionLabels[i]+(on?"  [ON]":"  [OFF]"));
  }
 }
}


