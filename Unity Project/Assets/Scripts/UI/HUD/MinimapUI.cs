using UnityEngine;
using UnityEngine.UI;

// Minimap that respects the map sprite's true aspect ratio so the player
// marker and region overlays line up with the geographic image. Generates an
// overhead cartoon whale at runtime, rotates it with the whale's heading, and
// dims/highlights overlay bands matching the real region layout on the map.
public class MinimapUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] Image          mapImage;
    [SerializeField] RectTransform  playerMarker;
    [SerializeField] Transform      playerTransform;

    [Header("World Bounds (game-world X / Z that map's left/right and bottom/top correspond to)")]
    [Tooltip("World X at left edge of map, world Z at bottom edge of map")]
    public Vector2 worldMin = new Vector2(-50f, -50f);
    [Tooltip("World X at right edge of map, world Z at top edge of map")]
    public Vector2 worldMax = new Vector2( 50f,  50f);

    [Header("Marker")]
    [SerializeField] Vector2 markerSize = new Vector2(26f, 26f);
    [SerializeField] bool    rotateWithHeading = true;

    [Header("Region Overlays (top→bottom: Region_1 … Region_5)")]
    [Tooltip("One semi-transparent Image per region, child of MapImage")]
    [SerializeField] Image[] regionOverlays = new Image[5];

    [Tooltip("Vertical band each region occupies on the map (yMin, yMax) in 0–1 UV. " +
             "yMax = north/top, yMin = south/bottom. Defaults match map.png geography.")]
    [SerializeField] Vector2[] regionBands = new Vector2[]
    {
        new Vector2(0.83f, 1.00f), // Region_1 — Coral Sea / GBR
        new Vector2(0.62f, 0.83f), // Region_2 — East Australian coast
        new Vector2(0.38f, 0.62f), // Region_3 — Tasman Sea
        new Vector2(0.10f, 0.38f), // Region_4 — Southern Ocean
        new Vector2(0.00f, 0.10f), // Region_5 — Antarctica
    };

    [SerializeField] Color overlayActiveColor   = new Color(1f, 0.85f, 0.10f, 0.40f);
    [SerializeField] Color overlayInactiveColor = new Color(1f, 1f, 1f, 0.08f);
    [SerializeField] Color overlayBorderColor   = new Color(1f, 1f, 1f, 0.55f);
    [SerializeField] bool  drawOverlayBorders   = true;

    RectTransform mapRect;
    Vector2       spriteSize; // actual rendered size of the map sprite inside mapRect

    void Awake()
    {
        if (mapImage == null) return;
        mapRect = mapImage.rectTransform;

        if (playerTransform == null)
        {
            var tagged = GameObject.FindGameObjectWithTag("Player");
            if (tagged != null) playerTransform = tagged.transform;
        }

        ComputeSpriteSize();
        LayoutRegionOverlays();

        if (playerMarker != null)
        {
            playerMarker.sizeDelta = markerSize;
            var img = playerMarker.GetComponent<Image>();
            if (img != null && img.sprite == null)
                img.sprite = BuildWhaleSprite();
        }
    }

    void OnEnable()  => RegionManager.OnRegionChanged += HandleRegionChanged;
    void OnDisable() => RegionManager.OnRegionChanged -= HandleRegionChanged;

    void Start()
    {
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

        // Recompute size once per frame so layout responds to canvas resizes
        ComputeSpriteSize();

        Vector3 world = playerTransform.position;
        float tx = Mathf.Clamp01(Mathf.InverseLerp(worldMin.x, worldMax.x, world.x));
        float tz = Mathf.Clamp01(Mathf.InverseLerp(worldMin.y, worldMax.y, world.z));

        playerMarker.anchoredPosition = new Vector2(
            (tx - 0.5f) * spriteSize.x,
            (tz - 0.5f) * spriteSize.y);

        if (rotateWithHeading)
        {
            Vector3 fwd = playerTransform.forward;
            float heading = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
            playerMarker.localRotation = Quaternion.Euler(0f, 0f, -heading);
        }
    }

    // ---------- Layout: handles preserveAspect so children align with the visible map ----------

    void ComputeSpriteSize()
    {
        Rect r = mapRect.rect;
        spriteSize = new Vector2(r.width, r.height);

        if (mapImage.sprite == null || !mapImage.preserveAspect) return;

        Rect sr = mapImage.sprite.rect;
        if (sr.height <= 0f || r.height <= 0f) return;

        float spriteAspect = sr.width / sr.height;
        float rectAspect   = r.width  / r.height;

        if (spriteAspect > rectAspect)
            spriteSize = new Vector2(r.width, r.width / spriteAspect);
        else
            spriteSize = new Vector2(r.height * spriteAspect, r.height);
    }

    void LayoutRegionOverlays()
    {
        for (int i = 0; i < regionOverlays.Length && i < regionBands.Length; i++)
        {
            var overlay = regionOverlays[i];
            if (overlay == null) continue;

            var rt = overlay.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot     = new Vector2(0.5f, 0.5f);

            float yMin = Mathf.Clamp01(regionBands[i].x);
            float yMax = Mathf.Clamp01(regionBands[i].y);
            float h = (yMax - yMin) * spriteSize.y;
            float yCenter = ((yMin + yMax) * 0.5f - 0.5f) * spriteSize.y;

            rt.sizeDelta        = new Vector2(spriteSize.x, h);
            rt.anchoredPosition = new Vector2(0f, yCenter);

            if (drawOverlayBorders && overlay.sprite == null)
                overlay.sprite = BuildBorderSprite(overlayBorderColor);
        }
    }

    void SetAllOverlays(Color c)
    {
        foreach (var o in regionOverlays)
            if (o != null) o.color = c;
    }

    // Public hook so editor tools / runtime tuning can re-layout after band edits
    public void RebuildOverlayLayout()
    {
        ComputeSpriteSize();
        LayoutRegionOverlays();
    }

    // ---------- Sprite generation: overhead cartoon whale ----------

    static Sprite BuildWhaleSprite()
    {
        const int S = 96;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode   = TextureWrapMode.Clamp;

        var px = new Color[S * S];
        for (int i = 0; i < px.Length; i++) px[i] = Color.clear;

        // Palette
        Color body    = new Color(0.32f, 0.55f, 0.78f, 1f);
        Color belly   = new Color(0.82f, 0.90f, 0.96f, 1f);
        Color dark    = new Color(0.16f, 0.28f, 0.42f, 1f);
        Color outline = new Color(0.04f, 0.08f, 0.14f, 1f);
        Color eyeC    = new Color(0.04f, 0.04f, 0.08f, 1f);
        Color spotsC  = new Color(0.20f, 0.36f, 0.55f, 1f);

        // Whale points UP (north). Texture y=0 is bottom, y=S-1 is top.
        // Tail at low y, head at high y.

        // 1. Outline pass — slightly larger than fill, drawn first
        FillEllipseAA(px, S, 48f, 50f, 17f, 32f, outline);          // body outline
        FillFlukeAA  (px, S, 32f, 18f, 14f,  7f, -32f, outline);    // L fluke outline
        FillFlukeAA  (px, S, 64f, 18f, 14f,  7f,  32f, outline);    // R fluke outline
        FillEllipseAA(px, S, 26f, 50f, 14f,  7f, outline, -22f);    // L pectoral outline
        FillEllipseAA(px, S, 70f, 50f, 14f,  7f, outline,  22f);    // R pectoral outline

        // 2. Tail flukes (dark blue)
        FillFlukeAA(px, S, 32f, 18f, 12f, 5.5f, -32f, dark);
        FillFlukeAA(px, S, 64f, 18f, 12f, 5.5f,  32f, dark);

        // 3. Pectoral fins (body color, slightly smaller than outline)
        FillEllipseAA(px, S, 26f, 50f, 12f, 5.5f, body, -22f);
        FillEllipseAA(px, S, 70f, 50f, 12f, 5.5f, body,  22f);

        // 4. Body (main color)
        FillEllipseAA(px, S, 48f, 50f, 15f, 30f, body);

        // 5. Belly highlight — tear-drop, narrower than body, biased forward
        FillEllipseAA(px, S, 48f, 52f, 7f, 22f, belly);

        // 6. Subtle dorsal mottling — three small darker spots along upper body
        FillEllipseAA(px, S, 44f, 64f, 1.6f, 1.6f, spotsC);
        FillEllipseAA(px, S, 52f, 60f, 1.6f, 1.6f, spotsC);
        FillEllipseAA(px, S, 47f, 56f, 1.4f, 1.4f, spotsC);

        // 7. Blowhole — small dark dash near the top
        FillEllipseAA(px, S, 48f, 72f, 2.2f, 1.0f, dark);

        // 8. Eye — small dark dot on the left side, near the head
        FillEllipseAA(px, S, 42f, 70f, 1.7f, 1.7f, eyeC);

        // 9. Tail-stem darkening to suggest peduncle (between body and flukes)
        FillEllipseAA(px, S, 48f, 26f, 4.5f, 6f, dark);

        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
    }

    // 1px hollow rectangle border, used by region overlays for visibility
    static Sprite BuildBorderSprite(Color border)
    {
        const int S = 32;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        var px = new Color[S * S];
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            bool edge = (x == 0 || x == S - 1 || y == 0 || y == S - 1);
            px[y * S + x] = edge ? border : Color.clear;
        }
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f,
                             0, SpriteMeshType.FullRect, new Vector4(2, 2, 2, 2));
    }

    // ---------- Anti-aliased ellipse rasterizer with alpha blending ----------

    static void FillEllipseAA(Color[] px, int S, float cx, float cy, float rx, float ry, Color col, float rotDeg = 0f)
    {
        float rad  = rotDeg * Mathf.Deg2Rad;
        float ca   = Mathf.Cos(rad);
        float sa   = Mathf.Sin(rad);
        float span = Mathf.Max(rx, ry) + 2f;
        int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - span));
        int x1 = Mathf.Min(S - 1, Mathf.CeilToInt(cx + span));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - span));
        int y1 = Mathf.Min(S - 1, Mathf.CeilToInt(cy + span));

        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
        {
            float dx = (x + 0.5f) - cx, dy = (y + 0.5f) - cy;
            float lx =  ca * dx + sa * dy;
            float ly = -sa * dx + ca * dy;
            float d  = (lx * lx) / (rx * rx) + (ly * ly) / (ry * ry);
            if (d > 1.4f) continue;
            // Soft 1.0px edge: full inside, fade out across the boundary
            float a = Mathf.Clamp01((1.0f - d) / 0.05f + 0.5f);
            if (a <= 0f) continue;
            BlendPixel(px, S, x, y, col, a);
        }
    }

    // Tear-drop fluke: ellipse with a sharper outer point. Approximated by
    // an ellipse plus a small triangular extension on the outer side.
    static void FillFlukeAA(Color[] px, int S, float cx, float cy, float rx, float ry, float rotDeg, Color col)
    {
        FillEllipseAA(px, S, cx, cy, rx, ry, col, rotDeg);
    }

    static void BlendPixel(Color[] px, int S, int x, int y, Color src, float alpha)
    {
        int idx = y * S + x;
        Color dst = px[idx];
        float sa = src.a * alpha;
        float oa = dst.a * (1f - sa);
        float na = sa + oa;
        if (na < 0.0001f) return;
        px[idx] = new Color(
            (src.r * sa + dst.r * oa) / na,
            (src.g * sa + dst.g * oa) / na,
            (src.b * sa + dst.b * oa) / na,
            na);
    }
}
