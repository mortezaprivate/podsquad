using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Draws a coloured Scene view gizmo so we can see where each migration region starts and ends.
[ExecuteAlways]
public class RegionZoneVisualizer : MonoBehaviour
{
    [Tooltip("The RegionDefinition ScriptableObject for this region.")]
    public RegionDefinition regionData;

    [Header("Fallback bounds (used only if RegionManager is not in scene)")]
    public float halfWidth    = 100f;
    public float depthMin     = -40f;
    public float depthMax     =   2f;
    public float regionLength = 318.4f;

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        if (regionData == null) return;

        // Pull live size from RegionManager so one change resizes all region gizmos.
        var mgr = FindObjectOfType<RegionManager>();
        float hw = mgr != null ? mgr.regionHalfWidth : halfWidth;
        float rl = mgr != null ? mgr.regionLength    : regionLength;

        // Build the centre and size for the region box from the start position.
        float zStart  = transform.position.z;
        float zCentre = zStart + rl * 0.5f;
        float yCentre = (depthMin + depthMax) * 0.5f;
        float ySize   = depthMax - depthMin;

        Vector3 centre = new Vector3(0f, yCentre, zCentre);
        Vector3 size   = new Vector3(hw * 2f, ySize, rl);

        // Draw a low-alpha fill so the region is visible without hiding the scene.
        Color fill = regionData.shallowColor;
        fill.a = 0.08f;
        Gizmos.color = fill;
        Gizmos.DrawCube(centre, size);

        // Draw a stronger outline so the region boundary is easy to read.
        Color wire = regionData.shallowColor;
        wire.a = 0.6f;
        Gizmos.color = wire;
        Gizmos.DrawWireCube(centre, size);

        // Draw the surface rectangle at y = 0, which is where the player usually reads the region.
        Color surf = regionData.shallowColor;
        surf.a = 0.9f;
        Gizmos.color = surf;
        Gizmos.DrawLine(new Vector3(-hw, 0f, zStart),          new Vector3(hw, 0f, zStart));
        Gizmos.DrawLine(new Vector3(-hw, 0f, zStart + rl),     new Vector3(hw, 0f, zStart + rl));
        Gizmos.DrawLine(new Vector3(-hw, 0f, zStart),          new Vector3(-hw, 0f, zStart + rl));
        Gizmos.DrawLine(new Vector3( hw, 0f, zStart),          new Vector3( hw, 0f, zStart + rl));

        // Label the box in the editor so we know which RegionDefinition is assigned.
        GUIStyle style = new GUIStyle();
        style.normal.textColor = wire;
        style.fontStyle = FontStyle.Bold;
        style.fontSize  = 14;
        Handles.Label(new Vector3(-hw + 1f, depthMax + 1f, zCentre), regionData.displayName, style);

        // Show fog density as a little bar on the side, like a quick visual debug meter.
        float fogNorm = Mathf.Clamp01(regionData.fogDensity / 0.15f);
        Gizmos.color = new Color(regionData.fogShallow.r, regionData.fogShallow.g,
                                  regionData.fogShallow.b, 0.4f);
        Gizmos.DrawCube(
            new Vector3(hw + 1.5f, depthMin + ySize * fogNorm * 0.5f, zCentre),
            new Vector3(1f, ySize * fogNorm, rl * 0.02f)
        );
    }
#endif
}
