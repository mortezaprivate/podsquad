using UnityEngine;

/// <summary>
/// Hard positional clamp that keeps the whale inside the minimap play volume.
///
/// Because the whale is kinematic and moves via transform.position (not physics),
/// standard collider walls don't stop it. This script runs in LateUpdate — after
/// WhaleMovement — and simply clamps the position to the configured box.
///
/// X / Y limits are shared across all regions (same ocean cross-section).
/// Z limits advance per region: zMin = regionIndex * regionLength,
///                               zMax = zMin + regionLength.
/// The Z back-wall is soft (you can't go backwards) but the exit is handled by
/// the ExitTrigger → RegionManager transition, so zMax is not clamped here.
/// </summary>
[RequireComponent(typeof(WhaleMovement))]
public class WhaleBounds : MonoBehaviour
{
    [Header("Horizontal (X) – minimap column width")]
    [Tooltip("Left boundary in world X (minimap worldMin.x).")]
    public float xMin = -20f;

    [Tooltip("Right boundary in world X (minimap worldMax.x).")]
    public float xMax =  20f;

    [Header("Vertical (Y) – ocean depth")]
    [Tooltip("Surface ceiling. Whale cannot jump above this (near ocean surface).")]
    public float yMax =  2f;

    [Tooltip("Seafloor depth. Whale cannot dive below this.")]
    public float yMin = -40f;

    [Header("Z – journey direction")]
    [Tooltip("Whale cannot swim backwards past the region start. " +
             "This is the world-Z of the CURRENT region's start, updated automatically.")]
    [ReadOnly] public float zMin = 0f;

    [Tooltip("Per-region Z length (must match MinimapUI.regionLength).")]
    public float regionLength = 159.2f;

    // ──────────────────────────────────────────────────────────

    void OnEnable()  => RegionManager.OnRegionChanged += HandleRegionChanged;
    void OnDisable() => RegionManager.OnRegionChanged -= HandleRegionChanged;

    void Start()
    {
        // Sync with whatever region is currently active
        if (RegionManager.Instance != null)
            zMin = RegionManager.Instance.CurrentIndex * regionLength;
    }

    void LateUpdate()
    {
        Vector3 p = transform.position;

        p.x = Mathf.Clamp(p.x, xMin, xMax);
        p.y = Mathf.Clamp(p.y, yMin, yMax);
        p.z = Mathf.Max(p.z, zMin);   // No backwards travel; forward exit handled by trigger

        transform.position = p;
    }

    void HandleRegionChanged(RegionDefinition region)
    {
        // Advance the back-wall to the new region's start Z
        zMin = (region.regionIndex - 1) * regionLength;
    }
}

// Simple editor attribute so zMin shows read-only in inspector
public class ReadOnlyAttribute : PropertyAttribute { }
