using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Builds the top compass strip, including whale-call target arrows and the final goal marker.
[RequireComponent(typeof(RectTransform), typeof(Image))]
public class CompassBarUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] Transform playerTransform;

    [Header("Compass")]
    [SerializeField] float pixelsPerDegree = 3.5f;

    [Header("Screen Centering")]
    [SerializeField] bool centerHeadingOnScreen = true;
    [SerializeField] float screenSidePadding = 20f;

    [Header("Minimap Clearance")]
    [SerializeField] bool keepLeftOfMinimap = false;
    [SerializeField] float minimapClearance = 28f;
    [SerializeField] float leftPadding = 20f;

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
    [SerializeField] float whaleTargetVisibleSeconds = 20f;
    [SerializeField] Color whaleTargetColor = new Color(0.55f, 0.95f, 1.00f, 1.00f);
    [SerializeField] Vector2 whaleTargetSize = new Vector2(12f, 12f);
    [SerializeField] float whaleTargetYOffset = 13f;
    [SerializeField] Sprite whaleTargetSprite;
    [SerializeField] bool rotateWhaleTargetIcon = false;

    [SerializeField] float whaleTargetPulseSpeed = 6f;
    [SerializeField] float whaleTargetPulseScale = 0.25f;
    [SerializeField] float whaleTargetInitialFlashSpeed = 14f;
    [SerializeField] float whaleTargetInitialPulseScale = 0.45f;

    [Header("Whale Target Guide")]
    [SerializeField] bool showWhaleTargetGuideArrows = true;
    [SerializeField] float whaleTargetGuideCenteredDegrees = 5f;
    [SerializeField] float whaleTargetGuideYOffset = -34f;
    [SerializeField] float whaleTargetGuideSideOffset = 48f;
    [SerializeField] float whaleTargetGuidePulseSpeed = 5f;
    [SerializeField] float whaleTargetGuidePulseScale = 0.12f;
    [SerializeField] float whaleTargetGuideNudge = 10f;
    [SerializeField] float whaleTargetGuideFontSize = 34f;
    [SerializeField] Color whaleTargetGuideColor = new Color(0.55f, 0.95f, 1f, 0.92f);

    [Header("End Goal Marker")]
    [SerializeField] bool showEndGoal = true;
    [SerializeField] Sprite endGoalSprite;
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
    RectTransform m_selfRect;
    RectTransform m_minimapRect;
    Transform m_camTransform;

    RectTransform m_whaleTargetMarker;
    Image m_whaleTargetImage;
    RectTransform m_whaleTargetGuide;
    RectTransform[] m_whaleTargetGuideArrows;
    TextMeshProUGUI[] m_whaleTargetGuideArrowLabels;

    bool m_hasWhaleTarget;
    bool m_whaleTargetGuideSuppressed;
    Vector3 m_whaleTargetWorldPosition;
    float m_whaleTargetTimer;
    float m_whaleTargetFlashTimer;

    static readonly (float deg, string label, bool cardinal)[] k_Markers =
    {
        (0f,   "S",  true),  (45f,  "SW", false), (90f,  "W",  true),
        (135f, "NW", false), (180f, "N",  true),  (225f, "NE", false),
        (270f, "E",  true),  (315f, "SE", false),
    };

    void Awake()
    {
        m_selfRect = GetComponent<RectTransform>();
        ApplyCompassLayout();

        if (playerTransform == null)
        {
            // Prefer the whale movement component, then fall back to the Player tag.
            var wm = UnityEngine.Object.FindAnyObjectByType<WhaleMovement>();
            playerTransform = wm != null ? wm.transform
                : GameObject.FindGameObjectWithTag("Player")?.transform;
        }

        var rootImage = GetComponent<Image>();
        rootImage.color = Color.clear;
        rootImage.raycastTarget = false;

        var maskGO = MakeChild("_Mask", transform);
        Stretch(maskGO, new Vector2(0f, 2f), new Vector2(0f, -2f));
        // RectMask2D clips the long repeated compass strip to the visible bar area.
        m_mask = maskGO.gameObject.AddComponent<RectMask2D>();
        m_maskRect = maskGO;

        var stripGO = MakeChild("_Strip", maskGO);
        m_stripRect = stripGO;
        m_stripRect.anchorMin = new Vector2(0.5f, 0f);
        m_stripRect.anchorMax = new Vector2(0.5f, 1f);
        m_stripRect.pivot = new Vector2(0.5f, 0.5f);
        m_stripRect.sizeDelta = new Vector2(360f * pixelsPerDegree * 3f, 0f);

        for (int rep = -1; rep <= 1; rep++)
        {
            // Repeat the compass labels left and right so wrapping around 0/360 degrees is seamless.
            foreach (var (deg, label, cardinal) in k_Markers)
            {
                float signed = deg > 180f ? deg - 360f : deg;
                float x = (signed + rep * 360f) * pixelsPerDegree;
                AddLabel(m_stripRect, label, x, cardinal);
                AddTick(m_stripRect, x, cardinal ? 16f : 9f, cardinal ? 2f : 1.5f, tickColor);
            }

            for (int i = 0; i < 16; i++)
            {
                if (i % 2 == 0)
                    continue;

                float rawDeg = i * 22.5f;
                float signed = rawDeg > 180f ? rawDeg - 360f : rawDeg;
                AddTick(m_stripRect, (signed + rep * 360f) * pixelsPerDegree, 5f, 1f, minorTickColor);
            }
        }

        BuildCenterMarker();
        BuildWhaleTargetMarker();
        BuildWhaleTargetGuide();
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
        if (m_stripRect == null)
            return;

        // Layout can depend on minimap size, so update it each frame.
        ApplyCompassLayout();

        if (m_mask != null && m_maskRect != null)
        {
            int fade = Mathf.Max(0, Mathf.RoundToInt(m_maskRect.rect.width / 3f) - edgeFadePad);
            m_mask.softness = new Vector2Int(fade, 0);
        }

        Transform source = GetHeadingSource();
        if (source == null)
            return;

        float heading = Mathf.Atan2(source.forward.x, source.forward.z) * Mathf.Rad2Deg;
        // Moving the strip opposite the heading keeps the current heading centered.
        m_stripRect.anchoredPosition = new Vector2(-heading * pixelsPerDegree, 0f);

        UpdateWhaleTargetMarker(source, heading);
        UpdateEndGoalMarker(source, heading);
    }

    void ApplyCompassLayout()
    {
        if (centerHeadingOnScreen)
        {
            CenterCompassOnScreen();
            return;
        }

        ApplyMinimapClearance();
    }

    void CenterCompassOnScreen()
    {
        if (m_selfRect == null)
            m_selfRect = GetComponent<RectTransform>();

        if (m_selfRect == null)
            return;

        Vector2 anchoredPosition = m_selfRect.anchoredPosition;
        Vector2 sizeDelta = m_selfRect.sizeDelta;

        m_selfRect.anchorMin = new Vector2(0f, 1f);
        m_selfRect.anchorMax = new Vector2(1f, 1f);
        m_selfRect.pivot = new Vector2(0.5f, 1f);

        // Stretch across the top, leaving a little side padding.
        anchoredPosition.x = 0f;
        sizeDelta.x = -Mathf.Max(0f, screenSidePadding) * 2f;

        m_selfRect.anchoredPosition = anchoredPosition;
        m_selfRect.sizeDelta = sizeDelta;
    }

    void ApplyMinimapClearance()
    {
        if (!keepLeftOfMinimap)
            return;

        if (m_selfRect == null)
            m_selfRect = GetComponent<RectTransform>();

        if (m_minimapRect == null)
        {
            var minimap = UnityEngine.Object.FindAnyObjectByType<MinimapUI>();
            if (minimap != null)
                m_minimapRect = minimap.GetComponent<RectTransform>();
        }

        if (m_selfRect == null || m_minimapRect == null || m_selfRect.parent != m_minimapRect.parent)
            return;

        var parentRect = m_selfRect.parent as RectTransform;
        if (parentRect == null)
            return;

        Vector3[] corners = new Vector3[4];
        m_minimapRect.GetWorldCorners(corners);
        Vector2 minimapTopLeft = parentRect.InverseTransformPoint(corners[1]);
        float parentRight = parentRect.rect.width * (1f - parentRect.pivot.x);
        float rightClearance = parentRight - minimapTopLeft.x + minimapClearance;
        Vector2 offsetMin = m_selfRect.offsetMin;
        Vector2 offsetMax = m_selfRect.offsetMax;

        offsetMin.x = leftPadding;
        offsetMax.x = -rightClearance;

        m_selfRect.offsetMin = offsetMin;
        m_selfRect.offsetMax = offsetMax;
    }

    public bool HasWhaleTargetNearHeading(float centeredDegrees)
    {
        if (!m_hasWhaleTarget)
            return false;

        // Used by the tutorial to know when the player has aimed near the whale response.
        return TryGetWhaleTargetRelativeAngle(out float relativeAngle)
            && Mathf.Abs(relativeAngle) <= centeredDegrees;
    }

    void AddLabel(RectTransform parent, string text, float x, bool cardinal)
    {
        // Cardinal labels are bigger/bolder than intercardinal labels.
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
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
    }

    void OnWhaleCallResponse(WhaleCallResponseEvent response)
    {
        if (!showWhaleTarget || response.suppressCompassMarker)
            return;

        // A whale-call response becomes a temporary compass target.
        SetWhaleTarget(response.origin);
    }

    public void SetWhaleTarget(Vector3 worldPosition)
    {
        // Store the target in world space, then calculate its relative angle each frame.
        m_whaleTargetWorldPosition = worldPosition;
        m_hasWhaleTarget = true;
        m_whaleTargetGuideSuppressed = false;
        m_whaleTargetTimer = whaleTargetVisibleSeconds;
        m_whaleTargetFlashTimer = 1f;

        if (m_whaleTargetMarker != null)
            m_whaleTargetMarker.gameObject.SetActive(true);
        if (m_whaleTargetGuide != null)
            m_whaleTargetGuide.gameObject.SetActive(true);
    }

    public void ClearWhaleTarget()
    {
        m_hasWhaleTarget = false;
        m_whaleTargetGuideSuppressed = false;
        m_whaleTargetTimer = 0f;
        m_whaleTargetFlashTimer = 0f;

        if (m_whaleTargetMarker != null)
        {
            m_whaleTargetMarker.localScale = Vector3.one;
            m_whaleTargetMarker.gameObject.SetActive(false);
        }

        UpdateWhaleTargetGuide(false, 0f);
    }

    public void SuppressWhaleTargetGuide()
    {
        m_whaleTargetGuideSuppressed = true;
        UpdateWhaleTargetGuide(false, 0f);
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

    void BuildWhaleTargetGuide()
    {
        var rt = MakeChild("_WhaleTargetGuide", transform);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(132f, 46f);
        rt.anchoredPosition = new Vector2(whaleTargetGuideSideOffset, whaleTargetGuideYOffset);

        m_whaleTargetGuideArrows = new RectTransform[3];
        m_whaleTargetGuideArrowLabels = new TextMeshProUGUI[3];

        for (int i = 0; i < m_whaleTargetGuideArrows.Length; i++)
        {
            var arrow = MakeChild("_Arrow", rt);
            arrow.anchorMin = arrow.anchorMax = new Vector2(0.5f, 0.5f);
            arrow.pivot = new Vector2(0.5f, 0.5f);
            arrow.anchoredPosition = new Vector2(i * 28f - 28f, 0f);
            arrow.sizeDelta = new Vector2(30f, 42f);

            var tmp = arrow.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = ">";
            tmp.fontSize = whaleTargetGuideFontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = whaleTargetGuideColor;
            tmp.raycastTarget = false;
            tmp.characterSpacing = 0f;
            tmp.fontMaterial.EnableKeyword("UNDERLAY_ON");
            tmp.fontMaterial.SetColor("_UnderlayColor", new Color(0f, 0.04f, 0.08f, 0.7f));
            tmp.fontMaterial.SetFloat("_UnderlayOffsetX", 0.8f);
            tmp.fontMaterial.SetFloat("_UnderlayOffsetY", -0.8f);
            tmp.fontMaterial.SetFloat("_UnderlaySoftness", 0.3f);

            m_whaleTargetGuideArrows[i] = arrow;
            m_whaleTargetGuideArrowLabels[i] = tmp;
        }

        m_whaleTargetGuide = rt;
        m_whaleTargetGuide.gameObject.SetActive(false);
    }

    void UpdateWhaleTargetMarker(Transform headingSource, float heading)
    {
        if (m_whaleTargetMarker == null)
            return;

        if (!m_hasWhaleTarget || headingSource == null)
        {
            m_whaleTargetMarker.gameObject.SetActive(false);
            UpdateWhaleTargetGuide(false, 0f);
            return;
        }

        m_whaleTargetTimer -= Time.deltaTime;

        if (m_whaleTargetTimer <= 0f)
        {
            ClearWhaleTarget();
            return;
        }

        if (!TryGetWhaleTargetRelativeAngle(headingSource, heading, out float relativeAngle))
        {
            ClearWhaleTarget();
            return;
        }

        float x = relativeAngle * pixelsPerDegree;
        float halfWidth = ((RectTransform)transform).rect.width * 0.5f;
        // Clamp so the marker sticks to the compass edge instead of disappearing off-screen.
        float clampedX = Mathf.Clamp(x, -halfWidth, halfWidth);

        m_whaleTargetMarker.anchoredPosition = new Vector2(clampedX, whaleTargetYOffset);
        m_whaleTargetMarker.gameObject.SetActive(true);

        UpdateWhaleTargetFlash();
        UpdateWhaleTargetGuide(true, relativeAngle);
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

        float scaleAmount = initialFlash ? whaleTargetInitialPulseScale : whaleTargetPulseScale;
        float alpha = Mathf.Lerp(0.35f, 1f, pulse);
        float scale = 1f + pulse * scaleAmount;

        Color c = whaleTargetColor;
        c.a = alpha;
        m_whaleTargetImage.color = c;
        m_whaleTargetMarker.localScale = Vector3.one * scale;
    }

    void UpdateWhaleTargetGuide(bool visible, float relativeAngle)
    {
        if (m_whaleTargetGuide == null)
            return;

        // Hide the arrows when the target is already close enough to the centre.
        bool shouldShow = visible
            && showWhaleTargetGuideArrows
            && !m_whaleTargetGuideSuppressed
            && Mathf.Abs(relativeAngle) > whaleTargetGuideCenteredDegrees;

        m_whaleTargetGuide.gameObject.SetActive(shouldShow);
        if (!shouldShow)
            return;

        float direction = Mathf.Sign(relativeAngle);
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * whaleTargetGuidePulseSpeed);
        float scale = 1f + pulse * whaleTargetGuidePulseScale;
        float nudge = pulse * whaleTargetGuideNudge;

        m_whaleTargetGuide.anchoredPosition = new Vector2(
            direction * (whaleTargetGuideSideOffset + nudge),
            whaleTargetGuideYOffset
        );
        m_whaleTargetGuide.localScale = Vector3.one * scale;

        for (int i = 0; i < m_whaleTargetGuideArrowLabels.Length; i++)
        {
            if (m_whaleTargetGuideArrowLabels[i] == null)
                continue;

            float stagger = Mathf.Repeat(pulse + i * 0.18f, 1f);
            Color c = whaleTargetGuideColor;
            c.a = Mathf.Lerp(0.28f, whaleTargetGuideColor.a, stagger);
            m_whaleTargetGuideArrowLabels[i].text = direction < 0f ? "<" : ">";
            m_whaleTargetGuideArrowLabels[i].color = c;
        }
    }

    bool TryGetWhaleTargetRelativeAngle(out float relativeAngle)
    {
        Transform source = GetHeadingSource();
        if (source == null)
        {
            relativeAngle = 0f;
            return false;
        }

        float heading = Mathf.Atan2(source.forward.x, source.forward.z) * Mathf.Rad2Deg;
        return TryGetWhaleTargetRelativeAngle(source, heading, out relativeAngle);
    }

    bool TryGetWhaleTargetRelativeAngle(Transform headingSource, float heading, out float relativeAngle)
    {
        relativeAngle = 0f;
        if (headingSource == null)
            return false;

        Vector3 toTarget = m_whaleTargetWorldPosition - headingSource.position;
        toTarget.y = 0f;
        if (toTarget.sqrMagnitude < 0.01f)
            return false;

        float targetBearing = Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg;
        // DeltaAngle gives the shortest signed angle: negative left, positive right.
        relativeAngle = Mathf.DeltaAngle(heading, targetBearing);
        return true;
    }

    Transform GetHeadingSource()
    {
        if (m_camTransform == null && Camera.main != null)
            m_camTransform = Camera.main.transform;

        return m_camTransform != null ? m_camTransform : playerTransform;
    }

    void OnWhaleJoinedPod(WhaleJoinedPodEvent joinedEvent)
    {
        ClearWhaleTarget();
    }

    void BuildEndGoalMarker()
    {
        if (!showEndGoal)
            return;

        var rt = MakeChild("_EndGoalMarker", transform);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = endGoalSize;
        rt.anchoredPosition = new Vector2(0f, endGoalYOffset);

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
        if (!autoComputeEndGoal)
            return endGoalWorldPosition;

        var rm = RegionManager.Instance;
        if (rm == null || rm.regions == null || rm.regions.Length == 0)
            return endGoalWorldPosition;

        int n = rm.regions.Length;
        float regionLen = rm.regionLength;
        float halfW = rm.regionHalfWidth;
        // Put the goal toward the bottom-right of the final region.
        float x = halfW * 0.5f;
        float z = (n - 0.25f) * regionLen;
        return new Vector3(x, 0f, z);
    }

    void UpdateEndGoalMarker(Transform headingSource, float heading)
    {
        if (m_endGoalMarker == null || !showEndGoal)
            return;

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
        // Keep the final goal marker pinned inside the compass strip.
        x = Mathf.Clamp(x, -halfWidth, halfWidth);

        m_endGoalMarker.anchoredPosition = new Vector2(x, endGoalYOffset);
        m_endGoalMarker.gameObject.SetActive(true);

        if (m_endGoalGlowImage != null && m_endGoalGlow != null)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * endGoalGlowPulseSpeed);
            float alphaMul = Mathf.Lerp(1f - endGoalGlowPulseAmount, 1f, pulse);
            float scaleMul = 1f + pulse * 0.12f;
            var c = endGoalGlowColor;
            c.a = endGoalGlowColor.a * alphaMul;
            m_endGoalGlowImage.color = c;
            m_endGoalGlow.localScale = Vector3.one * scaleMul;
        }
    }
}
