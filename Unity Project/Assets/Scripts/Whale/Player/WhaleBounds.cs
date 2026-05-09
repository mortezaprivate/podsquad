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

    [Tooltip("Static floor fallback. At runtime this is overridden per-frame by the seabed slope.")]
    public float yMin = -40f;

    [Header("Z – journey direction")]
    [Tooltip("Whale cannot swim backwards past the region start. " +
             "This is the world-Z of the CURRENT region's start, updated automatically.")]
    [ReadOnly] public float zMin = 0f;

    [Tooltip("Per-region Z length (must match MinimapUI.regionLength).")]
    public float regionLength = 159.2f;

    // ──────────────────────────────────────────────────────────

    OceanSeabed _seabed;

    void OnEnable()  => RegionManager.OnRegionChanged += HandleRegionChanged;
    void OnDisable() => RegionManager.OnRegionChanged -= HandleRegionChanged;

    void Start()
    {
        _seabed = FindObjectOfType<OceanSeabed>();
        SyncFromRegionManager();
    }

    void SyncFromRegionManager()
    {
        var rm = RegionManager.Instance;
        if (rm == null) return;

        xMin         = -rm.regionHalfWidth;
        xMax         =  rm.regionHalfWidth;
        regionLength =  rm.regionLength;
        // CurrentIndex is 0-based: region 0 starts at Z=0, region 1 at Z=regionLength, etc.
        zMin         = Mathf.Max(0f, rm.CurrentIndex) * regionLength;
    }

    void LateUpdate()
    {
        Vector3 p = transform.position;

        // Dynamic floor: sample the seabed slope at the whale's current Z
        float floor = yMin;
        if (_seabed != null)
            floor = _seabed.SampleDepth(p.z);

        p.x = Mathf.Clamp(p.x, xMin, xMax);
        p.y = Mathf.Clamp(p.y, floor, yMax);
        p.z = Mathf.Max(p.z, zMin);

        transform.position = p;
    }

    void HandleRegionChanged(RegionDefinition region)
    {
        // regionIndex is 1-based; convert to 0-based for Z calculation.
        // zMin is the back-wall: the whale can't swim backwards past the region start.
        // We also re-read regionLength from RegionManager so one field drives everything.
        if (RegionManager.Instance != null)
            regionLength = RegionManager.Instance.regionLength;

        zMin = (region.regionIndex - 1) * regionLength;
    }
}

// Simple editor attribute so zMin shows read-only in inspector
public class ReadOnlyAttribute : PropertyAttribute { }
