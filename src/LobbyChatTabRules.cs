internal sealed class LobbyChatTabRules {
 internal bool SystemView {get;private set;}
 internal int SystemUnread {get;private set;}
 internal int PlayerUnread {get;private set;}
 internal bool HasWarning {get;private set;}
 float playerScroll,systemScroll;
 internal void Reset(){SystemView=false;SystemUnread=PlayerUnread=0;HasWarning=false;playerScroll=systemScroll=0;}
 internal bool Append(bool player,bool warning){
  bool hidden=player==SystemView;
  if(hidden){
   if(player)PlayerUnread=System.Math.Min(999,PlayerUnread+1);
   else{SystemUnread=System.Math.Min(999,SystemUnread+1);HasWarning|=warning;}
  }
  return hidden;
 }
 internal float Select(bool system,float scroll){
  if(SystemView)systemScroll=scroll;else playerScroll=scroll;
  SystemView=system;
  if(system){SystemUnread=0;HasWarning=false;return systemScroll;}
  PlayerUnread=0;return playerScroll;
 }
}
