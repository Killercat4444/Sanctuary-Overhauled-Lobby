using System;
using System.Collections.Generic;
using System.Linq;
using EM.Core;
using EM.Network;

internal static class PresetAiColorRules {
 // Reserve all human and unselected-AI colors before processing the saved
 // colors. First claim all exact desired colors, then use existing/free
 // colors for conflicts. This permits swaps independent of dictionary order.
 internal static Dictionary<int,int> Plan(IDictionary<int,int> desired,IDictionary<int,int> current,IEnumerable<int> reserved,int count,out int[] conflicts){
  var result=new Dictionary<int,int>();var used=new HashSet<int>(reserved);
  var fallback=new List<int>();
  foreach(var pair in desired.OrderBy(x=>x.Key)){
   if(pair.Value>=0&&pair.Value<count&&used.Add(pair.Value))result[pair.Key]=pair.Value;
   else fallback.Add(pair.Key);
  }
  foreach(int army in fallback){int old;if(current.TryGetValue(army,out old)&&old>=0&&old<count&&used.Add(old)){result[army]=old;continue;}
   for(int i=0;i<count;i++)if(used.Add(i)){result[army]=i;break;}
  }
  conflicts=fallback.ToArray();return result;
 }
}
public static partial class SanctuaryLobbyState {
 internal static int? CapturePresetAiColor(int army){
  if(Mode!=SanctuaryLobbyMode.Overhauled)return null;
  var state=AuthoritativeState;if(state==null)throw new InvalidOperationException("Lobby state unavailable.");var p=state.GetPlayerAtSlot(army);if(p==null||p.type!=EM.Core.PlayerType.AI)throw new InvalidOperationException("AI color seat no longer exists.");
  RefreshOccupiedSeatColors();int color;if(!seatColors.TryGetValue(army,out color)||color<0||color>=Palette.Length)throw new InvalidOperationException("AI color is not synchronized yet.");return color;
 }
 internal static bool ApplyPresetAiColors(Dictionary<int,int> desired,out string warning){
  warning=null;if(desired==null||desired.Count==0)return true;
  if(Mode!=SanctuaryLobbyMode.Overhauled){warning="AI colors need Overhauled Lobby mode; vanilla army colors are unchanged.";return true;}
  if(!InLobby||!IsHost||!CanEdit||!PrivateContracts||LobbyManager.isLocked||LobbyBulkAi.IsRunning){warning="Only the unlocked host can restore AI colors.";return false;}
  var state=AuthoritativeState;if(state==null){warning="Lobby state unavailable.";return false;}
  foreach(var pair in desired){var p=state.GetPlayerAtSlot(pair.Key);if(p==null||p.type!=EM.Core.PlayerType.AI||pair.Value<0||pair.Value>=Palette.Length){warning="The saved AI color assignment is invalid for army "+pair.Key+".";return false;}}
  RefreshOccupiedSeatColors();
  var reserved=entries.Values.Select(e=>e.color).Concat(seatColors.Where(s=>!desired.ContainsKey(s.Key)).Select(s=>s.Value));
  int[] conflicts;var plan=PresetAiColorRules.Plan(desired,seatColors,reserved,Palette.Length,out conflicts);
  if(plan.Count!=desired.Count){warning="There are not enough free colors to restore the AI.";return false;}
  // Apply all owners together before native reconciliation / broadcast. Native
  // human preference entries are never written, and unplanned AI are retained.
  foreach(var pair in plan){var p=state.GetPlayerAtSlot(pair.Key);occupiedColorOwners[OwnerKey(p,3)]=pair.Value;seatColors[pair.Key]=pair.Value;}
  foreach(var p in state.GetPlayers(true,true))p.isReady=false;
  Revision++;BroadcastState();BroadcastSnapshot();
  if(conflicts.Length>0)warning="Saved AI colors for armies "+string.Join(", ",conflicts)+" were occupied. Those AI kept or received free colors; player colors were preserved.";
  return true;
 }
}

