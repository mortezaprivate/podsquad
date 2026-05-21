using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

// Vertical migration progress bar that fills as the whale travels south.
[RequireComponent(typeof(RectTransform))]
public class MigrationBarUI : MonoBehaviour
{
    [Header("Layout — Bar")]
    [SerializeField] float barWidth = 70f;
    [SerializeField] float barHeight = 360f;

    [Header("Layout — Nodes")]
    [SerializeField] float nodeWidth = 26f;
    [SerializeField] float nodeHeight = 32f;
    [SerializeField] float nodeGap = 6f;            // horizontal gap from bar's right edge to node's left edge

    [Header("Layout — Outline")]
    [Tooltip("Thickness of the outer (lighter) border line.")]
    [SerializeField] float outerThickness = 4f;
    [Tooltip("Gap between outer and inner border lines.")]
    [SerializeField] float outlineGap = 3f;
    [Tooltip("Thickness of the inner border line.")]
    [SerializeField] float innerThickness = 2f;

    [Header("Colors")]
    [SerializeField] Color outlineOuterColor = new Color(0.55f, 0.85f, 0.95f, 0.85f);  // pale cyan glow
    [SerializeField] Color outlineInnerColor = new Color(0.18f, 0.65f, 0.80f, 1.00f);  // deeper cyan
    [SerializeField] Color barInteriorColor  = new Color(1f, 1f, 1f, 0.04f);           // very faint inner panel
    [SerializeField] Color fillColor         = new Color(0.30f, 0.78f, 0.92f, 0.55f);  // cyan fill, semi-transparent
    [SerializeField] Color nodeUnlitInterior = new Color(1f, 1f, 1f, 0.04f);
    [SerializeField] Color nodeLitInterior   = new Color(0.30f, 0.78f, 0.92f, 0.85f);

    [Header("Region Labels")]
    [SerializeField] bool showLabels = false;
    [SerializeField] float labelFontSize = 12f;
    [SerializeField] Color labelColor = new Color(1f, 0.95f, 0.85f, 0.92f);
    [SerializeField] float labelOffsetX = 8f;

    [Header("Behaviour")]
    [SerializeField] int regionCount = 5;
    [Tooltip("Smoothing for the fill animation. 0 = instant.")]
    [SerializeField] float fillSmoothTime = 0.25f;
    [Tooltip("Key that toggles the bar's visibility. Set to None to disable.")]
    [SerializeField] Key toggleKey = Key.None;
    [SerializeField] bool startVisible = true;

    [Header("Southward Travel Fill")]
    [Tooltip("If true, fill is driven by how far south the player has travelled instead of MigrationManager progress.")]
    [SerializeField] bool useSouthwardTravel = true;
    [Tooltip("World-space southward distance (negative Z) required to completely fill the bar.")]
    [SerializeField] float southwardDistanceForFullBar = 5000f;
    [Tooltip("If true, only southward motion counts. Northward drift is ignored (bar never empties).")]
    [SerializeField] bool southwardOnly = true;

    float m_southProgress;
    bool m_hasLastPlayerZ;
    float m_lastPlayerZ;

    RectTransform m_barRoot;
    RectTransform m_fill;
    Image[] m_nodeInteriors;
    TextMeshProUGUI[] m_labels;

    float m_displayedProgress;
    float m_progressVelocity;

    void Awake()
    {
        var self = (RectTransform)transform;
        // Make the RectTransform wide enough for the bar, nodes, and optional labels.
        float totalWidth = barWidth + nodeGap + nodeWidth + 80f;   // +pad for labels/safety
        float totalHeight = barHeight + 20f;
        self.sizeDelta = new Vector2(totalWidth, totalHeight);

        BuildBar();
        BuildNodes();
        RefreshLitState(0);
        SetVisible(startVisible);
    }

    void OnEnable()  { RegionManager.OnRegionChanged += OnRegionChanged; }
    void OnDisable() { RegionManager.OnRegionChanged -= OnRegionChanged; }
    void OnRegionChanged(RegionDefinition _) { }

    void SetVisible(bool visible)
    {
        // Toggle all generated bar pieces together.
        if (m_barRoot != null) m_barRoot.gameObject.SetActive(visible);
        if (m_nodeInteriors != null)
            for (int i = 0; i < m_nodeInteriors.Length; i++)
                if (m_nodeInteriors[i] != null) m_nodeInteriors[i].transform.parent.gameObject.SetActive(visible);
        if (m_labels != null)
            for (int i = 0; i < m_labels.Length; i++)
                if (m_labels[i] != null) m_labels[i].gameObject.SetActive(visible);
    }

    bool IsVisible() => m_barRoot != null && m_barRoot.gameObject.activeSelf;

