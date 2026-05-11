using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class RegionSceneViewOverlay
{
    const float WindowWidth = 250f;
    const float WindowHeight = 190f;

    static bool showOverlay = true;

    static RegionSceneViewOverlay()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
        SceneView.duringSceneGui += OnSceneGUI;
    }

    [MenuItem("PodSquad/Dev/Toggle Region Scene View Overlay")]
    static void ToggleOverlay()
    {
        showOverlay = !showOverlay;
        SceneView.RepaintAll();
    }

    static void OnSceneGUI(SceneView sceneView)
    {
        if (!showOverlay)
            return;

        Handles.BeginGUI();

        Rect rect = new Rect(12f, 12f, WindowWidth, WindowHeight);
        GUILayout.BeginArea(rect, "Region Views", EditorStyles.helpBox);

        RegionManager regionManager = Object.FindAnyObjectByType<RegionManager>();
        if (regionManager == null)
        {
            EditorGUILayout.HelpBox("RegionManager not found in the open scene.", MessageType.Info);
            GUILayout.EndArea();
            Handles.EndGUI();
            return;
        }

        EditorGUILayout.LabelField("Overhead Scene View", EditorStyles.boldLabel);

        int regionCount = Mathf.Min(5, RegionCount(regionManager));
        for (int i = 0; i < regionCount; i++)
        {
            string label = GetRegionLabel(regionManager, i);
            if (GUILayout.Button(label, GUILayout.Height(24f)))
                FocusRegion(sceneView, regionManager, i);
        }

        GUILayout.Space(4f);
        if (GUILayout.Button("Layout Regions", GUILayout.Height(22f)))
        {
            regionManager.LayoutRegions();
            EditorUtility.SetDirty(regionManager);
        }

        GUILayout.EndArea();
        Handles.EndGUI();
    }

    static string GetRegionLabel(RegionManager regionManager, int index)
    {
        RegionDefinition region = regionManager.regions != null && index < regionManager.regions.Length
            ? regionManager.regions[index]
            : null;

        string displayName = region != null && !string.IsNullOrWhiteSpace(region.displayName)
            ? region.displayName
            : $"Region {index + 1}";

        return $"{index + 1}. {displayName}";
    }

    static int RegionCount(RegionManager regionManager)
    {
        int regionDefinitions = regionManager.regions != null ? regionManager.regions.Length : 0;
        int regionObjects = regionManager.regionObjects != null ? regionManager.regionObjects.Length : 0;
        return Mathf.Max(regionDefinitions, regionObjects);
    }

    static void FocusRegion(SceneView sceneView, RegionManager regionManager, int index)
    {
        regionManager.LayoutRegions();

        Vector3 center = regionManager.GetRegionCenter(index);
        center.y = 0f;

        float viewSize = Mathf.Max(regionManager.regionHalfWidth, regionManager.regionLength * 0.55f);
        Quaternion topDown = Quaternion.Euler(90f, 0f, 0f);

        sceneView.LookAt(center, topDown, viewSize, true, true);
        sceneView.Repaint();
    }
}
