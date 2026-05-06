using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// Minimap with an accordion-style region display:
//   – The active region's overlay band is N× taller than each inactive band.
//   – Band heights animate smoothly on region change.
//   – The whale marker is placed inside the active band and tracks the
//     physical ExitTrigger position precisely (journey-progress mode).
//
// Journey-Progress Mode:
//   tz = Lerp(bandMax, bandMin, withinRegion)
//   withinRegion = (world.z - journeyStartZ) / regionLength
//   regionLength is auto-detected from RegionTrigger objects (incl. inactive).
//
// Legacy Mode (useJourneyProgress = false):
//   tz = InverseLerp(worldMin.y, worldMax.y, world.z)
public class MinimapUI : MonoBehaviour
{
    // ──────────────────────────────────────────────────────── References ───

    [Header("References")]
    [SerializeField] Image         mapImage;
    [SerializeField] RectTransform playerMarker;
    [SerializeField] Transform     playerTransform;

    // ─────────────────────────────────────────────────── Journey-Progress ───

    [Header("Journey-Progress Mode")]
    [Tooltip("Map the whale's vertical position to its physical progress through the active " +
             "region (0 = spawn, 1 = ExitTrigger), so the marker hits the band boundary " +
             "exactly when the whale crosses the collider.")]
    [SerializeField] bool useJourneyProgress = true;

    [Tooltip("Auto-detect regionLength from RegionTrigger objects in the scene " +
             "(including inactive regions). Disable to set regionLength manually.")]
    [SerializeField] bool autoDetectRegionLength = true;

    [Tooltip("World-Z the whale is at when it spawns (start of each region).")]
    [SerializeField] float journeyStartZ = 0f;

    [Tooltip("World-Z distance the whale travels before hitting the exit trigger. " +
             "Auto-set when autoDetectRegionLength is true.")]
    [SerializeField] float regionLength = 168f;

    [Tooltip("Total number of playable regions.")]
    [SerializeField] int totalRegions = 5;

    // ─────────────────────────────────────────────────── Legacy world bounds ───

    [Header("Legacy World Bounds (used when Journey-Progress is disabled)")]
    public Vector2 worldMin = new Vector2(-20f, 140f);
    public Vector2 worldMax = new Vector2( 20f, -12f);

    [Header("Map Alignment")]
    [Tooltip("Normalized area of the sprite that represents the playable route. " +
             "x/y are bottom-left; width/height are 0..1 sprite fractions.")]
    [SerializeField] Rect playableMapArea = new Rect(0f, 0f, 1f, 1f);

    // ──────────────────────────────────────────────────────────── Marker ───

    [Header("Marker")]
    [SerializeField] Vector2 markerSize        = new Vector2(26f, 26f);
    [SerializeField] bool    rotateWithHeading = true;
    [Tooltip("Overhead PNG of the whale. Applied to the PlayerMarker Image at runtime.")]
    [SerializeField] Sprite  whaleSprite;

    // ──────────────────────────────────────────── Region Overlays & Colors ───

    [Header("Region Overlays  (top → bottom: Region_1 … Region_5)")]
    [Tooltip("One semi-transparent Image per region, child of MapImage.")]
    [SerializeField] Image[] regionOverlays = new Image[5];

    [SerializeField] Color overlayActiveColor   = new Color(1f, 0.85f, 0.10f, 0.40f);
    [SerializeField] Color overlayInactiveColor = new Color(1f, 1f,   1f,    0.08f);
    [SerializeField] Color overlayBorderColor   = new Color(1f, 1f,   1f,    0.55f);
    [SerializeField] bool  drawOverlayBorders   = true;

    // ─────────────────────────────────────────────────── Accordion Animation ───

    [Header("Accordion Animation")]
    [Tooltip("The active region's band is this many times taller than each inactive band.")]
    [SerializeField] float activeBandScale = 3f;

    [Tooltip("Duration of the squeeze / expand animation when the region changes.")]
    [SerializeField] float transitionDuration = 0.45f;

    [Tooltip("Easing curve for the accordion transition. " +
             "Default EaseInOut gives a snappy-but-smooth feel.")]
    [SerializeField] AnimationCurve transitionCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    // ────────────────────────────────────────────────────── Private state ───

    RectTransform mapRect;
    Vector2       spriteSize;
    int           currentRegionIndex = 0;

