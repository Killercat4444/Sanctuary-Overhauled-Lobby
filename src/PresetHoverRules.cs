using System;
internal static class PresetHoverRules {
 internal enum View {None,Warning,Summary}
 internal static View Current(bool pointerInside,bool warningHit,bool hasWarning,float elapsed){
  if(!pointerInside)return View.None;
  if(elapsed>=3f)return View.Summary;
  return warningHit&&hasWarning?View.Warning:View.None;
 }
 // Root-local top-left coordinates throughout. Try right, then left, then
 // above/below on narrow layouts, avoiding negative or offscreen bounds.
 internal static float[] Position(float screenW,float screenH,float x,float y,float rowW,float rowH,float w,float h){
  const float margin=8,gap=8;
  w=Math.Min(w,Math.Max(1,screenW-margin*2));h=Math.Min(h,Math.Max(1,screenH-margin*2));
  float px=x+rowW+gap,py=y;
  if(px+w>screenW-margin){
   px=x-w-gap;
   if(px<margin){px=Math.Max(margin,Math.Min(x,screenW-w-margin));py=y+rowH+gap;if(py+h>screenH-margin)py=y-h-gap;}
  }
  px=Math.Max(margin,Math.Min(px,screenW-w-margin));py=Math.Max(margin,Math.Min(py,screenH-h-margin));
  return new[]{px,py,w,h};
 }
 internal static string LegacyWarning(bool savedConfig){return savedConfig?null:"Legacy preset: match mods, Auto Teams and restrictions were not saved. Save the preset again to capture them.";}
}
