using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Peak-style biome title card. Subscribes to RegionManager.OnRegionChanged
/// and displays the region's displayName as large, centred white text that
/// fades in, holds, then fades out.
///
/// Scene Setup:
///   Attach this to any persistent GameObject (e.g. GameManager).
///   No Canvas or TextMeshPro setup needed — everything is created at runtime.
/// </summary>
public class BiomeTitleUI : MonoBehaviour
{
    [Header("Animation Timing")]
    [Tooltip("Seconds to fade the title in.")]
    public float fadeInDuration  = 0.8f;

    [Tooltip("Seconds the title stays fully visible.")]
    public float holdDuration    = 2.5f;

    [Tooltip("Seconds to fade the title out.")]
    public float fadeOutDuration = 1.2f;

    [Header("Appearance")]
    [Tooltip("Font size for the zone name.")]
    public float titleFontSize = 96f;

    [Tooltip("Letter spacing for the title (em units × 100). Adds the wide, cinematic feel.")]
    public float titleLetterSpacing = 18f;

    [Tooltip("Title text color.")]
    public Color titleColor = Color.white;

    // ── Private ────────────────────────────────────────────────────────────────

    Canvas       canvas;
    CanvasGroup  canvasGroup;
    TextMeshProUGUI titleTMP;
    Coroutine    activeRoutine;

    // ── Lifecycle ──────────────────────────────────────────────────────────────

    void Awake()
    {
        BuildUI();
        canvasGroup.alpha = 0f;
    }

    void OnEnable()
    {
        RegionManager.OnRegionChanged += OnRegionChanged;
        Debug.Log("[BiomeTitleUI] Subscribed to RegionManager.OnRegionChanged");
    }

    void OnDisable()
    {
        RegionManager.OnRegionChanged -= OnRegionChanged;
    }

    // ── Event handler ──────────────────────────────────────────────────────────

    void OnRegionChanged(RegionDefinition region)
    {
        Debug.Log($"[BiomeTitleUI] OnRegionChanged fired! region={(region != null ? region.displayName : "NULL")}");
        if (region == null) return;

        // Don't show biome titles during intro/menu — only during gameplay
        if (GameManager.Instance != null && GameManager.Instance.state != GameState.Playing)
            return;

        ShowTitle(region.displayName);
    }

    // ── Public API ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Show a title card. Can be called directly for testing/cutscenes.
    /// If a card is already showing it will be interrupted and replaced.
    /// </summary>
    public void ShowTitle(string text)
    {
        if (string.IsNullOrEmpty(text)) return;

        if (activeRoutine != null)
            StopCoroutine(activeRoutine);

        titleTMP.text = text.ToUpper();
        activeRoutine = StartCoroutine(AnimateCard());
    }

    // ── Animation ──────────────────────────────────────────────────────────────

    IEnumerator AnimateCard()
    {
        // Fade in (ease-out: fast start, slow finish)
        float t = 0f;
        while (t < fadeInDuration)
        {
            t += Time.deltaTime;
            float normalised = Mathf.Clamp01(t / fadeInDuration);
            canvasGroup.alpha = EaseOutCubic(normalised);
            yield return null;
        }
        canvasGroup.alpha = 1f;

        // Hold
        yield return new WaitForSeconds(holdDuration);

        // Fade out (ease-in: slow start, fast finish)
        t = 0f;
        while (t < fadeOutDuration)
        {
            t += Time.deltaTime;
            float normalised = Mathf.Clamp01(t / fadeOutDuration);
            canvasGroup.alpha = 1f - EaseInCubic(normalised);
            yield return null;
        }
        canvasGroup.alpha = 0f;
        activeRoutine = null;
    }

    // ── Easing helpers ─────────────────────────────────────────────────────────

    static float EaseOutCubic(float x) => 1f - Mathf.Pow(1f - x, 3f);
    static float EaseInCubic(float x)  => x * x * x;

    // ── UI construction ────────────────────────────────────────────────────────

    void BuildUI()
    {
        // ── Canvas ──
        var canvasGO = new GameObject("_BiomeTitleCanvas");
        canvasGO.transform.SetParent(transform, false);

        canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;   // above most HUD elements

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();

        canvasGroup = canvasGO.AddComponent<CanvasGroup>();
        canvasGroup.interactable   = false;
        canvasGroup.blocksRaycasts = false;

        // ── Title text ──
        var titleGO = new GameObject("TitleText");
        titleGO.transform.SetParent(canvasGO.transform, false);

        titleTMP = titleGO.AddComponent<TextMeshProUGUI>();
        titleTMP.text      = "";
        titleTMP.fontSize  = titleFontSize;
        titleTMP.color     = titleColor;
        titleTMP.alignment = TextAlignmentOptions.Center;
        titleTMP.fontStyle = FontStyles.Bold;
        titleTMP.characterSpacing = titleLetterSpacing;
        titleTMP.textWrappingMode = TextWrappingModes.NoWrap;

        // Optional: add a subtle drop shadow for readability over any backdrop
        titleTMP.fontMaterial.EnableKeyword("UNDERLAY_ON");
        titleTMP.fontMaterial.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.35f));
        titleTMP.fontMaterial.SetFloat("_UnderlayOffsetX", 1f);
        titleTMP.fontMaterial.SetFloat("_UnderlayOffsetY", -1f);
        titleTMP.fontMaterial.SetFloat("_UnderlaySoftness", 0.3f);

        // Stretch to fill the canvas and centre vertically
        var rect = titleGO.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