    void Update()
    {
        if (toggleKey != Key.None)
        {
            var kb = Keyboard.current;
            if (kb != null && kb[toggleKey].wasPressedThisFrame)
            {
                // Optional keybind lets the player show/hide the progress bar.
                SetVisible(!IsVisible());
            }
        }

        if (!IsVisible()) return;

        float target = 0f;
        if (useSouthwardTravel)
        {
            target = Mathf.Clamp01(ComputeSouthwardProgress());
        }
        else
        {
            // Fallback to older migration progress sources if southward tracking is disabled.
            var mm = Object.FindFirstObjectByType<MigrationManager>();
            if (mm != null) target = Mathf.Clamp01(mm.progress);
            else if (GameManager.Instance != null) target = Mathf.Clamp01(GameManager.Instance.migrationProgress);
        }

        m_displayedProgress = fillSmoothTime > 0f
            ? Mathf.SmoothDamp(m_displayedProgress, target, ref m_progressVelocity, fillSmoothTime)
            : target;

        if (m_fill != null)
        {
            // The fill is top-anchored, so increasing height fills downward.
            float innerInset = outerThickness + outlineGap + innerThickness;
            float fillW = barWidth - innerInset * 2f;
            float fillH = (barHeight - innerInset * 2f) * m_displayedProgress;
            m_fill.sizeDelta = new Vector2(fillW, fillH);
        }

        int currentIndex = RegionManager.Instance != null ? RegionManager.Instance.CurrentIndex : -1;
        RefreshLitState(currentIndex);
    }

    float ComputeSouthwardProgress()
    {
        var player = GameManager.Instance != null ? GameManager.Instance.playerWhale : null;
        if (player == null) return m_southProgress;

        float z = player.transform.position.z;
        if (!m_hasLastPlayerZ)
        {
            // First frame just stores the start Z, otherwise the bar could jump.
            m_lastPlayerZ = z;
            m_hasLastPlayerZ = true;
            return m_southProgress;
        }

        float dz = z - m_lastPlayerZ;
        m_lastPlayerZ = z;

        if (southwardDistanceForFullBar > 0.0001f)
        {
            // Negative Z is treated as southward progress in this project.
            float delta = southwardOnly ? Mathf.Min(dz, 0f) : dz;
            m_southProgress += -delta / southwardDistanceForFullBar;
            m_southProgress = Mathf.Clamp01(m_southProgress);
        }

        return m_southProgress;
    }

    // ── Construction ─────────────────────────────────────────────────────────

    void BuildBar()
    {
        // Bar root is the full bar rectangle. Outline goes on its edges.
        m_barRoot = MakeChild("_Bar", transform);
        m_barRoot.anchorMin = m_barRoot.anchorMax = new Vector2(0.5f, 1f);
        m_barRoot.pivot = new Vector2(0.5f, 1f);
        // Centre the whole bar+nodes assembly horizontally on this RectTransform.
        // The bar sits to the left, nodes to the right.
        float assemblyWidth = barWidth + nodeGap + nodeWidth;
        float barCenterX = -assemblyWidth * 0.5f + barWidth * 0.5f;
        m_barRoot.anchoredPosition = new Vector2(barCenterX, -10f);
        m_barRoot.sizeDelta = new Vector2(barWidth, barHeight);

        // Faint interior panel (so the inside isn't fully transparent).
        var interior = MakeChild("_Interior", m_barRoot);
        StretchFill(interior);
        var interiorImg = interior.gameObject.AddComponent<Image>();
        interiorImg.color = barInteriorColor;
        interiorImg.raycastTarget = false;

        // Fill (cyan), top-anchored so growing height extends downward.
        // Inset so it sits inside the inner border line.
        float innerInset = outerThickness + outlineGap + innerThickness;
        m_fill = MakeChild("_Fill", m_barRoot);
        m_fill.anchorMin = new Vector2(0.5f, 1f);
        m_fill.anchorMax = new Vector2(0.5f, 1f);
        m_fill.pivot = new Vector2(0.5f, 1f);
        m_fill.anchoredPosition = new Vector2(0f, -innerInset);
        m_fill.sizeDelta = new Vector2(barWidth - innerInset * 2f, 0f);
        var fillImg = m_fill.gameObject.AddComponent<Image>();
        fillImg.color = fillColor;
        fillImg.raycastTarget = false;

        // Double outline.
        BuildOutline(m_barRoot, barWidth, barHeight);
    }

