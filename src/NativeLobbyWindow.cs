using System.Reflection;
using EM.UI;

// Window ordinals are not stable across Sandbox/Playtest revisions. Use the
// named enum members from the current game, and fail closed on lost UI state.
internal static class NativeLobbyWindow {
 static readonly FieldInfo CurrentWindow=typeof(InterfaceManager).GetField("currentWindow",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
 internal static InterfaceManager.Window Read(){
  try{
   var manager=InterfaceManager.Instance;
   if(manager==null||CurrentWindow==null||CurrentWindow.FieldType!=typeof(InterfaceManager.Window))return InterfaceManager.Window.None;
   return (InterfaceManager.Window)CurrentWindow.GetValue(manager);
  }catch{return InterfaceManager.Window.None;}
 }
 internal static bool IsLobby(InterfaceManager.Window window){return window==InterfaceManager.Window.Lobby;}
 internal static bool IsGameLoading(InterfaceManager.Window window){return window==InterfaceManager.Window.GameLoading;}
}
