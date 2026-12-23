using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

internal sealed class RestrictionPortraitCache:IDisposable {
 readonly Dictionary<string,Sprite> sprites=new Dictionary<string,Sprite>(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,Tuple<AssetBundle,string>> assets=new Dictionary<string,Tuple<AssetBundle,string>>(StringComparer.OrdinalIgnoreCase);
 readonly List<AssetBundle> owned=new List<AssetBundle>();
 readonly Queue<string> paths=new Queue<string>();
 AssetBundleCreateRequest opening;
 AssetBundleRequest loading;
 string loadingId;
 bool disposed;
 internal RestrictionPortraitCache(){
  try{
   var root=Path.Combine(Application.dataPath,"Gamedata");
   foreach(var p in Directory.GetDirectories(root).Select(d=>Path.Combine(d,"Windows","ui","sprites","icons","units","units.bundle")).Where(File.Exists).OrderByDescending(File.GetLastWriteTimeUtc))paths.Enqueue(p);
   foreach(var b in AssetBundle.GetAllLoadedAssetBundles())if(b!=null&&(b.name.EndsWith("units",StringComparison.OrdinalIgnoreCase)||b.name.EndsWith("units.bundle",StringComparison.OrdinalIgnoreCase)))Index(b);
  }catch{}
 }
 void Index(AssetBundle b){
  foreach(string name in b.GetAllAssetNames()){
   string n=name.ToLowerInvariant();if(!n.Contains("/ui/sprites/icons/units/")||!n.EndsWith(".png"))continue;
   string id=Path.GetFileNameWithoutExtension(n);if(UnitRestrictionsUiRules.PortraitPath(id)==null||assets.ContainsKey(id))continue;
   assets[id]=Tuple.Create(b,name);
  }
 }
 internal Sprite Get(string id){Sprite value;return id!=null&&sprites.TryGetValue(id,out value)?value:null;}
 internal bool Pump(IEnumerable<string> visible){
  if(disposed)return false;
  if(opening!=null){if(!opening.isDone)return false;var b=opening.assetBundle;opening=null;if(b!=null){owned.Add(b);Index(b);}return false;}
  if(loading!=null){if(!loading.isDone)return false;sprites[loadingId]=loading.allAssets.OfType<Sprite>().FirstOrDefault(x=>x!=null);loading=null;loadingId=null;return true;}
  var requested=visible.FirstOrDefault(id=>!sprites.ContainsKey(id));if(requested==null)return false;
  // Index archives once, in real override order. No synchronous disk or sprite
  // loading on the render thread; query only the visible IDs after index ready.
  if(paths.Count>0){opening=AssetBundle.LoadFromFileAsync(paths.Dequeue());return false;}
  Tuple<AssetBundle,string> item;
  if(assets.TryGetValue(requested,out item)&&item.Item1!=null){
   loadingId=requested;loading=item.Item1.LoadAssetWithSubAssetsAsync<Sprite>(item.Item2);if(loading!=null)return false;
  }
  sprites[requested]=null;return false;
 }
 public void Dispose(){
  if(disposed)return;disposed=true;sprites.Clear();assets.Clear();paths.Clear();
  // On close the UI is already hidden, but don't unload an archive while a
  // native async request in it is running; release after completion.
  if(opening!=null){var p=opening;opening=null;p.completed+=_=>{var b=p.assetBundle;if(b!=null)b.Unload(true);};}
  var release=owned.ToArray();owned.Clear();
  Action finish=()=>{foreach(var b in release)if(b!=null)b.Unload(true);};
  if(loading!=null&&!loading.isDone){loading.completed+=_=>finish();loading=null;}else finish();
 }
}