    // Normalised heights of each band (index 0 = top = Region_1).  Always sums to 1.
    float[] bandHeights;
    float[] targetHeights;
    Coroutine bandTransition;

    // ──────────────────────────────────────────────────────────────────────

    void Awake()
    {
        panelRect = GetComponent<RectTransform>();
        smallAnchorMin = panelRect.anchorMin;
        smallAnchorMax = panelRect.anchorMax;
        smallOffsetMin = panelRect.offsetMin;
        smallOffsetMax = panelRect.offsetMax;

        if (mapImage == null) return;
        mapRect = mapImage.rectTransform;

        if (playerTransform == null)
        {
            var tagged = GameObject.FindGameObjectWithTag("Player");
            if (tagged != null) playerTransform = tagged.transform;
        }

        InitBandHeights(startRegion: 0, animated: false);

        if (useJourneyProgress && autoDetectRegionLength)
            DetectRegionLength();

        ComputeSpriteSize();
        LayoutRegionOverlays();
        ApplyOverlayColors(0);

        if (playerMarker != null)
        {
            playerMarker.sizeDelta = markerSize;
            var img = playerMarker.GetComponent<Image>();
            if (img != null && whaleSprite != null)
            {
                img.sprite         = whaleSprite;
                img.preserveAspect = true;
            }
        }
    }

    [Header("Expanded View Settings")]
    [Tooltip("Width of the panel when expanded")]
    [SerializeField] float expandedWidth = 400f;
    [Tooltip("Padding from top/bottom/right when expanded")]
    [SerializeField] float expandedPadding = 40f;
    [Tooltip("Animation speed for expanding/collapsing")]
    [SerializeField] float expandSpeed = 5f;

    RectTransform panelRect;
    Vector2 smallAnchorMin;
    Vector2 smallAnchorMax;
    Vector2 smallOffsetMin;
    Vector2 smallOffsetMax;
    float expandProgress = 0f;


    [Header("Zoom Settings")]
    [Tooltip("How much to zoom in when centered on the player in normal play.")]
    [SerializeField] float zoomScale = 4f;

    [Tooltip("Toggle the large map view.")]
    public bool isZoomedOut = false;


    void OnEnable()  => RegionManager.OnRegionChanged += HandleRegionChanged;
    void OnDisable() => RegionManager.OnRegionChanged -= HandleRegionChanged;

    void Start()
    {
        SyncFromRegionManager();

        if (RegionManager.Instance?.CurrentRegion != null)
            HandleRegionChanged(RegionManager.Instance.CurrentRegion);
    }

    void SyncFromRegionManager()
    {
        var rm = RegionManager.Instance;
        if (rm == null) return;

        // Pull region count and geometry directly from RegionManager so the
        // minimap automatically scales when those values change.
        int newTotal = (rm.regions != null && rm.regions.Length > 0) ? rm.regions.Length : totalRegions;
        if (newTotal != totalRegions)
        {
            totalRegions = newTotal;
            InitBandHeights(currentRegionIndex, animated: false);
        }

        // Z length — prefer RegionManager over auto-detect / manual override
        if (rm.regionLength > 0f)
        {
            regionLength = rm.regionLength;
            autoDetectRegionLength = false; // no need to scan triggers any more
        }

        // X bounds: RegionManager stores half-width so full range is ±regionHalfWidth
        worldMin.x = -rm.regionHalfWidth;
        worldMax.x =  rm.regionHalfWidth;

        ComputeSpriteSize();
        LayoutRegionOverlays();
    }

    // ────────────────────────────────── Band-height helpers ─────────────────

    // Initialise bandHeights so the given region is active.
    // If animated=false, also snaps targetHeights and skips the coroutine.
    void InitBandHeights(int startRegion, bool animated)
    {
        bandHeights   = new float[totalRegions];
        targetHeights = new float[totalRegions];

        ComputeTargetHeights(startRegion);
        if (!animated)
            System.Array.Copy(targetHeights, bandHeights, totalRegions);
    }

    // Write the target distribution: active = activeBandScale, others = 1.
    void ComputeTargetHeights(int activeIndex)
    {
        float total = activeBandScale + (totalRegions - 1);
        for (int i = 0; i < totalRegions; i++)
            targetHeights[i] = (i == activeIndex ? activeBandScale : 1f) / total;
    }

