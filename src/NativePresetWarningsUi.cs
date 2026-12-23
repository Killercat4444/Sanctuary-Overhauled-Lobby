using System;
using System.Linq;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
public static partial class SanctuaryLobbyUi {
 static GameObject presetTooltip;
 static PresetHover tooltipOwner;
 static readonly Color PresetYellow=new Color(1f,.79f,.22f,1);
 static void HidePresetTooltip(){if(presetTooltip!=null){presetTooltip.SetActive(false);UnityEngine.Object.Destroy(presetTooltip);}presetTooltip=null;tooltipOwner=null;}
 static void HidePresetTooltip(PresetHover owner){if(tooltipOwner==owner)HidePresetTooltip();}
 public sealed class PresetHover : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler {
  internal string Details,Warning;
  internal RectTransform WarningIcon,Viewport;
  float entered=-1;PresetHoverRules.View shown;
  public void OnPointerEnter(PointerEventData data){entered=Time.unscaledTime;shown=PresetHoverRules.View.None;Evaluate(data.position);}
  public void OnPointerExit(PointerEventData data){entered=-1;shown=PresetHoverRules.View.None;HidePresetTooltip(this);}
  void OnDisable(){entered=-1;shown=PresetHoverRules.View.None;HidePresetTooltip(this);}
  void Evaluate(Vector2 pointer){
   var owner=transform as RectTransform;
   bool inside=entered>=0&&popup!=null&&owner!=null&&owner.IsChildOf(popup.transform)&&RectTransformUtility.RectangleContainsScreenPoint(owner,pointer,null)&&(Viewport==null||RectTransformUtility.RectangleContainsScreenPoint(Viewport,pointer,null));
   if(!inside){OnPointerExit(null);return;}
   bool warningHit=WarningIcon!=null&&RectTransformUtility.RectangleContainsScreenPoint(WarningIcon,pointer,null);
   var desired=PresetHoverRules.Current(inside,warningHit,!string.IsNullOrEmpty(Warning),Time.unscaledTime-entered);
   if(desired==shown&&tooltipOwner==this)return;
   if(desired==PresetHoverRules.View.None){HidePresetTooltip(this);shown=desired;return;}
   string content=desired==PresetHoverRules.View.Warning?Warning:Details;
   ShowPresetTooltip(this,content,owner,desired==PresetHoverRules.View.Warning?PresetYellow:Color.white);
   shown=desired;
  }
  void Update(){if(entered>=0)Evaluate(UnityEngine.Input.mousePosition);}
 }
 static void BindPresetHover(Button button,LobbyPresetRuntime.PresetUiEntry entry){
  var row=button.gameObject.AddComponent<PresetHover>();row.Details=entry.Detail;
  var scroll=button.GetComponentInParent<ScrollRect>();row.Viewport=scroll==null?null:scroll.viewport;
  if(entry.Issues==null||entry.Issues.Length==0)return;
  var label=button.GetComponentInChildren<TextMeshProUGUI>();label.alignment=TextAlignmentOptions.MidlineLeft;Place(label.rectTransform,new Rect(28,0,button.GetComponent<RectTransform>().rect.width-34,30));
  var icon=Glyph(button.transform,5,new Rect(4,2,24,26),PresetYellow);icon.raycastTarget=false;row.WarningIcon=icon.rectTransform;
  row.Warning=string.Join("\\n",entry.Issues);row.Details=row.Warning+"\\n\\n"+entry.Detail;
 }
 static void ShowPresetTooltip(PresetHover hover,string content,RectTransform owner,Color tint){
  if(string.IsNullOrWhiteSpace(content)||rootRect==null||owner==null)return;
  HidePresetTooltip();
  float w=Mathf.Min(420,rootRect.rect.width-16);
  var corners=new Vector3[4];owner.GetWorldCorners(corners);
  Vector2 left,right;
  RectTransformUtility.ScreenPointToLocalPointInRectangle(rootRect,RectTransformUtility.WorldToScreenPoint(null,corners[1]),null,out left);
  RectTransformUtility.ScreenPointToLocalPointInRectangle(rootRect,RectTransformUtility.WorldToScreenPoint(null,corners[3]),null,out right);
  float x=left.x-rootRect.rect.xMin,y=rootRect.rect.yMax-left.y,rowW=right.x-left.x,rowH=left.y-right.y;
  presetTooltip=Element(rootRect,"Preset tooltip");
  // Full-root coordinates require a full-root wrapper. Previous default
  // 100×100 anchored parent offset tooltips offscreen.
  Stretch(presetTooltip.GetComponent<RectTransform>());
  presetTooltip.transform.SetAsLastSibling();
  var group=presetTooltip.AddComponent<CanvasGroup>();group.blocksRaycasts=false;group.interactable=false;
  tooltipOwner=hover;
  var panel=Panel(presetTooltip.transform,"Preset details",new Rect(0,0,w,100),Ink);
  panel.GetComponent<Image>().raycastTarget=false;
  var label=Label(panel,content,new Rect(10,8,w-20,80),13,tint,TextAlignmentOptions.TopLeft);label.enableWordWrapping=true;label.overflowMode=TextOverflowModes.Overflow;
  float wanted=label.GetPreferredValues(content,w-20,0).y+18;
  // Very large configured lists remain constrained to the screen; compact
  // summaries are intentionally preferred to huge tooltips.
  float h=Mathf.Clamp(wanted,42,Mathf.Max(42,rootRect.rect.height-16));
  float[] rect=PresetHoverRules.Position(rootRect.rect.width,rootRect.rect.height,x,y,rowW,rowH,w,h);
  Place(panel,new Rect(rect[0],rect[1],rect[2],rect[3]));Place(label.rectTransform,new Rect(10,8,rect[2]-20,rect[3]-16));label.overflowMode=TextOverflowModes.Ellipsis;
 }
 internal static void OpenPresetWarning(string[] issues,LobbyPresetRuntime.PresetModRow[] extras,Action<string[]> proceed){
  if(rootRect==null){Message("Open the overhauled lobby to review preset warnings.");return;}
  float w=Mathf.Min(780,rootRect.rect.width-30),h=Mathf.Min(460,rootRect.rect.height-30);
  var panel=Modal("PRESET WARNINGS",w,h);panel.GetComponent<Image>().color=new Color(.047f,.09f,.14f,1);
  var title=Label(panel,extras.Length>0?"Warning, some mods that are enabled are not in this preset.":"Warning, this preset has issues.",new Rect(18,43,w-36,33),14,PresetYellow);title.enableWordWrapping=true;
  var tip=Label(panel,"To keep a mod enabled, check its box. Unchecked mods will be disabled.",new Rect(18,77,w-36,27),13,Muted);tip.enableWordWrapping=true;tip.gameObject.SetActive(extras.Length>0);
  RectTransform viewport;var list=Scroll(panel,new Rect(18,108,w-36,h-165),out viewport,true);
  float width=viewport.rect.width-4,y=0;
  foreach(var warning in issues){
   var line=Label(list,warning,new Rect(10,y,width-20,38),13,PresetYellow);line.enableWordWrapping=true;float ht=Mathf.Max(30,line.GetPreferredValues(warning,width-20,0).y+8);Place(line.rectTransform,new Rect(10,y,width-20,ht));y+=ht;
  }
  var toggles=new Dictionary<string,Toggle>(StringComparer.Ordinal);
  foreach(var mod in extras){
   var row=Panel(list,"Mod row",new Rect(0,y,width,44),new Color(.075f,.145f,.21f,1));
   Label(row,mod.Name??mod.Id,new Rect(10,1,width-90,23),15,Color.white);Label(row,string.IsNullOrEmpty(mod.Version)?"Gameplay mod":"v"+mod.Version,new Rect(10,23,width-90,17),11,Muted);
   var box=Panel(row,"Keep enabled",new Rect(width-48,8,28,28),new Color(.078f,.14f,.20f,1));var toggle=box.gameObject.AddComponent<Toggle>();toggle.targetGraphic=box.GetComponent<Image>();toggle.graphic=Glyph(box,0,new Rect(2,2,24,24),Accent);((LobbyGlyph)toggle.graphic).Ready=true;toggle.SetIsOnWithoutNotify(false);toggles.Add(mod.Id,toggle);y+=48;
  }
  SetHeight(list,Mathf.Max(h-165,y));
  var all=Button(panel,"CHECK ALL",new Rect(18,h-45,112,30),()=>{foreach(var t in toggles.Values)t.isOn=true;});all.interactable=extras.Length>0;
  var none=Button(panel,"UNCHECK ALL",new Rect(138,h-45,120,30),()=>{foreach(var t in toggles.Values)t.isOn=false;});none.interactable=extras.Length>0;
  Button(panel,"CANCEL",new Rect(w-260,h-45,112,30),CloseModal);
  Button(panel,"CONTINUE",new Rect(w-140,h-45,122,30),()=>{var keep=toggles.Where(x=>x.Value.isOn).Select(x=>x.Key).ToArray();CloseModal();proceed(keep);});
 }
}
