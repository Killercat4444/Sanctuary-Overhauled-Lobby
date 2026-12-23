using TMPro;
using UnityEngine;
using UnityEngine.UI;
public static partial class SanctuaryLobbyUi {
 static TextMeshProUGUI playerChatTab,systemChatTab;
 static void BuildChatTabs(){
  if(!LobbyChatPlayerColors.Available){Label(chatCard,"CHAT",new Rect(14,6,120,25),18,Accent);return;}
  playerChatTab=Button(chatCard,"CHAT",new Rect(14,4,118,26),()=>{LobbyChatPlayerColors.SelectView(false);RefreshChatTabs();}).GetComponentInChildren<TextMeshProUGUI>();
  systemChatTab=Button(chatCard,"SYSTEMS",new Rect(140,4,180,26),()=>{LobbyChatPlayerColors.SelectView(true);RefreshChatTabs();}).GetComponentInChildren<TextMeshProUGUI>();
 }
 static void RefreshChatTabs(){
  if(playerChatTab==null||systemChatTab==null)return;
  var t=LobbyChatPlayerColors.Tabs;
  playerChatTab.text=t.PlayerUnread>0?"CHAT ("+t.PlayerUnread+")":"CHAT";
  systemChatTab.text=t.SystemUnread>0?"SYSTEMS ("+t.SystemUnread+")":"SYSTEMS";
  playerChatTab.color=t.SystemView?Muted:Accent;
  systemChatTab.color=t.HasWarning?new Color(1f,.34f,.31f):t.SystemView?Accent:Muted;
 }
 static void ReleaseChatTabs(){LobbyChatPlayerColors.DetachView();playerChatTab=systemChatTab=null;}
}
