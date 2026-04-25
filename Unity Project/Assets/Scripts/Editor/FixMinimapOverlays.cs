using UnityEngine;
using UnityEditor;
using UnityEngine.UI;

public static class FixMinimapOverlays
{
    [MenuItem("Tools/Fix Minimap Overlays")]
    static void Fix()
    {
        var mapImageGO = GameObject.Find("MapImage");
        if (mapImageGO == null) { Debug.LogError("MapImage not found"); return; }

        // Expected: 5 children that are the region overlays
        float[] minY = { 0.8f, 0.6f, 0.4f, 0.2f, 0.0f };
        float[] maxY = { 1.0f, 0.8f, 0.6f, 0.4f, 0.2f };

        int count = mapImageGO.transform.childCount;
        Debug.Log($"MapImage has {count} children");

        for (int i = 0; i < count && i < 5; i++)
        {
            var child = mapImageGO.transform.GetChild(i);
            child.name = $"RegionOverlay_{i + 1}";

            var rt = child.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0f, minY[i]);
                rt.anchorMax = new Vector2(1f, maxY[i]);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }

            Debug.Log($"Fixed child {i}: {child.name}, anchorMin Y={minY[i]}, anchorMax Y={maxY[i]}");
        }

        EditorUtility.SetDirty(mapImageGO);
        Debug.Log("Minimap overlays fixed!");
    }
}