    // Return the (yMin, yMax) of band i in 0-1 UV space, accumulated from the top.
    // Region_0 is at the TOP (yMax = 1).
    (float yMin, float yMax) GetBandRect(int i)
    {
        float top = 1f;
        for (int j = 0; j < i && j < bandHeights.Length; j++)
            top -= bandHeights[j];
        float h = (i < bandHeights.Length) ? bandHeights[i] : 0f;
        return (top - h, top);
    }

    // ──────────────────────────────────────────── Region-length detection ───

    // Per-region start Z — updated every time the region changes.
    // With sequential world layout: regionStartZ[i] = i * regionLength
    void UpdateJourneyStart(int regionIndex)
    {
        journeyStartZ = regionIndex * regionLength;
    }

    void DetectRegionLength()
    {
#if UNITY_2022_2_OR_NEWER
        var triggers = FindObjectsByType<RegionTrigger>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
#else
        var triggers = FindObjectsOfType<RegionTrigger>(true);
#endif
        if (triggers == null || triggers.Length == 0)
        {
            Debug.LogWarning("[MinimapUI] No RegionTrigger found – keeping regionLength = " + regionLength);
            return;
        }

        // With sequential world layout each trigger is at region_index * perRegionLength + perRegionLength.
        // Dividing total span by region count gives us the per-region length.
        float maxZ = triggers.Max(t => t.transform.position.z);
        int   count = triggers.Length;
        if (count > 0 && maxZ > journeyStartZ + 1f)
        {
            regionLength = maxZ / count;   // e.g. 796 / 5 = 159.2
            Debug.Log($"[MinimapUI] Auto-detected regionLength = {regionLength:F2} " +
                      $"(total span {maxZ:F2}, {count} regions)");
        }
        else
        {
            Debug.LogWarning($"[MinimapUI] Could not auto-detect regionLength (maxZ={maxZ:F1}, count={count}).");
        }
    }

    // ──────────────────────────────────────────────── Region-change event ───

    void HandleRegionChanged(RegionDefinition region)
    {
        currentRegionIndex = region.regionIndex - 1;

        // Keep journeyStartZ in sync with sequential world layout
        if (useJourneyProgress)
            UpdateJourneyStart(currentRegionIndex);

        ApplyOverlayColors(currentRegionIndex);

        ComputeTargetHeights(currentRegionIndex);
        if (bandTransition != null) StopCoroutine(bandTransition);
        bandTransition = StartCoroutine(AnimateBands());
    }

    void ApplyOverlayColors(int activeIndex)
    {
        for (int i = 0; i < regionOverlays.Length; i++)
        {
            if (regionOverlays[i] == null) continue;
            regionOverlays[i].color = (i == activeIndex)
                ? overlayActiveColor
                : overlayInactiveColor;
        }
    }

    // ───────────────────────────────────────────────── Accordion coroutine ───

    IEnumerator AnimateBands()
    {
        float[] startHeights = (float[])bandHeights.Clone();
        float   elapsed      = 0f;

        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = transitionCurve.Evaluate(Mathf.Clamp01(elapsed / transitionDuration));

            for (int i = 0; i < totalRegions; i++)
                bandHeights[i] = Mathf.Lerp(startHeights[i], targetHeights[i], t);

            // Renormalise to prevent floating-point drift
            float sum = 0f;
            foreach (float h in bandHeights) sum += h;
            if (sum > 0f)
                for (int i = 0; i < totalRegions; i++)
                    bandHeights[i] /= sum;

            ComputeSpriteSize();
            LayoutRegionOverlays();
            yield return null;
        }