    void BuildNodes()
    {
        m_nodeInteriors = new Image[regionCount];
        m_labels = new TextMeshProUGUI[regionCount];

        var regionMgr = RegionManager.Instance;

        // Distribute nodes evenly along the bar's height.
        // Centre node i at: bar top - (i + 0.5) * (barHeight / regionCount)
        float assemblyWidth = barWidth + nodeGap + nodeWidth;
        float barLeft = -assemblyWidth * 0.5f;                 // x of bar's left edge
        float nodeLeft = barLeft + barWidth + nodeGap;         // x of node's left edge
        float nodeCenterX = nodeLeft + nodeWidth * 0.5f;

        float segment = barHeight / regionCount;

        for (int i = 0; i < regionCount; i++)
        {
            // Node i sits in the middle of region segment i.
            float yCenter = -10f - (i + 0.5f) * segment;       // top-anchored: y is negative

            var node = MakeChild($"_Node_{i}", transform);
            node.anchorMin = node.anchorMax = new Vector2(0.5f, 1f);
            node.pivot = new Vector2(0.5f, 0.5f);
            node.anchoredPosition = new Vector2(nodeCenterX, yCenter);
            node.sizeDelta = new Vector2(nodeWidth, nodeHeight);

            // Interior fill (lights up when reached).
            var interior = MakeChild("_Interior", node);
            StretchFill(interior);
            var interiorImg = interior.gameObject.AddComponent<Image>();
            interiorImg.color = nodeUnlitInterior;
            interiorImg.raycastTarget = false;
            m_nodeInteriors[i] = interiorImg;

            // Double outline scaled down for nodes.
            BuildOutline(node, nodeWidth, nodeHeight,
                         Mathf.Max(2f, outerThickness * 0.7f),
                         Mathf.Max(2f, outlineGap * 0.7f),
                         Mathf.Max(1f, innerThickness * 0.7f));

            if (showLabels)
            {
                // Labels use RegionManager names when available.
                var labelRT = MakeChild($"_Label_{i}", transform);
                labelRT.anchorMin = labelRT.anchorMax = new Vector2(0.5f, 1f);
                labelRT.pivot = new Vector2(0f, 0.5f);
                labelRT.anchoredPosition = new Vector2(nodeLeft + nodeWidth + labelOffsetX, yCenter);
                labelRT.sizeDelta = new Vector2(140f, 22f);

                var tmp = labelRT.gameObject.AddComponent<TextMeshProUGUI>();
                string regionName = (regionMgr != null
                                     && regionMgr.regions != null
                                     && i < regionMgr.regions.Length
                                     && regionMgr.regions[i] != null)
                    ? regionMgr.regions[i].displayName
                    : $"Region {i + 1}";
                tmp.text = regionName;
                tmp.fontSize = labelFontSize;
                tmp.color = labelColor;
                tmp.alignment = TextAlignmentOptions.Left;
                tmp.raycastTarget = false;
                m_labels[i] = tmp;
            }
        }
    }

    // Draws a double-line rectangular outline by adding 4 edge images per ring as children of `parent`.
    void BuildOutline(RectTransform parent, float w, float h)
    {
        BuildOutline(parent, w, h, outerThickness, outlineGap, innerThickness);
    }

    void BuildOutline(RectTransform parent, float w, float h, float outer, float gap, float inner)
    {
        // Outer (lighter) ring sits flush with the rect's edges.
        AddRing(parent, w, h, 0f, outer, outlineOuterColor, "_OuterRing");
        // Inner (deeper) ring sits inset by outer + gap.
        float innerInset = outer + gap;
        AddRing(parent, w - innerInset * 2f, h - innerInset * 2f, innerInset, inner, outlineInnerColor, "_InnerRing");
    }

    // Adds a 4-edge rectangle outline as children of parent. `inset` is the distance from parent's edges.
    static void AddRing(RectTransform parent, float ringW, float ringH, float inset, float thickness, Color color, string namePrefix)
    {
        // Top edge.
        AddEdge(parent, namePrefix + "_T",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -inset), new Vector2(ringW, thickness), color);
        // Bottom edge.
        AddEdge(parent, namePrefix + "_B",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, inset), new Vector2(ringW, thickness), color);
        // Left edge.
        AddEdge(parent, namePrefix + "_L",
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(inset, 0f), new Vector2(thickness, ringH), color);
        // Right edge.
        AddEdge(parent, namePrefix + "_R",
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-inset, 0f), new Vector2(thickness, ringH), color);
    }

    static void AddEdge(RectTransform parent, string name,
                        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
                        Vector2 anchoredPos, Vector2 size, Color color)
    {
        var rt = MakeChild(name, parent);
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
    }

    static void StretchFill(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = Vector2.zero;
    }

    void RefreshLitState(int currentIndex)
    {
        for (int i = 0; i < regionCount; i++)
        {
            if (m_nodeInteriors[i] == null) continue;
            // Regions at or before the current one are lit.
            bool lit = currentIndex >= i;
            m_nodeInteriors[i].color = lit ? nodeLitInterior : nodeUnlitInterior;
        }
    }

    static RectTransform MakeChild(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.AddComponent<RectTransform>();
    }
}
