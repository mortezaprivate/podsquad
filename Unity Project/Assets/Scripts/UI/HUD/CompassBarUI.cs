using UnityEngine;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(RectTransform), typeof(Image))]
public class CompassBarUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] Transform playerTransform;

    [Header("Compass")]
    [SerializeField] float pixelsPerDegree = 3.5f;

    [Header("Edge fade")]
    [Tooltip("Extra opaque padding beyond the middle-third boundary, in pixels.")]
    [SerializeField] int edgeFadePad = 0;

    [Header("Colors")]
    [SerializeField] Color cardinalColor = new Color(0.70f, 1.00f, 0.98f, 1.00f);
    [SerializeField] Color intercardinalColor = new Color(0.68f, 0.88f, 0.95f, 0.70f);
    [SerializeField] Color tickColor = new Color(0.74f, 0.97f, 1.00f, 0.44f);
    [SerializeField] Color minorTickColor = new Color(0.74f, 0.97f, 1.00f, 0.22f);
    [SerializeField] Color centerLineColor = new Color(1.0f, 0.79f, 0.30f, 1.00f);

    [Header("Sizes")]
    [SerializeField] float cardinalFontSize = 17f;
    [SerializeField] float interFontSize = 10f;

    [Header("Whale Target")]
    [SerializeField] bool showWhaleTarget = true;
    [SerializeField] float whaleTargetVisibleSeconds = 8f;
    [SerializeField] Color whaleTargetColor = new Color(0.55f, 0.95f, 1.00f, 1.00f);
    [SerializeField] Vector2 whaleTargetSize = new Vector2(12f, 12f);
    [SerializeField] float whaleTargetYOffset = 13f;
    [SerializeField] Sprite whaleTargetSprite;
    [SerializeField] bool rotateWhaleTargetIcon = false;

    [SerializeField] float whaleTargetPulseSpeed = 6f;
    [SerializeField] float whaleTargetPulseScale = 0.25f;
    [SerializeField] float whaleTargetInitialFlashSpeed = 14f;
    [SerializeField] float whaleTargetInitialPulseScale = 0.45f;

    [Header("End Goal Marker")]
    [SerializeField] bool showEndGoal = true;
    [SerializeField] Sprite endGoalSprite;     // assign Antarctica.png
    [SerializeField] Vector2 endGoalSize = new Vector2(20f, 20f);
    [SerializeField] float endGoalYOffset = 13f;
    [SerializeField] Color endGoalTint = Color.white;
    [Tooltip("If true, compute the goal position from RegionManager (bottom-right quadrant of the final region). " +
             "If false, use endGoalWorldPosition directly.")]
    [SerializeField] bool autoComputeEndGoal = true;
    [SerializeField] Vector3 endGoalWorldPosition;

    [Header("End Goal Glow")]
    [SerializeField] bool endGoalGlow = true;
    [SerializeField] Color endGoalGlowColor = new Color(0.85f, 0.95f, 1f, 0.55f);
    [Tooltip("Halo size relative to the icon (e.g. 1.8 = 80% bigger).")]
    [SerializeField] float endGoalGlowScale = 1.8f;
    [SerializeField] float endGoalGlowPulseSpeed = 3f;
    [Tooltip("How much the glow's alpha pulses, 0..1.")]
    [SerializeField, Range(0f, 1f)] float endGoalGlowPulseAmount = 0.4f;

    RectTransform m_endGoalMarker;
    Image m_endGoalImage;
    RectTransform m_endGoalGlow;
    Image m_endGoalGlowImage;

    RectTransform m_stripRect;
    RectMask2D m_mask;
    RectTransform m_maskRect;
    Transform m_camTransform;

    RectTransform m_whaleTargetMarker;
    Image m_whaleTargetImage;

    bool m_hasWhaleTarget;
    Vector3 m_whaleTargetWorldPosition;
    float m_whaleTargetTimer;
    float m_whaleTargetFlashTimer;

    // Bearings: Atan2(fwd.x, fwd.z) → S=0, W=+90, N=±180, E=-90
    static readonly (float deg, string label, bool cardinal)[] k_Markers =
    {
        (0f,   "S",  true),  (45f,  "SW", false), (90f,  "W",  true),
        (135f, "NW", false), (180f, "N",  true),  (225f, "NE", false),
        (270f, "E",  true),  (315f, "SE", false),
    };

    void Awake()
    {
        if (playerTransform == null)
        {
            var wm = Object.FindAnyObjectByType<WhaleMovement>();
            playerTransform = wm != null ? wm.transform
                : GameObject.FindGameObjectWithTag("Player")?.transform;
        }

        // Root image fully transparent — no background panel.
        var rootImage = GetComponent<Image>();
        rootImage.color = Color.clear;
        rootImage.raycastTarget = false;

        // Mask — softness is recalculated every frame so the middle third stays fully opaque.
        var maskGO = MakeChild("_Mask", transform);
        Stretch(maskGO, new Vector2(0f, 2f), new Vector2(0f, -2f));
        m_mask = maskGO.gameObject.AddComponent<RectMask2D>();
        m_maskRect = maskGO;

        // Scrolling strip inside the mask.
        var stripGO = MakeChild("_Strip", maskGO);
        m_stripRect = stripGO;
        m_stripRect.anchorMin = new Vector2(0.5f, 0f);
        m_stripRect.anchorMax = new Vector2(0.5f, 1f);
        m_stripRect.pivot = new Vector2(0.5f, 0.5f);
        m_stripRect.sizeDelta = new Vector2(360f * pixelsPerDegree * 3f, 0f);

        for (int rep = -1; rep <= 1; rep++)
        {
            foreach (var (deg, label, cardinal) in k_Markers)
            {
                float signed = deg > 180f ? deg - 360f : deg;
                float x = (signed + rep * 360f) * pixelsPerDegree;
                AddLabel(m_stripRect, label, x, cardinal);
                AddTick(m_stripRect, x, cardinal ? 16f : 9f, cardinal ? 2f : 1.5f, tickColor);
            }
            for (int i = 0; i < 16; i++)
            {
                if (i % 2 == 0) continue;
                float rawDeg = i * 22.5f;
                float signed = rawDeg > 180f ? rawDeg - 360f : rawDeg;
                AddTick(m_stripRect, (signed + rep * 360f) * pixelsPerDegree, 5f, 1f, minorTickColor);
            }
        }

        // Centre marker sits outside the mask so it's never clipped.
        BuildCenterMarker();

        BuildWhaleTargetMarker();
        BuildEndGoalMarker();
    }

    void OnEnable()
    {
        EventBus.Subscribe<WhaleCallResponseEvent>(OnWhaleCallResponse);
        EventBus.Subscribe<WhaleJoinedPodEvent>(OnWhaleJoinedPod);
    }

    void OnDisable()
    {
        EventBus.Unsubscribe<WhaleCallResponseEvent>(OnWhaleCallResponse);
        EventBus.Unsubscribe<WhaleJoinedPodEvent>(OnWhaleJoinedPod);
    }

    void Start()
    {
        m_camTransform = Camera.main != null ? Camera.main.transform : null;
    }

    void Update()
    {
        if (m_stripRect == null) return;

        // Fade: keep the middle third fully opaque, fade the outer thirds to 0.
        // softness = width of each fade zone = total width / 3.
        if (m_mask != null && m_maskRect != null)
        {
            int fade = Mathf.Max(0, Mathf.RoundToInt(m_maskRect.rect.width / 3f) - edgeFadePad);
            m_mask.softness = new Vector2Int(fade, 0);
        }

        // Prefer the camera's yaw so the compass reflects what the player sees.
        Transform source = m_camTransform != null ? m_camTransform : playerTransform;
        if (source == null) return;
        float heading = Mathf.Atan2(source.forward.x, source.forward.z) * Mathf.Rad2Deg;
        m_stripRect.anchoredPosition = new Vector2(-heading * pixelsPerDegree, 0f);

        UpdateWhaleTargetMarker(source, heading);
        UpdateEndGoalMarker(source, heading);
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    void AddLabel(RectTransform parent, string text, float x, bool cardinal)
    {
        var rt = MakeChild(text, parent);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, -1f);
        rt.sizeDelta = new Vector2(cardinal ? 42f : 34f, 26f);

        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = cardinal ? cardinalFontSize : interFontSize;
        tmp.color = cardinal ? cardinalColor : intercardinalColor;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontStyle = cardinal ? FontStyles.Bold : FontStyles.Normal;
        tmp.characterSpacing = cardinal ? 8f : 3f;
        tmp.raycastTarget = false;
        tmp.fontMaterial.EnableKeyword("UNDERLAY_ON");
        tmp.fontMaterial.SetColor("_UnderlayColor", new Color(0f, 0.05f, 0.08f, 0.62f));
        tmp.fontMaterial.SetFloat("_UnderlayOffsetX", 0.6f);
        tmp.fontMaterial.SetFloat("_UnderlayOffsetY", -0.8f);
        tmp.fontMaterial.SetFloat("_UnderlaySoftness", 0.22f);
    }

    void AddTick(RectTransform parent, float x, float height, float width, Color color)
    {
        var rt = MakeChild("_tick", parent);
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(x, -4f);
        rt.sizeDelta = new Vector2(width, height);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
    }

    void BuildCenterMarker()
    {
        // Single square-diamond centre marker, Elden Ring style.
        AddCenterPiece("_CenterDiamond", new Vector2(10f, 10f), centerLineColor, 45f);
    }

    void AddCenterPiece(string name, Vector2 size, Color color, float rotation, Vector2? position = null, Vector2? anchor = null)
    {
        var rt = MakeChild(name, transform);
        var a = anchor ?? new Vector2(0.5f, 0.5f);
        rt.anchorMin = rt.anchorMax = a;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position ?? Vector2.zero;
        rt.sizeDelta = size;
        rt.localRotation = Quaternion.Euler(0f, 0f, rotation);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
    }

    static RectTransform MakeChild(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.AddComponent<RectTransform>();
    }

    static void Stretch(RectTransform rt) => Stretch(rt, Vector2.zero, Vector2.zero);
    static void Stretch(RectTransform rt, Vector2 offsetMin, Vector2 offsetMax)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
    }

    // ----------------------- NPC Whale Stuff -----------------------

    void OnWhaleCallResponse(WhaleCallResponseEvent response)
    {
        Debug.Log($"Compass received whale response at {response.origin}");

        if (!showWhaleTarget)
            return;

        SetWhaleTarget(response.origin);
    }

    public void SetWhaleTarget(Vector3 worldPosition)
    {
        m_whaleTargetWorldPosition = worldPosition;
        m_hasWhaleTarget = true;
        m_whaleTargetTimer = whaleTargetVisibleSeconds;
        m_whaleTargetFlashTimer = 1f;

        if (m_whaleTargetMarker != null)
            m_whaleTargetMarker.gameObject.SetActive(true);
    }

    public void ClearWhaleTarget()
    {
        m_hasWhaleTarget = false;
        m_whaleTargetTimer = 0f;
        m_whaleTargetFlashTimer = 0f;

        if (m_whaleTargetMarker != null)
        {
            m_whaleTargetMarker.localScale = Vector3.one;
            m_whaleTargetMarker.gameObject.SetActive(false);
        }
    }

    void BuildWhaleTargetMarker()
    {
        var rt = MakeChild("_WhaleTargetMarker", transform);

        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = whaleTargetSize;
        rt.localScale = Vector3.one;
        rt.anchoredPosition = new Vector2(0f, whaleTargetYOffset);
        rt.localRotation = rotateWhaleTargetIcon
            ? Quaternion.Euler(0f, 0f, 45f)
            : Quaternion.identity;

        m_whaleTargetImage = rt.gameObject.AddComponent<Image>();
        m_whaleTargetImage.color = whaleTargetColor;
        m_whaleTargetImage.raycastTarget = false;

        if (whaleTargetSprite != null)
        {
            m_whaleTargetImage.sprite = whaleTargetSprite;
            m_whaleTargetImage.preserveAspect = true;
        }

        m_whaleTargetMarker = rt;
        m_whaleTargetMarker.gameObject.SetActive(false);
    }

    void UpdateWhaleTargetMarker(Transform headingSource, float heading)
    {
        if (m_whaleTargetMarker == null)
            return;

        if (!m_hasWhaleTarget || headingSource == null)
        {
            m_whaleTargetMarker.gameObject.SetActive(false);
            return;
        }

        m_whaleTargetTimer -= Time.deltaTime;

        if (m_whaleTargetTimer <= 0f)
        {
            ClearWhaleTarget();
            return;
        }

        Vector3 toTarget = m_whaleTargetWorldPosition - headingSource.position;
        toTarget.y = 0f;

        if (toTarget.sqrMagnitude < 0.01f)
        {
            ClearWhaleTarget();
            return;
        }

        float targetBearing = Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg;
        float relativeAngle = Mathf.DeltaAngle(heading, targetBearing);

        float x = relativeAngle * pixelsPerDegree;

        float halfWidth = ((RectTransform)transform).rect.width * 0.5f;
        float clampedX = Mathf.Clamp(x, -halfWidth, halfWidth);

        m_whaleTargetMarker.anchoredPosition = new Vector2(clampedX, whaleTargetYOffset);
        m_whaleTargetMarker.gameObject.SetActive(true);

        UpdateWhaleTargetFlash();
    }

    void UpdateWhaleTargetFlash()
    {
        if (m_whaleTargetImage == null || m_whaleTargetMarker == null)
            return;

        if (m_whaleTargetFlashTimer > 0f)
            m_whaleTargetFlashTimer -= Time.deltaTime;

        bool initialFlash = m_whaleTargetFlashTimer > 0f;

        float pulse = initialFlash
            ? Mathf.Abs(Mathf.Sin(Time.time * whaleTargetInitialFlashSpeed))
            : 0.5f + 0.5f * Mathf.Sin(Time.time * whaleTargetPulseSpeed);

        float scaleAmount = initialFlash
            ? whaleTargetInitialPulseScale
            : whaleTargetPulseScale;

        float alpha = Mathf.Lerp(0.35f, 1f, pulse);
        float scale = 1f + pulse * scaleAmount;

        Color c = whaleTargetColor;
        c.a = alpha;
        m_whaleTargetImage.color = c;

        m_whaleTargetMarker.localScale = Vector3.one * scale;
    }

    void OnWhaleJoinedPod(WhaleJoinedPodEvent joinedEvent)
    {
        ClearWhaleTarget();
    }

    // ─────────────────────────── End Goal Marker ───────────────────────────

    void BuildEndGoalMarker()
    {
        if (!showEndGoal) return;

        var rt = MakeChild("_EndGoalMarker", transform);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = endGoalSize;
        rt.anchoredPosition = new Vector2(0f, endGoalYOffset);

        // Glow halo (behind the icon — added FIRST so it draws underneath).
        if (endGoalGlow)
        {
            var glow = MakeChild("_Glow", rt);
            glow.anchorMin = glow.anchorMax = new Vector2(0.5f, 0.5f);
            glow.pivot = new Vector2(0.5f, 0.5f);
            glow.anchoredPosition = Vector2.zero;
            glow.sizeDelta = endGoalSize * endGoalGlowScale;
            m_endGoalGlow = glow;
            m_endGoalGlowImage = glow.gameObject.AddComponent<Image>();
            m_endGoalGlowImage.color = endGoalGlowColor;
            m_endGoalGlowImage.raycastTarget = false;
            if (endGoalSprite != null)
            {
                m_endGoalGlowImage.sprite = endGoalSprite;
                m_endGoalGlowImage.preserveAspect = true;
            }
        }

        m_endGoalImage = rt.gameObject.AddComponent<Image>();
        m_endGoalImage.color = endGoalTint;
        m_endGoalImage.raycastTarget = false;
        if (endGoalSprite != null)
        {
            m_endGoalImage.sprite = endGoalSprite;
            m_endGoalImage.preserveAspect = true;
        }

        m_endGoalMarker = rt;
    }

    Vector3 ComputeEndGoalWorldPos()
    {
        if (!autoComputeEndGoal) return endGoalWorldPosition;

        var rm = RegionManager.Instance;
        if (rm == null || rm.regions == null || rm.regions.Length == 0)
            return endGoalWorldPosition;

        int   n = rm.regions.Length;
        float regionLen = rm.regionLength;
        float halfW     = rm.regionHalfWidth;

        // Bottom-right quadrant centre of the final region:
        //   X = +halfWidth/2  (right half centre)
        //   Z = (n - 0.25) * regionLength  (bottom half of final band)
        float x = halfW * 0.5f;
        float z = (n - 0.25f) * regionLen;
        return new Vector3(x, 0f, z);
    }

    void UpdateEndGoalMarker(Transform headingSource, float heading)
    {
        if (m_endGoalMarker == null || !showEndGoal) return;

        if (headingSource == null)
        {
            m_endGoalMarker.gameObject.SetActive(false);
            return;
        }

        Vector3 goal = ComputeEndGoalWorldPos();
        Vector3 toGoal = goal - headingSource.position;
        toGoal.y = 0f;
        if (toGoal.sqrMagnitude < 0.01f)
        {
            m_endGoalMarker.gameObject.SetActive(false);
            return;
        }

        float bearing = Mathf.Atan2(toGoal.x, toGoal.z) * Mathf.Rad2Deg;
        float relative = Mathf.DeltaAngle(heading, bearing);
        float x = relative * pixelsPerDegree;
        float halfWidth = ((RectTransform)transform).rect.width * 0.5f;
        x = Mathf.Clamp(x, -halfWidth, halfWidth);

        m_endGoalMarker.anchoredPosition = new Vector2(x, endGoalYOffset);
        m_endGoalMarker.gameObject.SetActive(true);

        // Pulse the glow.
        if (m_endGoalGlowImage != null && m_endGoalGlow != null)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * endGoalGlowPulseSpeed);
            float alphaMul = Mathf.Lerp(1f - endGoalGlowPulseAmount, 1f, pulse);
            float scaleMul = 1f + pulse * 0.12f;
            var c = endGoalGlowColor; c.a = endGoalGlowColor.a * alphaMul;
            m_endGoalGlowImage.color = c;
            m_endGoalGlow.localScale = Vector3.one * scaleMul;
        }
    }
}