        // Snap to exact target values when done
        System.Array.Copy(targetHeights, bandHeights, totalRegions);
        ComputeSpriteSize();
        LayoutRegionOverlays();
        bandTransition = null;
    }

    // ──────────────────────────────────────────────────────────── Update ───

    void Update()
    {
        if (playerTransform == null || mapRect == null || playerMarker == null || panelRect == null) return;

        if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.mKey.wasPressedThisFrame)
        {
            isZoomedOut = !isZoomedOut;
        }

        // Expand/Collapse animation
        float targetProgress = isZoomedOut ? 1f : 0f;
        expandProgress = Mathf.MoveTowards(expandProgress, targetProgress, expandSpeed * Time.deltaTime);
        float t = Mathf.SmoothStep(0f, 1f, expandProgress);

        Vector2 largeAnchorMin = new Vector2(1, 0);
        Vector2 largeAnchorMax = new Vector2(1, 1);
        Vector2 largeOffsetMax = new Vector2(-expandedPadding, -expandedPadding);
        Vector2 largeOffsetMin = new Vector2(-expandedWidth - expandedPadding, expandedPadding);

        panelRect.anchorMin = Vector2.Lerp(smallAnchorMin, largeAnchorMin, t);
        panelRect.anchorMax = Vector2.Lerp(smallAnchorMax, largeAnchorMax, t);
        panelRect.offsetMin = Vector2.Lerp(smallOffsetMin, largeOffsetMin, t);
        panelRect.offsetMax = Vector2.Lerp(smallOffsetMax, largeOffsetMax, t);

        ComputeSpriteSize();
        // Update overlays so their rects scale properly during panel expansion
        LayoutRegionOverlays();

        Vector3 world = playerTransform.position;

        // Flipped X mapping to fix chirality (mirrored map) so turning feels correct
        float tx = Mathf.Clamp01(Mathf.InverseLerp(worldMax.x, worldMin.x, world.x));

        float tz;
        if (useJourneyProgress && regionLength > 0f)
        {
            float withinRegion = Mathf.Clamp01((world.z - journeyStartZ) / regionLength);
            var (bandMin, bandMax) = GetBandRect(currentRegionIndex);
            tz = Mathf.Lerp(bandMax, bandMin, withinRegion);
        }
        else
        {
            tz = Mathf.Clamp01(Mathf.InverseLerp(worldMin.y, worldMax.y, world.z));
        }

        Vector2 markerPos = MapUvToLocal(tx, tz);
            
        playerMarker.anchoredPosition = markerPos;

        float heading = 0f;
        if (playerTransform != null)
        {
            Vector3 fwd = playerTransform.forward;
            heading = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
        }

        if (rotateWithHeading)
        {
            // Corrected rotation to ensure the marker points in the direction of movement
            playerMarker.localRotation = Quaternion.Euler(0f, 0f, 180f - heading);
        }

        // Handle Zoom, Rotation, and Centering Smoothly
        float currentZoom = Mathf.Lerp(zoomScale, 1f, t);
        mapRect.localScale = new Vector3(currentZoom, currentZoom, 1f);
        
        // Target map rotation exactly counters heading to keep whale pointing UP
        float targetMapRot = heading + 180f;
        float currentMapRot = Mathf.LerpAngle(targetMapRot, 0f, t);
        mapRect.localRotation = Quaternion.Euler(0f, 0f, currentMapRot);

        Vector3 rotatedOffset = Quaternion.Euler(0f, 0f, currentMapRot) * (new Vector3(markerPos.x, markerPos.y, 0f) * currentZoom);
        Vector2 targetMapPos = new Vector2(-rotatedOffset.x, -rotatedOffset.y);
        
        mapRect.anchoredPosition = Vector2.Lerp(targetMapPos, Vector2.zero, t);
    }

    // ─────────────────────────────────────────────────────── Overlay layout ───

    void ComputeSpriteSize()
    {
        if (mapRect == null) return;
        Rect r = mapRect.rect;
        spriteSize = new Vector2(r.width, r.height);

        if (mapImage.sprite == null || !mapImage.preserveAspect) return;

        Rect  sr          = mapImage.sprite.rect;
        if (sr.height <= 0f || r.height <= 0f) return;

        float spriteAspect = sr.width / sr.height;
        float rectAspect   = r.width  / r.height;

        spriteSize = spriteAspect > rectAspect
            ? new Vector2(r.width,                  r.width / spriteAspect)
            : new Vector2(r.height * spriteAspect,  r.height);
    }

    void LayoutRegionOverlays()
    {
        if (bandHeights == null) return;

        for (int i = 0; i < regionOverlays.Length && i < totalRegions; i++)
        {
            var overlay = regionOverlays[i];
            if (overlay == null) continue;

            var (yMin, yMax) = GetBandRect(i);
            Rect routeRect = GetPlayableMapArea();

            float overlayYMin = routeRect.yMin + yMin * routeRect.height;
            float overlayYMax = routeRect.yMin + yMax * routeRect.height;
            float h           = (overlayYMax - overlayYMin) * spriteSize.y;
            float xCenter     = (routeRect.center.x - 0.5f) * spriteSize.x;
            float yCenter     = ((overlayYMin + overlayYMax) * 0.5f - 0.5f) * spriteSize.y;

            var rt = overlay.rectTransform;
            rt.anchorMin        = new Vector2(0.5f, 0.5f);
            rt.anchorMax        = new Vector2(0.5f, 0.5f);
            rt.pivot            = new Vector2(0.5f, 0.5f);
            rt.sizeDelta        = new Vector2(spriteSize.x * routeRect.width, h);
            rt.anchoredPosition = new Vector2(xCenter, yCenter);

            if (drawOverlayBorders && overlay.sprite == null)
                overlay.sprite = BuildBorderSprite(overlayBorderColor);
        }
    }

    Rect GetPlayableMapArea()
    {
        float x = Mathf.Clamp01(playableMapArea.x);
        float y = Mathf.Clamp01(playableMapArea.y);
        float w = Mathf.Clamp(playableMapArea.width, 0.001f, 1f - x);
        float h = Mathf.Clamp(playableMapArea.height, 0.001f, 1f - y);
        return new Rect(x, y, w, h);
    }

    Vector2 MapUvToLocal(float tx, float ty)
    {
        Rect routeRect = GetPlayableMapArea();
        float mapX = routeRect.xMin + Mathf.Clamp01(tx) * routeRect.width;
        float mapY = routeRect.yMin + Mathf.Clamp01(ty) * routeRect.height;

        return new Vector2(
            (mapX - 0.5f) * spriteSize.x,
            (mapY - 0.5f) * spriteSize.y);
    }

    // ──────────────────────────────────────── Public / editor-tool hooks ───

    public void RebuildOverlayLayout()
    {
        if (bandHeights == null) InitBandHeights(currentRegionIndex, animated: false);
        ComputeSpriteSize();
        LayoutRegionOverlays();
    }

    public void RefreshAll()
    {
        if (mapImage != null) mapRect = mapImage.rectTransform;
        if (useJourneyProgress && autoDetectRegionLength) DetectRegionLength();
        if (bandHeights == null) InitBandHeights(currentRegionIndex, animated: false);
        ComputeSpriteSize();
        LayoutRegionOverlays();
    }

    // ──────────────────────────────────────────────────── Sprite builders ───

    static Sprite BuildBorderSprite(Color border)
    {
        const int S   = 32;
        var       tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        var       px  = new Color[S * S];

        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            bool edge = x == 0 || x == S - 1 || y == 0 || y == S - 1;
            px[y * S + x] = edge ? border : Color.clear;
        }

        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f,
                             0, SpriteMeshType.FullRect, new Vector4(2, 2, 2, 2));
    }

    static void FillEllipseAA(Color[] px, int S, float cx, float cy, float rx, float ry,
                               Color col, float rotDeg = 0f)
    {
        float rad  = rotDeg * Mathf.Deg2Rad;
        float ca   = Mathf.Cos(rad), sa = Mathf.Sin(rad);
        float span = Mathf.Max(rx, ry) + 2f;
        int   x0   = Mathf.Max(0, Mathf.FloorToInt(cx - span));
        int   x1   = Mathf.Min(S - 1, Mathf.CeilToInt(cx + span));
        int   y0   = Mathf.Max(0, Mathf.FloorToInt(cy - span));
        int   y1   = Mathf.Min(S - 1, Mathf.CeilToInt(cy + span));

        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
        {
            float dx = (x + 0.5f) - cx, dy = (y + 0.5f) - cy;
            float lx =  ca * dx + sa * dy, ly = -sa * dx + ca * dy;
            float d  = lx * lx / (rx * rx) + ly * ly / (ry * ry);
            if (d > 1.4f) continue;
            float a = Mathf.Clamp01((1f - d) / 0.05f + 0.5f);
            if (a > 0f) BlendPixel(px, S, x, y, col, a);
        }
    }

    static void FillFlukeAA(Color[] px, int S, float cx, float cy, float rx, float ry,
                             float rotDeg, Color col)
        => FillEllipseAA(px, S, cx, cy, rx, ry, col, rotDeg);

    static void BlendPixel(Color[] px, int S, int x, int y, Color src, float alpha)
    {
        int   idx = y * S + x;
        Color dst = px[idx];
        float sa  = src.a * alpha, oa = dst.a * (1f - sa), na = sa + oa;
        if (na < 0.0001f) return;
        px[idx] = new Color(
            (src.r * sa + dst.r * oa) / na,
            (src.g * sa + dst.g * oa) / na,
            (src.b * sa + dst.b * oa) / na, na);
    }
}
