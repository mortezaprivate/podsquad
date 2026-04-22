using UnityEngine;
using UnityEngine.UI;

// Attach to the minimap root Panel.
// Translates whale world position (X/Z) into minimap UV space, and dims/highlights
// region overlays when RegionManager fires OnRegionChanged.
public class MinimapUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] RectTransform mapRect;       // the Image holding the Tasman Sea map
    [SerializeField] RectTransform playerMarker;  // small dot Image child of mapRect
    [SerializeField] Transform     playerTransform;

    [Header("World Bounds (X / Z)")]
    [Tooltip("World-space X,Z at the top-left corner of the map image")]
    public Vector2 worldMin = new Vector2(-5000f, -5000f);
    [Tooltip("World-space X,Z at the bottom-right corner of the map image")]
    public Vector2 worldMax = new Vector2( 5000f,  5000f);

    [Header("Region Overlays")]
    [Tooltip("One semi-transparent Image per region (Region_1 → index 0). " +
             "Position and size each overlay on the map in the Editor.")]
    [SerializeField] Image[] regionOverlays = new Image[5];

    [SerializeField] Color overlayActiveColor   = new Color(1f, 1f, 0f, 0.45f);
    [SerializeField] Color overlayInactiveColor = new Color(1f, 1f, 1f, 0.10f);

    void OnEnable()  => RegionManager.OnRegionChanged += HandleRegionChanged;
    void OnDisable() => RegionManager.OnRegionChanged -= HandleRegionChanged;

    void Start()
    {
        // Apply initial colours
        if (RegionManager.Instance != null && RegionManager.Instance.CurrentRegion != null)
            HandleRegionChanged(RegionManager.Instance.CurrentRegion);
        else
            SetAllOverlays(overlayInactiveColor);
    }

    void HandleRegionChanged(RegionDefinition region)
    {
        for (int i = 0; i < regionOverlays.Length; i++)
        {
            if (regionOverlays[i] == null) continue;
            regionOverlays[i].color = (i == region.regionIndex - 1)
                ? overlayActiveColor
                : overlayInactiveColor;
        }
    }

    void Update()
    {
        if (playerTransform == null || mapRect == null || playerMarker == null) return;

        Vector3 world = playerTransform.position;
        float tx = Mathf.Clamp01(Mathf.InverseLerp(worldMin.x, worldMax.x, world.x));
        float tz = Mathf.Clamp01(Mathf.InverseLerp(worldMin.y, worldMax.y, world.z));

        // mapRect pivot is (0.5, 0.5); anchoredPosition is relative to that centre
        Vector2 size = mapRect.rect.size;
        playerMarker.anchoredPosition = new Vector2(
            (tx - 0.5f) * size.x,
            (tz - 0.5f) * size.y);
    }

    void SetAllOverlays(Color c)
    {
        foreach (var o in regionOverlays)
            if (o != null) o.color = c;
    }
}
