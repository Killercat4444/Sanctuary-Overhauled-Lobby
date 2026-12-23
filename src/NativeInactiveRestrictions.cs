using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MatchLobby = Sanctuary.ModApi.Lobby;
using UnitEntry = Sanctuary.ModApi.UnitEntry;
using UnitCatalog = Sanctuary.ModApi.UnitCatalog;

// Shared by active and inactive MORE. Fixed-height logical lanes allow a
// bounded viewport pool: no Instantiate/Destroy while scrolling/searching.
internal static class RestrictionViewport {
 internal const int Height=54;
 internal static int Pool(double height,int columns){return ((int)Math.Ceiling(height/Height)+2)*columns;}
 internal static int Start(double offset,int count){return Math.Min(Math.Max(0,count-1),Math.Max(0,(int)Math.Floor(offset/Height)));}
}
public static partial class SanctuaryLobbyUi {
 static Action refreshInactiveRestrictions,disposeRestrictionBrowser;
 static Color RestrictedBackground=new Color(.40f,.08f,.10f,1),AllowedBackground=new Color(13/255f,27/255f,40/255f,1);
 static void StableRestrictionButton(Button button,TextMeshProUGUI label,bool selected,bool editable,string caption,Color? captionColor=null){
  var target=selected?RestrictedBackground:AllowedBackground;
  if(button.targetGraphic.color!=target)button.targetGraphic.color=target;
  if(button.interactable!=editable)button.interactable=editable;
  if(label.text!=caption)label.text=caption;
  var color=captionColor??(selected?new Color(1,.65f,.65f,1):Color.white);
  if(label.color!=color)label.color=color;
 }
 sealed class RestrictionItem {internal string Header;internal UnitEntry Unit;internal UnitEntry[] Group;}
 sealed class RestrictionCell {
  internal Button Button; internal TextMeshProUGUI Text,Status,Nickname;internal Image Portrait;internal int Bound=-1;internal RestrictionItem Item;
 }
 static Color RestrictionFactionColor(string tag){
  switch((tag??"").ToUpperInvariant()){
   case "DYCOM":return new Color(240/255f,100/255f,0); // installed Dycom tarmac palette Orange
   case "EDA":return new Color(.42f,.78f,.58f);
   case "CHOSEN":return new Color(.94f,.42f,.42f);
   case "GUARD":return new Color(216/255f,184/255f,90/255f);
   default:return Accent;
  }
 }
 static string RestrictionFactionKey(UnitEntry u){return RestrictionFactionIdentity.Key(u.Mod==null?"stock":u.Mod.Id,u.FactionTag,u.FactionName,u.Id);}
 static void OpenInactiveRestrictions(){
  var panel=Modal("UNIT RESTRICTIONS",Mathf.Min(980,rootRect.rect.width-30),Mathf.Min(690,rootRect.rect.height-30));
  float w=panel.rect.width,h=panel.rect.height;panel.GetComponent<Image>().color=new Color(15/255f,29/255f,43/255f,1);
  var feedback=Label(panel,"Choose restrictions, then Confirm to apply. Back discards edits.",new Rect(18,45,w-36,27),12,Muted);feedback.enableWordWrapping=true;
  var keys=new[]{"noAir","noLand","noNaval","noNukes","noExperimental"};
  var labels=new[]{"No Air","No Land","No Naval","No Nukes","No Experimentals"};
  var buttons=new Button[keys.Length];var buttonLabels=new TextMeshProUGUI[keys.Length];
  float cw=(w-36-(keys.Length-1)*5)/keys.Length;
  Action refresh=null;Action render=null;var selectedKeys=new HashSet<string>(keys.Where(LobbyUnitRestrictions.QuickRestrictionOn),StringComparer.Ordinal);var restricted=new HashSet<string>(LobbyUnitRestrictions.BrowseRestrictedUnits(),StringComparer.Ordinal);var initialUnits=new HashSet<string>(restricted,StringComparer.Ordinal);var initialKeys=new HashSet<string>(selectedKeys,StringComparer.Ordinal);bool editable=LobbyUnitRestrictions.CanEnable;
  for(int i=0;i<keys.Length;i++){
   string key=keys[i];buttons[i]=Button(panel,labels[i],new Rect(18+i*(cw+5),76,cw,32),()=>{
    if(!editable)return;if(!selectedKeys.Add(key))selectedKeys.Remove(key);
    feedback.text="Unsaved changes.";refresh?.Invoke();render?.Invoke();
   });buttonLabels[i]=buttons[i].GetComponentInChildren<TextMeshProUGUI>();buttonLabels[i].enableAutoSizing=false;buttonLabels[i].fontSize=12;
  }
  Label(panel,"SEARCH UNITS",new Rect(18,170,112,28),12,Accent);
  var search=Input(panel,"",new Rect(135,170,w-330,28));
  Button clear=Button(panel,"RESET",new Rect(w-186,170,168,28),()=>{if(!editable)return;restricted.Clear();selectedKeys.Clear();feedback.text="Draft reset. Confirm to apply.";refresh?.Invoke();render?.Invoke();});
  RectTransform viewport;float listHeight=Mathf.Max(70,h-260);
  var content=Scroll(panel,new Rect(18,202,w-36,listHeight),out viewport,true);
  var scroll=content.GetComponentInParent<ScrollRect>();
  float width=viewport.rect.width-4;int columns=width>=660?3:width>=420?2:1;float cellWidth=(width-(columns-1)*6)/columns;
  var rows=new List<RestrictionItem[]>();var cells=new List<RestrictionCell>();var portraits=new RestrictionPortraitCache();
  disposeRestrictionBrowser=()=>{if(panel!=null)panel.gameObject.SetActive(false);portraits.Dispose();};
  var catalog=new UnitEntry[0];
  try{catalog=UnitCatalog.Buildable(MatchLobby.Selection.Where(m=>m!=null&&m.Local!=null).Select(m=>m.Local)).Where(u=>u!=null).OrderBy(u=>u.FactionName,StringComparer.OrdinalIgnoreCase).ThenBy(u=>u.Tech).ThenBy(u=>u.Name,StringComparer.OrdinalIgnoreCase).ToArray();}
  catch(Exception ex){feedback.text="Unit catalogue unavailable: "+SanctuaryLobbyState.Root(ex);}
  var titles=catalog.Distinct().ToDictionary(u=>u, u=>RestrictionUnitNames.Title(u.Id,u.Tech,u.Role,u.Domain));var nicknames=catalog.Distinct().ToDictionary(u=>u,u=>RestrictionUnitNames.Nickname(u.Id,u.Name,titles[u]));
  // A paged strip contains one selected faction at a time. It never alters
  // the shared restriction draft; arrows only page the selector itself.
  var groups=catalog.GroupBy(RestrictionFactionKey).OrderBy(g=>g.Key.Equals("stock:EDA",StringComparison.OrdinalIgnoreCase)?0:g.Key.Equals("stock:CHOSEN",StringComparison.OrdinalIgnoreCase)?1:g.Key.Equals("stock:GUARD",StringComparison.OrdinalIgnoreCase)?2:3).ThenBy(g=>g.First().FactionName,StringComparer.OrdinalIgnoreCase).ToArray();
  int activeFaction=0,tabPage=0;int tabCount=Math.Max(1,Math.Min(7,(int)((w-112)/112)));float tabWidth=(w-112-(tabCount-1)*5)/tabCount;
  var tabButtons=new Button[tabCount];var tabLabels=new TextMeshProUGUI[tabCount];var tabIcons=new Image[tabCount];
  var choices=SanctuaryLobbyState.Choices();var factionIcons=groups.Select(g=>{
   var u=g.First();string prefix=g.Key.StartsWith("com.dycom.faction:DYCOM",StringComparison.Ordinal)?"com.dycom.faction:":u.Mod==null?"stock:":u.Mod.Id+":";
   var match=choices.FirstOrDefault(f=>f.FactionId.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)&&string.Equals(f.FactionName,g.Key=="com.dycom.faction:DYCOM"?"Dycom":u.FactionName,StringComparison.OrdinalIgnoreCase));
   return match==null?null:LobbyFactionIcons.Get(match,nativeLobby);
  }).ToArray();
  var factionCaption=Label(panel,"FACTION",new Rect(18,112,100,15),10,Accent);
  Action rebuild=null,drawTabs=null;
  var previous=Button(panel,"<",new Rect(18,130,28,34),()=>{if(tabPage>0){tabPage--;drawTabs?.Invoke();}});
  var following=Button(panel,">",new Rect(w-46,130,28,34),()=>{if((tabPage+1)*tabCount<groups.Length){tabPage++;drawTabs?.Invoke();}});
  for(int i=0;i<tabCount;i++){
   int slot=i;var tab=Button(panel,"",new Rect(51+i*(tabWidth+5),130,tabWidth,34),()=>{int index=tabPage*tabCount+slot;if(index>=groups.Length||index==activeFaction)return;activeFaction=index;drawTabs?.Invoke();rebuild?.Invoke();});
   tabButtons[i]=tab;tabLabels[i]=tab.GetComponentInChildren<TextMeshProUGUI>();tabLabels[i].fontSize=12;tabLabels[i].enableAutoSizing=false;tabLabels[i].alignment=TextAlignmentOptions.MidlineLeft;Place(tabLabels[i].rectTransform,new Rect(35,0,tabWidth-39,34));
   var pic=Element(tab.transform,"Faction icon").AddComponent<Image>();Place(pic.rectTransform,new Rect(5,4,26,26));pic.preserveAspect=true;pic.raycastTarget=false;tabIcons[i]=pic;
  }
  drawTabs=()=>{
   previous.interactable=tabPage>0;following.interactable=(tabPage+1)*tabCount<groups.Length;
   for(int i=0;i<tabCount;i++){
    int index=tabPage*tabCount+i;bool valid=index<groups.Length;var tab=tabButtons[i];if(tab.gameObject.activeSelf!=valid)tab.gameObject.SetActive(valid);if(!valid)continue;
    var unit=groups[index].First();var tint=RestrictionFactionColor(unit.FactionTag);bool current=index==activeFaction;
    tab.targetGraphic.color=current?new Color(.12f,.25f,.35f,1):AllowedBackground;
    tabLabels[i].text=groups[index].Key=="com.dycom.faction:DYCOM"?"Dycom":string.IsNullOrWhiteSpace(unit.FactionName)?unit.FactionTag:unit.FactionName;
    tabLabels[i].color=current?tint:Color.white;tabIcons[i].sprite=factionIcons[index];tabIcons[i].enabled=factionIcons[index]!=null;
   }
  };
  drawTabs();
  bool initialRefresh=true;int lastLane=-1;
  for(int i=0;i<RestrictionViewport.Pool(listHeight,columns);i++){
   var cell=new RestrictionCell();cell.Button=Button(content,"",new Rect(0,0,cellWidth,50),()=>{
    if(cell.Item==null)return;
    if(!editable)return;var item=cell.Item;
    if(item.Unit!=null){string id=item.Unit.Id;if(!restricted.Add(id))restricted.Remove(id);}
    else{var ids=item.Group.Select(u=>u.Id).ToArray();if(ids.All(restricted.Contains))restricted.ExceptWith(ids);else restricted.UnionWith(ids);}
    feedback.text="Unsaved changes.";refresh?.Invoke();render?.Invoke();
   });
   cell.Text=cell.Button.GetComponentInChildren<TextMeshProUGUI>();cell.Text.alignment=TextAlignmentOptions.MidlineLeft;cell.Text.fontSize=12;cell.Text.enableWordWrapping=true;cell.Text.enableAutoSizing=false;cell.Nickname=Label(cell.Button.transform,"",new Rect(53,25,cellWidth-113,18),10,Muted);
   cell.Status=Label(cell.Button.transform,"",new Rect(cellWidth-61,0,58,50),10,Muted,TextAlignmentOptions.Center);
   cell.Portrait=Element(cell.Button.transform,"Unit portrait").AddComponent<Image>();Place(cell.Portrait.rectTransform,new Rect(5,4,42,42));cell.Portrait.preserveAspect=true;cell.Portrait.raycastTarget=false;
   cells.Add(cell);
  }
  render=()=>{
   int start=RestrictionViewport.Start(content.anchoredPosition.y,rows.Count);lastLane=start;
   for(int index=0;index<cells.Count;index++){
    int lane=start+index/columns,slot=index%columns;var cell=cells[(lane%(cells.Count/columns))*columns+slot];var item=lane<rows.Count?rows[lane][slot]:null;
    if(item==null){cell.Item=null;cell.Bound=-1;if(cell.Button.gameObject.activeSelf)cell.Button.gameObject.SetActive(false);continue;}
    bool header=item.Unit==null;
    float cardWidth=header?width:cellWidth;
    int binding=lane*columns+slot;
    if(cell.Bound!=binding||!ReferenceEquals(item,cell.Item)){
     cell.Bound=binding;cell.Item=item;
     Place(cell.Button.GetComponent<RectTransform>(),new Rect(slot*(cellWidth+6),lane*RestrictionViewport.Height,cardWidth,50));
     Place(cell.Text.rectTransform,new Rect(header?12:53,header?0:4,cardWidth-(header?88:113),header?50:24));Place(cell.Nickname.rectTransform,new Rect(53,27,cardWidth-113,18));Place(cell.Status.rectTransform,new Rect(cardWidth-61,0,58,50));
    }
    if(!cell.Button.gameObject.activeSelf)cell.Button.gameObject.SetActive(true);
    bool on=header?item.Group.All(u=>restricted.Contains(u.Id)):restricted.Contains(item.Unit.Id);
    StableRestrictionButton(cell.Button,cell.Text,on,editable,header?item.Header:titles[item.Unit],header?(Color?)RestrictionFactionColor(item.Group[0].FactionTag):null);

    string nickname=header?"":nicknames[item.Unit];if(cell.Nickname.text!=nickname)cell.Nickname.text=nickname;cell.Nickname.enabled=!string.IsNullOrEmpty(nickname);
    string status=header?(on?"BLOCKED":"TOGGLE"):(on?"BLOCKED":"ALLOW");if(cell.Status.text!=status)cell.Status.text=status;
    var shade=on?new Color(1,.55f,.55f,1):Muted;if(cell.Status.color!=shade)cell.Status.color=shade;
    var sprite=header?null:portraits.Get(item.Unit.Id);if(cell.Portrait.sprite!=sprite)cell.Portrait.sprite=sprite;if(cell.Portrait.enabled!=(sprite!=null))cell.Portrait.enabled=sprite!=null;
   }
  };
  refresh=()=>{
   bool nextEditable=LobbyUnitRestrictions.CanEnable;bool changed=initialRefresh||editable!=nextEditable;initialRefresh=false;editable=nextEditable;clear.interactable=editable;
   for(int i=0;i<keys.Length;i++){bool on=selectedKeys.Contains(keys[i]);StableRestrictionButton(buttons[i],buttonLabels[i],on,editable,labels[i]+(on?" [ON]":" [OFF]"));}
   if(changed)render();
  };
  rebuild=()=>{
   rows.Clear();string filter=search.text??"";
   var factionUnits=groups.Length>0?groups[activeFaction].AsEnumerable():Enumerable.Empty<UnitEntry>();var visible=factionUnits.Where(u=>string.IsNullOrWhiteSpace(filter)||new[]{titles[u],nicknames[u],u.Name,u.Id,u.FactionName,u.Role,u.Domain}.Any(s=>!string.IsNullOrEmpty(s)&&s.IndexOf(filter,StringComparison.OrdinalIgnoreCase)>=0));
   foreach(var faction in visible.GroupBy(u=>groups[activeFaction].Key=="com.dycom.faction:DYCOM"?"Dycom":u.FactionName??u.FactionTag??"Other")){
    var all=faction.ToArray();var head=new RestrictionItem[columns];head[0]=new RestrictionItem{Header=faction.Key+" / All units",Group=all};rows.Add(head);
    foreach(var tier in all.GroupBy(u=>u.Tech)){
     var group=tier.ToArray();var tech=new RestrictionItem[columns];tech[0]=new RestrictionItem{Header="Tier "+tier.Key,Group=group};rows.Add(tech);
     foreach(var domain in group.GroupBy(u=>u.Domain??"Other")){var subset=domain.ToArray();var kind=new RestrictionItem[columns];kind[0]=new RestrictionItem{Header=domain.Key+" units",Group=subset};rows.Add(kind);for(int j=0;j<subset.Length;j+=columns){var row=new RestrictionItem[columns];for(int k=0;k<columns&&j+k<subset.Length;k++)row[k]=new RestrictionItem{Unit=subset[j+k]};rows.Add(row);}}
    }
   }
   SetHeight(content,Mathf.Max(listHeight,rows.Count*RestrictionViewport.Height));scroll.verticalNormalizedPosition=1;
   content.anchoredPosition=new Vector2(0,0);render();if(rows.Count==0)feedback.text="No matching units.";
  };
  scroll.onValueChanged.AddListener(_=>{int lane=RestrictionViewport.Start(content.anchoredPosition.y,rows.Count);if(lane!=lastLane){lastLane=lane;render();}});
  search.onValueChanged.AddListener(_=>rebuild());
  refreshInactiveRestrictions=()=>{if(panel==null||!panel.gameObject.activeInHierarchy)return;refresh();};
  var pump=panel.gameObject.AddComponent<RestrictionPortraitPump>();pump.Step=()=>{if(portraits.Pump(cells.Where(c=>c.Item!=null&&c.Item.Unit!=null).Select(c=>c.Item.Unit.Id).Distinct())){foreach(var cell in cells){if(cell.Item==null||cell.Item.Unit==null)continue;var sprite=portraits.Get(cell.Item.Unit.Id);if(cell.Portrait.sprite!=sprite)cell.Portrait.sprite=sprite;if(cell.Portrait.enabled!=(sprite!=null))cell.Portrait.enabled=sprite!=null;}}};
  rebuild();refresh();
  Button(panel,"BACK",new Rect(w-270,h-43,120,30),CloseModal);Button(panel,"CONFIRM",new Rect(w-138,h-43,120,30),()=>{if(!editable)return;if(!initialUnits.SetEquals(LobbyUnitRestrictions.BrowseRestrictedUnits())||!initialKeys.SetEquals(keys.Where(LobbyUnitRestrictions.QuickRestrictionOn))){feedback.text="Active restrictions changed. Back and reopen to avoid overwriting them.";return;}string error;if(!LobbyUnitRestrictions.CommitBrowse(restricted,selectedKeys,out error)){feedback.text=error;return;}CloseModal();Invalidate();});
 }
}
public sealed class RestrictionPortraitPump:MonoBehaviour {
 internal Action Step;
 void LateUpdate(){Step?.Invoke();}
 void OnDestroy(){Step=null;}
}







