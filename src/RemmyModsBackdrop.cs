using UnityEngine;
using UnityEngine.UI;

public static partial class SanctuaryLobbyUi
{
    static Transform remmyBackdropPanel;
    static Canvas remmyBackdropCanvas;
    static GraphicRaycaster remmyBackdropRaycaster;
    static bool remmyAddedCanvas, remmyAddedRaycaster, remmyOldOverride, remmyOldCanvasEnabled, remmyOldRaycasterEnabled;
    static int remmyOldOrder, remmyOldLayer;

    // Remmy's confirmed ModsPage.BuildLobbyPanel creates this direct child.
    // Leave its layout, hierarchy and callbacks in place; only lift its Canvas.
    static bool KeepRemmyModsAbove(Component lobby)
    {
        var picker = lobby == null ? null : lobby.transform.Find("Mods Lobby Panel");
        if (picker == null || !picker.gameObject.activeInHierarchy)
        {
            ReleaseRemmyModsBackdrop();
            return false;
        }
        if (remmyBackdropPanel != picker || remmyBackdropCanvas == null)
        {
            ReleaseRemmyModsBackdrop();
            remmyBackdropPanel = picker;
            remmyBackdropCanvas = picker.GetComponent<Canvas>();
            remmyAddedCanvas = remmyBackdropCanvas == null;
            if (remmyAddedCanvas) remmyBackdropCanvas = picker.gameObject.AddComponent<Canvas>();
            remmyOldOverride = remmyBackdropCanvas.overrideSorting;
            remmyOldOrder = remmyBackdropCanvas.sortingOrder;
            remmyOldLayer = remmyBackdropCanvas.sortingLayerID;
            remmyOldCanvasEnabled = remmyBackdropCanvas.enabled;
            remmyBackdropRaycaster = picker.GetComponent<GraphicRaycaster>();
            remmyAddedRaycaster = remmyBackdropRaycaster == null;
            if (remmyAddedRaycaster) remmyBackdropRaycaster = picker.gameObject.AddComponent<GraphicRaycaster>();
            remmyOldRaycasterEnabled = remmyBackdropRaycaster.enabled;
        }
        remmyBackdropCanvas.overrideSorting = true;
        remmyBackdropCanvas.sortingLayerID = canvas.sortingLayerID;
        remmyBackdropCanvas.sortingOrder = canvas.sortingOrder + 1;
        remmyBackdropCanvas.enabled = true;
        remmyBackdropRaycaster.enabled = true;
        return true;
    }

    static void ReleaseRemmyModsBackdrop()
    {
        if (remmyBackdropRaycaster != null)
        {
            remmyBackdropRaycaster.enabled = remmyAddedRaycaster ? false : remmyOldRaycasterEnabled;
            if (remmyAddedRaycaster) Object.Destroy(remmyBackdropRaycaster);
        }
        if (remmyBackdropCanvas != null)
        {
            remmyBackdropCanvas.overrideSorting = remmyOldOverride;
            remmyBackdropCanvas.sortingOrder = remmyOldOrder;
            remmyBackdropCanvas.sortingLayerID = remmyOldLayer;
            remmyBackdropCanvas.enabled = remmyAddedCanvas ? false : remmyOldCanvasEnabled;
            if (remmyAddedCanvas) Object.Destroy(remmyBackdropCanvas);
        }
        remmyBackdropPanel = null;
        remmyBackdropCanvas = null;
        remmyBackdropRaycaster = null;
    }
}
