using UnityEngine;
using UnityEditor;

// Re-runs MinimapUI's overlay layout in Edit mode after you tweak regionBands
// or resize the minimap panel. The overlay positions/sizes are computed at
// runtime in MinimapUI.Awake — this just lets you preview them in the editor.
public static class FixMinimapOverlays
{
    [MenuItem("Tools/Refresh Minimap Layout")]
    static void Refresh()
    {
        var minimap = Object.FindObjectOfType<MinimapUI>(true);
        if (minimap == null)
        {
            Debug.LogError("[Minimap] No MinimapUI found in scene.");
            return;
        }

        // Ensure children are named RegionOverlay_1..N for clarity
        var mapImageGO = GameObject.Find("MapImage");
        if (mapImageGO != null)
        {
            int idx = 1;
            foreach (Transform child in mapImageGO.transform)
            {
                if (child.name.StartsWith("RegionOverlay") && idx <= 5)
                    child.name = $"RegionOverlay_{idx++}";
            }
        }

        minimap.RefreshAll();
        EditorUtility.SetDirty(minimap);
        Debug.Log("[Minimap] Overlay layout refreshed (trigger positions auto-detected).");
    }
}
