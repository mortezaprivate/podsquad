using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// Controls the minimap, whale marker, region labels, guide dashes, and expanded map view.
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

    [Header("Next-Region Guide")]
    [Tooltip("Show a dashed line from the whale marker to the next region's entry point.")]
    [SerializeField] bool showGuideLine = true;
    [Tooltip("World-space X of the exit point of each region (= start of the next one). " +
             "Index N is consulted while the whale is in region N.")]
    [SerializeField] float[] regionExitX = new float[5];
    [Tooltip("Number of dashes drawn along the guide.")]
    [SerializeField] int   guideDashCount   = 12;
    [SerializeField] Vector2 guideDashSize  = new Vector2(6f, 3f);
    [SerializeField] Color guideDashColor   = new Color(1f, 1f, 1f, 0.85f);
    [Tooltip("Seconds for one full pulse — dashes travel from whale → target in this time, then loop.")]
    [SerializeField] float guideCycleSeconds = 2.5f;

    [Header("Next-Region Guide — Hand-drawn Look")]
    [Tooltip("Perpendicular wobble (px) so the dashes don't sit on a perfect straight line.")]
    [SerializeField] float guideWobbleAmplitude = 6f;
    [Tooltip("Higher = more frequent zig-zags along the line.")]
    [SerializeField] float guideWobbleFrequency = 3f;
    [Tooltip("Per-dash size variance, 0..1 (e.g. 0.35 = ±35% in width / height).")]
    [SerializeField] float guideSizeJitter = 0.35f;
    [Tooltip("Per-dash rotation jitter (degrees), added on top of the line angle.")]
    [SerializeField] float guideRotationJitter = 14f;

    RectTransform[] m_guideDashes;

    [Header("Region Name Label")]
    [SerializeField] bool showRegionLabel = true;
    [SerializeField] float regionLabelHeight = 36f;
    [SerializeField] float regionLabelGap = 6f;
    [SerializeField] float regionLabelFontSize = 22f;
    [SerializeField] Color regionLabelColor = Color.white;
    [SerializeField] Color regionLabelBgColor = new Color(0f, 0f, 0f, 0.55f);
    [SerializeField] float expandedRegionLabelWidth = 180f;
    [SerializeField] float expandedRegionLabelRightGap = 12f;

    TMPro.TextMeshProUGUI[] regionLabels;
    RectTransform[] regionLabelRTs;
    Canvas[] regionLabelCanvases;

    [Header("Panel Lock-to-Region")]
    [Tooltip("Resize the minimap panel so its aspect ratio matches one region tile. " +
             "Eliminates letterboxing inside the viewport.")]
    [SerializeField] bool lockPanelToRegionAspect = true;
    [Tooltip("Which dimension to keep fixed when locking aspect (the other is computed).")]
    [SerializeField] PanelBaseDim panelBaseDim = PanelBaseDim.KeepHeight;
    [Tooltip("Inner padding (px) around the region tile inside the panel.")]
    [SerializeField] Vector2 panelPadding = new Vector2(8f, 8f);
    public enum PanelBaseDim { KeepHeight, KeepWidth }

    [Header("Map Alignment")]
    [Tooltip("Normalized area of the sprite that represents the playable route. " +
             "x/y are bottom-left; width/height are 0..1 sprite fractions.")]
    [SerializeField] Rect playableMapArea = new Rect(0f, 0f, 1f, 1f);

    // ──────────────────────────────────────────────────────────── Marker ───

    [Header("Marker")]
    [SerializeField] Vector2 markerSize        = new Vector2(26f, 26f);
    [SerializeField] bool    rotateWithHeading = true;
    [Tooltip("Mirror the marker sprite horizontally (around its Y axis).")]
    [SerializeField] bool    markerFlipX       = false;
    [Tooltip("Mirror the marker sprite vertically (around its X axis).")]
    [SerializeField] bool    markerFlipY       = false;
    [Tooltip("Overhead PNG of the whale. Applied to the PlayerMarker Image at runtime when whaleAnimFrames is empty.")]
    [SerializeField] Sprite  whaleSprite;

    [Tooltip("Looping animation frames for the whale marker (e.g. tail_up, not_moving, tail_down). Applied in order.")]
    [SerializeField] Sprite[] whaleAnimFrames;
    [Tooltip("Frames per second when the whale is idle.")]
    [SerializeField] float whaleAnimIdleFps = 2f;
    [Tooltip("Frames per second when the whale is moving.")]
    [SerializeField] float whaleAnimMovingFps = 8f;
    [Tooltip("World units/sec above which the whale counts as 'moving'.")]
    [SerializeField] float whaleMovingThreshold = 0.05f;

    Image     m_markerImage;
    float     m_animTime;
    int       m_animFrame;
    Vector3   m_lastPlayerPos;
    bool      m_hasLastPos;

    // ──────────────────────────────────────────── Region Overlays & Colors ───

    [Header("Region Overlays  (top → bottom: Region_1 … Region_5)")]
    [Tooltip("One semi-transparent Image per region, child of MapImage.")]
    [SerializeField] Image[] regionOverlays = new Image[5];

    [SerializeField] Color overlayActiveColor   = new Color(1f, 0.85f, 0.10f, 0.40f);
    [SerializeField] Color overlayInactiveColor = new Color(1f, 1f,   1f,    0.08f);
    [SerializeField] Color overlayBorderColor   = new Color(1f, 1f,   1f,    0.55f);
    [SerializeField] bool  drawOverlayBorders   = true;

    // ─────────────────────────────────────────────────── Accordion Animation ───

    [Header("Region Tile Scroll")]
    [Tooltip("Duration of the scroll animation when the region changes.")]
    [SerializeField] float transitionDuration = 0.5f;

    // ────────────────────────────────────────────────────── Private state ───

    RectTransform mapRect;
    Vector2       spriteSize;
    int           currentRegionIndex = 0;

    // Normalised heights of each band (index 0 = top = Region_1).  Always sums to 1.
    // After the tile-scroll refactor these are always equal (1/totalRegions),
    // but the array is kept so overlay layout / band-rect helpers continue to work.
    float[] bandHeights;
    float[] targetHeights;

    // Tile-scroll: currentScrollUV is the sprite-V coord (0..1, 0=bottom) currently
    // centred in the viewport. targetScrollUV is what we are animating toward.
    float currentScrollUV = 0.5f;
    float targetScrollUV  = 0.5f;
    float scrollVelocity;

    // ──────────────────────────────────────────────────────────────────────

    void Awake()
    {
        // Cache the panel size and anchors so the M-key expansion can animate back to them.
        panelRect = GetComponent<RectTransform>();

        if (lockPanelToRegionAspect && mapImage != null && mapImage.sprite != null)
            ResizePanelToRegionAspect();

        smallAnchorMin = panelRect.anchorMin;
        smallAnchorMax = panelRect.anchorMax;
        smallOffsetMin = panelRect.offsetMin;
        smallOffsetMax = panelRect.offsetMax;
        panelCanvas = GetComponent<Canvas>();
        if (panelCanvas == null)
            panelCanvas = gameObject.AddComponent<Canvas>();
        // Normal mode uses the parent's sorting. Expanded mode raises this canvas later.
        panelCanvas.overrideSorting = false;

        if (mapImage == null) return;
        mapRect = mapImage.rectTransform;

        if (playerTransform == null)
        {
            // If the inspector reference is empty, try the standard Player tag.
            var tagged = GameObject.FindGameObjectWithTag("Player");
            if (tagged != null) playerTransform = tagged.transform;
        }

        InitBandHeights(startRegion: 0, animated: false);

        // Clip the map to the panel so off-tile content is hidden.
        if (GetComponent<UnityEngine.UI.RectMask2D>() == null)
            gameObject.AddComponent<UnityEngine.UI.RectMask2D>();

        if (showRegionLabel) BuildRegionLabels();
        if (showGuideLine)   BuildGuideDashes();

        // Snap initial scroll to region 0's centre.
        Rect rr = GetPlayableMapArea();
        float frac0 = 1f - 0.5f / Mathf.Max(1, totalRegions);
        targetScrollUV  = rr.yMin + frac0 * rr.height;
        currentScrollUV = targetScrollUV;

        if (useJourneyProgress && autoDetectRegionLength)
            DetectRegionLength();

        ComputeSpriteSize();
        LayoutRegionOverlays();
        ApplyOverlayColors(0);

        if (playerMarker != null)
        {
            playerMarker.sizeDelta = markerSize;
            m_markerImage = playerMarker.GetComponent<Image>();
            if (m_markerImage != null)
            {
                m_markerImage.preserveAspect = true;
                // Only override the editor-assigned sprite when we have animation frames
                // (so manually-set sprites like spritesheet_0 stick).
                if (whaleAnimFrames != null && whaleAnimFrames.Length > 0 && whaleAnimFrames[0] != null)
                    m_markerImage.sprite = whaleAnimFrames[0];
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
    [Tooltip("Sorting order used while the expanded minimap overlaps popup UI.")]
    [SerializeField] int expandedSortingOrder = 230;

    RectTransform panelRect;
    Canvas panelCanvas;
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
        else
            UpdateRegionLabelTexts();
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
            if (showRegionLabel) BuildRegionLabels();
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

    // All bands equal: the tile-scroll system zooms one band to fill the viewport,
    // so we no longer want the accordion sizing.
    void ComputeTargetHeights(int _activeIndex)
    {
        float h = totalRegions > 0 ? 1f / totalRegions : 1f;
        for (int i = 0; i < totalRegions; i++)
            targetHeights[i] = h;
        if (bandHeights != null)
            for (int i = 0; i < totalRegions; i++)
                bandHeights[i] = h;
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
        // Include inactive triggers because future regions may not be active yet.
        var triggers = FindObjectsByType<RegionTrigger>(
            FindObjectsInactive.Include);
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
        // Region definitions are 1-based, arrays are 0-based.
        currentRegionIndex = region.regionIndex - 1;

        // Keep journeyStartZ in sync with sequential world layout
        if (useJourneyProgress)
            UpdateJourneyStart(currentRegionIndex);

        ApplyOverlayColors(currentRegionIndex);

        // Target the new region's band centre in sprite-V space (0=bottom, 1=top),
        // accounting for playableMapArea (the V-strip of the sprite the regions live in).
        Rect routeRect = GetPlayableMapArea();
        float bandFracV = 1f - (currentRegionIndex + 0.5f) / Mathf.Max(1, totalRegions);
        targetScrollUV = routeRect.yMin + bandFracV * routeRect.height;
        scrollVelocity = 0f;

        UpdateRegionLabelTexts();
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


    // ──────────────────────────────────────────────────────────── Update ───

    void Update()
    {
        if (playerTransform == null || mapRect == null || playerMarker == null || panelRect == null) return;

        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null && kb.mKey.wasPressedThisFrame)
        {
            isZoomedOut = !isZoomedOut;
        }

        // Expand/collapse animation, where 0 is small minimap and 1 is full-height map.
        float targetProgress = isZoomedOut ? 1f : 0f;
        expandProgress = Mathf.MoveTowards(expandProgress, targetProgress, expandSpeed * Time.deltaTime);
        float t = Mathf.SmoothStep(0f, 1f, expandProgress);
        UpdateExpandedSorting(t);

        Vector2 largeAnchorMin = new Vector2(1, 0);
        Vector2 largeAnchorMax = new Vector2(1, 1);
        Vector2 largeOffsetMax = new Vector2(-expandedPadding, -expandedPadding);
        Vector2 largeOffsetMin = new Vector2(-expandedWidth - expandedPadding, expandedPadding);

        panelRect.anchorMin = Vector2.Lerp(smallAnchorMin, largeAnchorMin, t);
        panelRect.anchorMax = Vector2.Lerp(smallAnchorMax, largeAnchorMax, t);
        panelRect.offsetMin = Vector2.Lerp(smallOffsetMin, largeOffsetMin, t);
        panelRect.offsetMax = Vector2.Lerp(smallOffsetMax, largeOffsetMax, t);

        ComputeSpriteSize();
        LayoutRegionOverlays();

        Vector3 world = playerTransform.position;

        // Flipped X mapping (matches existing chirality fix).
        float tx = Mathf.Clamp01(Mathf.InverseLerp(worldMax.x, worldMin.x, world.x));

        // Compute the whale's vertical map coordinate. 0 is bottom, 1 is top.
        float worldUV;
        if (useJourneyProgress && regionLength > 0f)
        {
            // Journey mode maps progress inside the current region to that region's band.
            float withinRegion = Mathf.Clamp01((world.z - journeyStartZ) / regionLength);
            var (bandMin, bandMax) = GetBandRect(currentRegionIndex);
            worldUV = Mathf.Lerp(bandMax, bandMin, withinRegion);
        }
        else
        {
            worldUV = Mathf.Clamp01(Mathf.InverseLerp(worldMin.y, worldMax.y, world.z));
        }

        // Smoothly move the map's scroll position toward the active region.
        currentScrollUV = transitionDuration > 0f
            ? Mathf.SmoothDamp(currentScrollUV, targetScrollUV, ref scrollVelocity, transitionDuration)
            : targetScrollUV;

        // Tile zoom: pick the smaller of (panelH / bandH, panelW / bandW) so the
        // whole region tile is visible ("contain" fit). Avoids cropping a wide tile
        // when filling height, or a tall tile when filling width.
        Rect routeRectZ = GetPlayableMapArea();
        float bandPixelH = spriteSize.y * routeRectZ.height / Mathf.Max(1, totalRegions);
        float bandPixelW = spriteSize.x * routeRectZ.width;
        float panelH = mapRect.rect.height - panelPadding.y * 2f;
        float panelW = mapRect.rect.width  - panelPadding.x * 2f;
        float zoomH  = bandPixelH > 0.0001f ? panelH / bandPixelH : 1f;
        float zoomW  = bandPixelW > 0.0001f ? panelW / bandPixelW : 1f;
        float tileZoom = Mathf.Min(zoomH, zoomW);
        // M-key zoom-out lerps back to 1x so the whole route becomes visible.
        float currentZoom = Mathf.Lerp(tileZoom, 1f, t);

        // Translate the map so the active scroll-V (vertical) and the playable
        // area's X centre (horizontal) both end up at the viewport centre.
        float scrollOffsetY = (0.5f - currentScrollUV) * spriteSize.y * currentZoom;
        float scrollOffsetX = (0.5f - routeRectZ.center.x) * spriteSize.x * currentZoom;

        mapRect.localScale       = new Vector3(currentZoom, currentZoom, 1f);
        mapRect.localRotation    = Quaternion.identity;
        mapRect.anchoredPosition = Vector2.Lerp(new Vector2(scrollOffsetX, scrollOffsetY), Vector2.zero, t);

        // Marker is a child of mapRect, so counter-scale it to keep the icon the same screen size.
        Vector2 markerLocal = MapUvToLocal(tx, worldUV);
        playerMarker.anchoredPosition = markerLocal;
        if (currentZoom > 0.0001f)
        {
            float inv = 1f / currentZoom;
            playerMarker.localScale = new Vector3(
                markerFlipX ? -inv : inv,
                markerFlipY ? -inv : inv,
                1f);
        }

        // Marker heading rotation.
        float heading = 0f;
        Vector3 fwd = playerTransform.forward;
        heading = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
        playerMarker.localRotation = rotateWithHeading
            ? Quaternion.Euler(0f, 0f, 180f - heading)
            : Quaternion.identity;

        TickWhaleAnimation(world);

        if (showGuideLine) UpdateGuideDashes(markerLocal, currentZoom);
        if (showRegionLabel) UpdateRegionLabelLayout(t);
    }

    void TickWhaleAnimation(Vector3 worldPos)
    {
        if (m_markerImage == null || whaleAnimFrames == null || whaleAnimFrames.Length == 0) return;

        // Detect motion via positional delta over time.
        float dt = Time.deltaTime;
        float speed = 0f;
        if (m_hasLastPos && dt > 0f)
            speed = (worldPos - m_lastPlayerPos).magnitude / dt;
        m_lastPlayerPos = worldPos;
        m_hasLastPos = true;

        bool moving = speed > whaleMovingThreshold;
        float fps = moving ? whaleAnimMovingFps : whaleAnimIdleFps;
        if (fps <= 0f) return;

        m_animTime += dt * fps;
        while (m_animTime >= 1f)
        {
            m_animTime -= 1f;
            m_animFrame = (m_animFrame + 1) % whaleAnimFrames.Length;
        }
        var s = whaleAnimFrames[m_animFrame];
        if (s != null && m_markerImage.sprite != s) m_markerImage.sprite = s;
    }

    void UpdateExpandedSorting(float expandedT)
    {
        if (panelCanvas == null)
            return;

        // When expanded, raise the minimap above the encounter popup canvas.
        bool shouldRaise = expandedT > 0.01f;
        panelCanvas.overrideSorting = shouldRaise;
        if (shouldRaise)
            panelCanvas.sortingOrder = expandedSortingOrder;
    }

    // ─────────────────────────────────────────────────────── Overlay layout ───

    void ComputeSpriteSize()
    {
        if (mapRect == null) return;
        Rect r = mapRect.rect;
        spriteSize = new Vector2(r.width, r.height);

        if (mapImage.sprite == null || !mapImage.preserveAspect) return;

        // PreserveAspect means the visible sprite may be smaller than the RectTransform.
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

            // Convert normalised map coordinates into local UI pixels.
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
        // Clamp the inspector rect so invalid values cannot push the marker off-map.
        float x = Mathf.Clamp01(playableMapArea.x);
        float y = Mathf.Clamp01(playableMapArea.y);
        float w = Mathf.Clamp(playableMapArea.width, 0.001f, 1f - x);
        float h = Mathf.Clamp(playableMapArea.height, 0.001f, 1f - y);
        return new Rect(x, y, w, h);
    }

    Vector2 MapUvToLocal(float tx, float ty)
    {
        // Convert a 0-1 map position into the RectTransform's local coordinates.
        Rect routeRect = GetPlayableMapArea();
        float mapX = routeRect.xMin + Mathf.Clamp01(tx) * routeRect.width;
        float mapY = routeRect.yMin + Mathf.Clamp01(ty) * routeRect.height;

        return new Vector2(
            (mapX - 0.5f) * spriteSize.x,
            (mapY - 0.5f) * spriteSize.y);
    }

    // ──────────────────────────────────────── Public / editor-tool hooks ───

    void BuildGuideDashes()
    {
        if (mapRect == null || guideDashCount <= 0) return;

        // Tear down any existing dashes (count may have changed at runtime).
        if (m_guideDashes != null)
        {
            for (int i = 0; i < m_guideDashes.Length; i++)
                if (m_guideDashes[i] != null) Destroy(m_guideDashes[i].gameObject);
        }

        m_guideDashes = new RectTransform[guideDashCount];
        for (int i = 0; i < guideDashCount; i++)
        {
            // Each dash is a tiny UI image that gets positioned along the path each frame.
            var go = new GameObject($"GuideDash_{i}", typeof(RectTransform));
            go.transform.SetParent(mapRect, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = guideDashSize;
            var img = go.AddComponent<Image>();
            img.color = guideDashColor;
            img.raycastTarget = false;
            m_guideDashes[i] = rt;
        }
    }

    void UpdateGuideDashes(Vector2 whaleLocal, float currentZoom)
    {
        if (showGuideLine && (m_guideDashes == null || m_guideDashes.Length != guideDashCount))
            BuildGuideDashes();
        if (m_guideDashes == null || m_guideDashes.Length == 0) return;
        if (regionExitX == null || currentRegionIndex < 0
            || currentRegionIndex >= regionExitX.Length)
        {
            SetGuideAlpha(0f);
            return;
        }

        // X comes from the configured per-region exit value.
        float entryX = regionExitX[currentRegionIndex];
        float tx = Mathf.Clamp01(Mathf.InverseLerp(worldMax.x, worldMin.x, entryX));

        // Y is always the BOTTOM of the current band (= end of current region / start of next).
        var (bandMin, _bandMax) = GetBandRect(currentRegionIndex);
        float targetUV = bandMin;

        Vector2 targetLocal = MapUvToLocal(tx, targetUV);

        float cycle = Mathf.Max(0.0001f, guideCycleSeconds);
        float invZoom = currentZoom > 0.0001f ? 1f / currentZoom : 1f;

        Vector2 lineDir = targetLocal - whaleLocal;
        float lineAngle = lineDir.sqrMagnitude > 0.0001f
            ? Mathf.Atan2(lineDir.y, lineDir.x) * Mathf.Rad2Deg : 0f;
        Vector2 perp = new Vector2(-lineDir.y, lineDir.x);
        if (perp.sqrMagnitude > 0.0001f) perp.Normalize();

        for (int i = 0; i < m_guideDashes.Length; i++)
        {
            float baseOffset = (i + 0.5f) / m_guideDashes.Length;
            float phase = Mathf.Repeat(baseOffset + Time.time / cycle, 1f);
            float t = Mathf.SmoothStep(0f, 1f, phase);

            // Stable per-dash seed keeps each dash looking random without jittering every frame.
            float seed = i * 17.13f;

            // Perpendicular wobble using Perlin noise along the line.
            float wobbleN = (Mathf.PerlinNoise(t * guideWobbleFrequency, seed) - 0.5f) * 2f;
            Vector2 wobble = perp * (wobbleN * guideWobbleAmplitude);

            Vector2 pos = Vector2.Lerp(whaleLocal, targetLocal, t) + wobble;

            // Fade in at head, out at tail.
            float alpha = guideDashColor.a * Mathf.Sin(phase * Mathf.PI);

            // Per-dash size jitter (±guideSizeJitter).
            float sizeN = Mathf.PerlinNoise(seed * 0.31f, 4.2f) * 2f - 1f;
            float sizeMul = 1f + sizeN * Mathf.Clamp01(guideSizeJitter);

            // Per-dash rotation jitter, on top of the line angle.
            float rotN = (Mathf.PerlinNoise(seed * 0.47f, 9.1f) - 0.5f) * 2f;
            float dashAngle = lineAngle + rotN * guideRotationJitter;

            var rt = m_guideDashes[i];
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(guideDashSize.x * sizeMul, guideDashSize.y * sizeMul);
            rt.localScale = new Vector3(invZoom, invZoom, 1f);
            rt.localRotation = Quaternion.Euler(0f, 0f, dashAngle);

            var img = rt.GetComponent<Image>();
            if (img != null)
            {
                var c = guideDashColor; c.a = Mathf.Clamp01(alpha);
                img.color = c;
            }
        }
    }

    void SetGuideAlpha(float a)
    {
        if (m_guideDashes == null) return;
        for (int i = 0; i < m_guideDashes.Length; i++)
        {
            var img = m_guideDashes[i] != null ? m_guideDashes[i].GetComponent<Image>() : null;
            if (img != null) { var c = img.color; c.a = a; img.color = c; }
        }
    }

    void BuildRegionLabels()
    {
        // Sibling of the panel (so the panel's RectMask2D doesn't clip it).
        var parent = panelRect.parent != null ? panelRect.parent : (Transform)panelRect;

        if (regionLabelRTs != null)
        {
            for (int i = 0; i < regionLabelRTs.Length; i++)
                if (regionLabelRTs[i] != null) Destroy(regionLabelRTs[i].gameObject);
        }

        int count = Mathf.Max(1, totalRegions);
        regionLabels = new TMPro.TextMeshProUGUI[count];
        regionLabelRTs = new RectTransform[count];
        regionLabelCanvases = new Canvas[count];

        for (int i = 0; i < count; i++)
        {
            var go = new GameObject($"MinimapRegionLabel_{i + 1}", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var labelRT = (RectTransform)go.transform;
            labelRT.anchorMin = labelRT.anchorMax = new Vector2(0.5f, 0.5f);
            labelRT.pivot = new Vector2(0.5f, 0.5f);
            labelRT.sizeDelta = new Vector2(panelRect.rect.width, regionLabelHeight);

            var bg = go.AddComponent<UnityEngine.UI.Image>();
            bg.color = regionLabelBgColor;
            bg.raycastTarget = false;

            var labelCanvas = go.AddComponent<Canvas>();
            labelCanvas.overrideSorting = false;

            var textGO = new GameObject("Text", typeof(RectTransform));
            textGO.transform.SetParent(go.transform, false);
            var textRT = (RectTransform)textGO.transform;
            textRT.anchorMin = Vector2.zero;
            textRT.anchorMax = Vector2.one;
            textRT.offsetMin = new Vector2(8f, 4f);
            textRT.offsetMax = new Vector2(-8f, -4f);

            var label = textGO.AddComponent<TMPro.TextMeshProUGUI>();
            if (label.font == null)
                label.font = Resources.Load<TMPro.TMP_FontAsset>("Fonts & Materials/LiberationSans SDF")
                             ?? TMPro.TMP_Settings.defaultFontAsset;
            label.fontSize = regionLabelFontSize;
            label.color = regionLabelColor;
            label.alignment = TMPro.TextAlignmentOptions.Center;
            label.raycastTarget = false;
            label.text = "";

            regionLabelRTs[i] = labelRT;
            regionLabels[i] = label;
            regionLabelCanvases[i] = labelCanvas;
        }

        UpdateRegionLabelTexts();
        UpdateRegionLabelLayout(isZoomedOut ? 1f : 0f);
    }

    void UpdateRegionLabelTexts()
    {
        if (regionLabels == null) return;
        var rm = RegionManager.Instance;

        // Pull names from RegionManager, falling back to numbered labels.
        for (int i = 0; i < regionLabels.Length; i++)
        {
            if (regionLabels[i] == null) continue;
            string name = "";
            if (rm != null && rm.regions != null
                && i >= 0 && i < rm.regions.Length
                && rm.regions[i] != null)
            {
                name = rm.regions[i].displayName;
            }
            regionLabels[i].text = string.IsNullOrEmpty(name) ? $"Region {i + 1}" : name;
        }
    }

    void UpdateRegionLabelLayout(float zoomOutT)
    {
        if (regionLabelRTs == null || panelRect == null || mapRect == null) return;

        // Small mode shows only the current label; expanded mode shows every region label.
        bool expanded = zoomOutT > 0.5f;
        for (int i = 0; i < regionLabelRTs.Length; i++)
        {
            RectTransform rt = regionLabelRTs[i];
            if (rt == null) continue;

            bool visible = expanded || i == currentRegionIndex;
            rt.gameObject.SetActive(visible);
            if (!visible) continue;

            if (regionLabelCanvases != null && i < regionLabelCanvases.Length && regionLabelCanvases[i] != null)
            {
                regionLabelCanvases[i].overrideSorting = expanded;
                if (expanded)
                    regionLabelCanvases[i].sortingOrder = expandedSortingOrder + 1;
            }

            if (expanded)
            {
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                Rect routeRect = GetPlayableMapArea();
                float bandFracV = 1f - (i + 0.5f) / Mathf.Max(1, totalRegions);
                float mapY = routeRect.yMin + bandFracV * routeRect.height;
                float mapRight = routeRect.xMax;
                Vector2 mapLocal = new Vector2(
                    (mapRight - 0.5f) * spriteSize.x,
                    (mapY - 0.5f) * spriteSize.y);

                rt.pivot = new Vector2(0f, 0.5f);
                rt.sizeDelta = new Vector2(expandedRegionLabelWidth, regionLabelHeight);
                rt.position = mapRect.TransformPoint(mapLocal)
                              + mapRect.TransformVector(new Vector3(expandedRegionLabelRightGap, 0f, 0f));
            }
            else
            {
                rt.anchorMin = panelRect.anchorMin;
                rt.anchorMax = panelRect.anchorMax;
                rt.pivot = panelRect.pivot;
                rt.sizeDelta = new Vector2(panelRect.rect.width, regionLabelHeight);
                rt.anchoredPosition = panelRect.anchoredPosition
                                      + new Vector2(0f, -panelRect.rect.height - regionLabelGap);
            }
        }
    }

    void ResizePanelToRegionAspect()
    {
        if (panelRect == null || mapImage == null || mapImage.sprite == null) return;
        Rect sr = mapImage.sprite.rect;
        Rect rr = GetPlayableMapArea();
        int  n  = Mathf.Max(1, totalRegions);

        // Region tile dimensions in sprite pixels.
        float tileW = sr.width  * rr.width;
        float tileH = sr.height * rr.height / n;
        if (tileW <= 0.0001f || tileH <= 0.0001f) return;

        float tileAspect = tileW / tileH;   // width / height
        Vector2 size = panelRect.sizeDelta;

        if (panelBaseDim == PanelBaseDim.KeepHeight)
        {
            float innerH = size.y - panelPadding.y * 2f;
            float innerW = innerH * tileAspect;
            size.x = innerW + panelPadding.x * 2f;
        }
        else
        {
            float innerW = size.x - panelPadding.x * 2f;
            float innerH = innerW / tileAspect;
            size.y = innerH + panelPadding.y * 2f;
        }

        panelRect.sizeDelta = size;
    }

    public void RebuildOverlayLayout()
    {
        if (bandHeights == null) InitBandHeights(currentRegionIndex, animated: false);
        ComputeSpriteSize();
        LayoutRegionOverlays();
    }

    public void RefreshAll()
    {
        // Public hook for editor tools after minimap inspector values change.
        if (mapImage != null) mapRect = mapImage.rectTransform;
        if (useJourneyProgress && autoDetectRegionLength) DetectRegionLength();
        if (bandHeights == null) InitBandHeights(currentRegionIndex, animated: false);
        if (showRegionLabel && (regionLabelRTs == null || regionLabelRTs.Length != Mathf.Max(1, totalRegions)))
            BuildRegionLabels();
        ComputeSpriteSize();
        LayoutRegionOverlays();
    }

    // ──────────────────────────────────────────────────── Sprite builders ───

    static Sprite BuildBorderSprite(Color border)
    {
        // Create a tiny square border sprite for region overlay outlines.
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
        // Draw a soft ellipse into a pixel array. The AA means anti-aliased edges.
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
        // Alpha blend one generated pixel over whatever was already there.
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
