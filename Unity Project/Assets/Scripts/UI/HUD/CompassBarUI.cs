using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform), typeof(Image))]
/* Displays a scrolling compass bar with whale targets, navigation markers, and goal indicators. */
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

    /* Defines the compass direction labels and their associated angles. */
    static readonly (float deg, string label, bool cardinal)[] k_Markers =
    {
    (0f,   "S",  true),  (45f,  "SW", false), (90f,  "W",  true),
    (135f, "NW", false), (180f, "N",  true),  (225f, "NE", false),
    (270f, "E",  true),  (315f, "SE", false),
};

    /* Builds the compass UI and initializes markers, labels, and references. */
    void Awake()
    {
        m_selfRect = GetComponent<RectTransform>();

        ApplyCompassLayout();

        // Attempt to automatically locate the player whale.
        if (playerTransform == null)
        {
            var wm = UnityEngine.Object.FindAnyObjectByType<WhaleMovement>();

            playerTransform = wm != null ? wm.transform
                : GameObject.FindGameObjectWithTag("Player")?.transform;
        }

        // Configure the root image as invisible.
        var rootImage = GetComponent<Image>();

        rootImage.color = Color.clear;
        rootImage.raycastTarget = false;

        // Create the clipping mask used for the compass strip.
        var maskGO = MakeChild("_Mask", transform);

        Stretch(maskGO, new Vector2(0f, 2f), new Vector2(0f, -2f));

        m_mask = maskGO.gameObject.AddComponent<RectMask2D>();
        m_maskRect = maskGO;

        // Create the scrolling compass strip container.
        var stripGO = MakeChild("_Strip", maskGO);

        m_stripRect = stripGO;
        m_stripRect.anchorMin = new Vector2(0.5f, 0f);
        m_stripRect.anchorMax = new Vector2(0.5f, 1f);
        m_stripRect.pivot = new Vector2(0.5f, 0.5f);
        m_stripRect.sizeDelta = new Vector2(360f * pixelsPerDegree * 3f, 0f);

        // Build repeated compass labels and ticks for seamless scrolling.
        for (int rep = -1; rep <= 1; rep++)
        {
            foreach (var (deg, label, cardinal) in k_Markers)
            {
                float signed = deg > 180f ? deg - 360f : deg;
                float x = (signed + rep * 360f) * pixelsPerDegree;

                AddLabel(m_stripRect, label, x, cardinal);

                AddTick(m_stripRect, x, cardinal ? 16f : 9f, cardinal ? 2f : 1.5f, tickColor);
            }

            // Add minor ticks between direction labels.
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

    /* Subscribes to whale-related gameplay events. */
    void OnEnable()
    {
        EventBus.Subscribe<WhaleCallResponseEvent>(OnWhaleCallResponse);
        EventBus.Subscribe<WhaleJoinedPodEvent>(OnWhaleJoinedPod);
    }

    /* Unsubscribes from whale-related gameplay events. */
    void OnDisable()
    {
        EventBus.Unsubscribe<WhaleCallResponseEvent>(OnWhaleCallResponse);
        EventBus.Unsubscribe<WhaleJoinedPodEvent>(OnWhaleJoinedPod);
    }

    /* Caches the main camera transform for heading calculations. */
    void Start()
    {
        m_camTransform = Camera.main != null ? Camera.main.transform : null;
    }

    /* Updates compass scrolling, whale targets, and end goal markers. */
    void Update()
    {
        if (m_stripRect == null)
            return;

        ApplyCompassLayout();

        // Update edge fade softness based on compass width.
        if (m_mask != null && m_maskRect != null)
        {
            int fade = Mathf.Max(0, Mathf.RoundToInt(m_maskRect.rect.width / 3f) - edgeFadePad);

            m_mask.softness = new Vector2Int(fade, 0);
        }

        Transform source = GetHeadingSource();

        if (source == null)
            return;

        // Convert the heading direction into compass strip movement.
        float heading = Mathf.Atan2(source.forward.x, source.forward.z) * Mathf.Rad2Deg;

        m_stripRect.anchoredPosition = new Vector2(-heading * pixelsPerDegree, 0f);

        UpdateWhaleTargetMarker(source, heading);
        UpdateEndGoalMarker(source, heading);
    }

    /* Applies the current compass layout mode. */
    void ApplyCompassLayout()
    {
        if (centerHeadingOnScreen)
        {
            CenterCompassOnScreen();
            return;
        }

        ApplyMinimapClearance();
    }

    /* Expands the compass bar across the screen width. */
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

        anchoredPosition.x = 0f;

        sizeDelta.x = -Mathf.Max(0f, screenSidePadding) * 2f;

        m_selfRect.anchoredPosition = anchoredPosition;
        m_selfRect.sizeDelta = sizeDelta;
    }

    /* Adjusts the compass width to avoid overlapping the minimap. */
    void ApplyMinimapClearance()
    {
        if (!keepLeftOfMinimap)
            return;

        if (m_selfRect == null)
            m_selfRect = GetComponent<RectTransform>();

        // Attempt to locate the minimap UI.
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

    /* Checks whether a whale target is near the current heading. */
    public bool HasWhaleTargetNearHeading(float centeredDegrees)
    {
        if (!m_hasWhaleTarget)
            return false;

        return TryGetWhaleTargetRelativeAngle(out float relativeAngle)
            && Mathf.Abs(relativeAngle) <= centeredDegrees;
    }

    /* Creates a compass direction label. */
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

        // Add glow-style underlay to the text.
        tmp.fontMaterial.EnableKeyword("UNDERLAY_ON");
        tmp.fontMaterial.SetColor("_UnderlayColor", new Color(0f, 0.05f, 0.08f, 0.62f));
        tmp.fontMaterial.SetFloat("_UnderlayOffsetX", 0.6f);
        tmp.fontMaterial.SetFloat("_UnderlayOffsetY", -0.8f);
        tmp.fontMaterial.SetFloat("_UnderlaySoftness", 0.22f);
    }

    /* Creates a compass tick mark. */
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

    /* Builds the centre heading marker. */
    void BuildCenterMarker()
    {
        AddCenterPiece("_CenterDiamond", new Vector2(10f, 10f), centerLineColor, 45f);
    }

    /* Creates a centred compass UI element. */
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

    /* Creates a RectTransform child object. */
    static RectTransform MakeChild(string name, Transform parent)
    {
        var go = new GameObject(name);

        go.transform.SetParent(parent, false);

        return go.AddComponent<RectTransform>();
    }

    /* Stretches a RectTransform to fill its parent. */
    static void Stretch(RectTransform rt) => Stretch(rt, Vector2.zero, Vector2.zero);

    /* Stretches a RectTransform with custom offsets. */
    static void Stretch(RectTransform rt, Vector2 offsetMin, Vector2 offsetMax)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
    }

    /* Handles whale call response events by creating a compass target marker. */
    void OnWhaleCallResponse(WhaleCallResponseEvent response)
    {
        if (!showWhaleTarget || response.suppressCompassMarker)
            return;

        SetWhaleTarget(response.origin);
    }

    /* Sets the active whale target world position and enables tracking visuals. */
    public void SetWhaleTarget(Vector3 worldPosition)
    {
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

    /* Clears the current whale target and hides all related visuals. */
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

    /* Hides the whale target guide arrows while keeping the target active. */
    public void SuppressWhaleTargetGuide()
    {
        m_whaleTargetGuideSuppressed = true;

        UpdateWhaleTargetGuide(false, 0f);
    }

    /* Builds the whale target marker UI element. */
    void BuildWhaleTargetMarker()
    {
        var rt = MakeChild("_WhaleTargetMarker", transform);

        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = whaleTargetSize;
        rt.localScale = Vector3.one;
        rt.anchoredPosition = new Vector2(0f, whaleTargetYOffset);

        // Optionally rotate the target icon.
        rt.localRotation = rotateWhaleTargetIcon
            ? Quaternion.Euler(0f, 0f, 45f)
            : Quaternion.identity;

        m_whaleTargetImage = rt.gameObject.AddComponent<Image>();

        m_whaleTargetImage.color = whaleTargetColor;
        m_whaleTargetImage.raycastTarget = false;

        // Apply custom whale target sprite if assigned.
        if (whaleTargetSprite != null)
        {
            m_whaleTargetImage.sprite = whaleTargetSprite;
            m_whaleTargetImage.preserveAspect = true;
        }

        m_whaleTargetMarker = rt;
        m_whaleTargetMarker.gameObject.SetActive(false);
    }

    /* Builds the directional whale target guide arrows. */
    void BuildWhaleTargetGuide()
    {
        var rt = MakeChild("_WhaleTargetGuide", transform);

        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(132f, 46f);
        rt.anchoredPosition = new Vector2(whaleTargetGuideSideOffset, whaleTargetGuideYOffset);

        m_whaleTargetGuideArrows = new RectTransform[3];
        m_whaleTargetGuideArrowLabels = new TextMeshProUGUI[3];

        // Build a row of animated guide arrows.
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

            // Add glow-style underlay effect.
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

    /* Updates the whale target marker position and visibility. */
    void UpdateWhaleTargetMarker(Transform headingSource, float heading)
    {
        if (m_whaleTargetMarker == null)
            return;

        // Hide marker if there is no active whale target.
        if (!m_hasWhaleTarget || headingSource == null)
        {
            m_whaleTargetMarker.gameObject.SetActive(false);

            UpdateWhaleTargetGuide(false, 0f);

            return;
        }

        m_whaleTargetTimer -= Time.deltaTime;

        // Remove target once its visibility timer expires.
        if (m_whaleTargetTimer <= 0f)
        {
            ClearWhaleTarget();
            return;
        }

        // Remove target if angle calculation fails.
        if (!TryGetWhaleTargetRelativeAngle(headingSource, heading, out float relativeAngle))
        {
            ClearWhaleTarget();
            return;
        }

        // Convert relative angle into compass-space X position.
        float x = relativeAngle * pixelsPerDegree;

        float halfWidth = ((RectTransform)transform).rect.width * 0.5f;

        float clampedX = Mathf.Clamp(x, -halfWidth, halfWidth);

        m_whaleTargetMarker.anchoredPosition = new Vector2(clampedX, whaleTargetYOffset);
        m_whaleTargetMarker.gameObject.SetActive(true);

        UpdateWhaleTargetFlash();
        UpdateWhaleTargetGuide(true, relativeAngle);
    }

    /* Animates the whale target marker flash and pulse effect. */
    void UpdateWhaleTargetFlash()
    {
        if (m_whaleTargetImage == null || m_whaleTargetMarker == null)
            return;

        if (m_whaleTargetFlashTimer > 0f)
            m_whaleTargetFlashTimer -= Time.deltaTime;

        bool initialFlash = m_whaleTargetFlashTimer > 0f;

        // Use stronger pulsing immediately after the target appears.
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

    /* Updates the whale target guide arrows based on target direction. */
    void UpdateWhaleTargetGuide(bool visible, float relativeAngle)
    {
        if (m_whaleTargetGuide == null)
            return;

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

        // Position arrows on the correct side of the compass.
        m_whaleTargetGuide.anchoredPosition = new Vector2(
            direction * (whaleTargetGuideSideOffset + nudge),
            whaleTargetGuideYOffset
        );

        m_whaleTargetGuide.localScale = Vector3.one * scale;

        // Animate arrow opacity and direction.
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

    /* Calculates the whale target angle relative to the current heading source. */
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

    /* Calculates the whale target angle relative to a supplied heading. */
    bool TryGetWhaleTargetRelativeAngle(Transform headingSource, float heading, out float relativeAngle)
    {
        relativeAngle = 0f;

        if (headingSource == null)
            return false;

        Vector3 toTarget = m_whaleTargetWorldPosition - headingSource.position;
        toTarget.y = 0f;

        // Ignore targets extremely close to the player.
        if (toTarget.sqrMagnitude < 0.01f)
            return false;

        float targetBearing = Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg;

        relativeAngle = Mathf.DeltaAngle(heading, targetBearing);

        return true;
    }

    /* Returns the transform currently used for compass heading calculations. */
    Transform GetHeadingSource()
    {
        if (m_camTransform == null && Camera.main != null)
            m_camTransform = Camera.main.transform;

        return m_camTransform != null ? m_camTransform : playerTransform;
    }

    /* Clears the whale target when a whale joins the pod. */
    void OnWhaleJoinedPod(WhaleJoinedPodEvent joinedEvent)
    {
        ClearWhaleTarget();
    }

    /* Builds the migration end goal marker UI. */
    void BuildEndGoalMarker()
    {
        if (!showEndGoal)
            return;

        var rt = MakeChild("_EndGoalMarker", transform);

        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = endGoalSize;
        rt.anchoredPosition = new Vector2(0f, endGoalYOffset);

        // Build optional glow effect behind the marker.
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

    /* Calculates the world position of the migration end goal. */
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

        // Position the goal near the lower-right area of the final region.
        float x = halfW * 0.5f;
        float z = (n - 0.25f) * regionLen;

        return new Vector3(x, 0f, z);
    }

    /* Updates the end goal marker position and glow animation. */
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

        // Hide marker if already at the goal.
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

        // Animate glow pulse effect.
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
