using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Controls overlay toggled via Tab. Shows a brief "Tab — Controls" hint
/// after gameplay starts, then auto-hides. Player can toggle at any time.
///
/// Scene Setup:
///   Attach to GameManager. No Canvas or prefab setup needed.
/// </summary>
public class IntroOverlayUI : MonoBehaviour
{
    [Header("Timing")]
    [Tooltip("Seconds after gameplay starts before the hint appears.")]
    public float hintDelay = 8f;

    [Tooltip("Seconds the hint stays visible before auto-hiding.")]
    public float hintDuration = 4f;

    [Tooltip("Seconds to fade in.")]
    public float fadeInDuration = 0.15f;

    [Tooltip("Seconds to fade out.")]
    public float fadeOutDuration = 0.1f;

    [Header("Toggle")]
    public Key toggleKey = Key.Tab;

    [Header("Goal Text")]
    [TextArea(1, 3)]
    public string goalText = "Follow the map. Find your pod.";

    [Header("Appearance")]
    public float controlsFontSize = 24f;
    public float goalFontSize     = 28f;
    public Color textColor        = new Color(1f, 1f, 1f, 0.95f);
    public Color goalColor        = new Color(0.85f, 0.92f, 1f, 0.9f);
    public Color keyColor         = new Color(1f, 1f, 1f, 1f);
    public Color dashColor        = new Color(1f, 1f, 1f, 0.45f);
    public Color actionColor      = new Color(1f, 1f, 1f, 0.7f);

    // ── Private ────────────────────────────────────────────────────────────────

    Canvas      canvas;
    CanvasGroup canvasGroup;

    // Hint text element (shown briefly, then replaced by full controls on toggle)
    GameObject  hintGO;
    GameObject  controlsPanelGO;

    bool isVisible = false;
    bool hintShown = false;
    bool showingHint = false;
    Coroutine fadeRoutine;

    // ── Lifecycle ──────────────────────────────────────────────────────────────

    void Start()
    {
        BuildUI();
        canvasGroup.alpha = 0f;
        isVisible = false;

        // Start hidden — show hint after gameplay begins
        StartCoroutine(WaitThenShowHint());
    }

    void Update()
    {
        if (Keyboard.current == null) return;

        // Only allow toggle during gameplay
        if (GameManager.Instance != null && GameManager.Instance.state != GameState.Playing)
            return;

        if (Keyboard.current.tabKey.wasPressedThisFrame)
        {
            if (isVisible && !showingHint)
                Hide();
            else
                ShowControls();
        }
    }

    // ── Show / Hide ────────────────────────────────────────────────────────────

    /// <summary>Show the full controls panel.</summary>
    public void ShowControls()
    {
        if (isVisible) return;
        isVisible = true;
        showingHint = false;

        // Switch to full controls view
        if (hintGO != null) hintGO.SetActive(false);
        if (controlsPanelGO != null) controlsPanelGO.SetActive(true);

        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeTo(1f, fadeInDuration));
    }

    public void Hide()
    {
        if (!isVisible) return;
        isVisible = false;
        showingHint = false;

        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeTo(0f, fadeOutDuration));
    }

    /// <summary>Show just the "Tab — Controls" hint briefly.</summary>
    void ShowHint()
    {
        if (hintGO != null) hintGO.SetActive(true);
        if (controlsPanelGO != null) controlsPanelGO.SetActive(false);

        isVisible = true;
        showingHint = true;
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeTo(1f, fadeInDuration));
    }

    void HideHint()
    {
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeHintOut());
    }

    // ── Animation ──────────────────────────────────────────────────────────────

    IEnumerator WaitThenShowHint()
    {
        // Wait until gameplay has started
        while (GameManager.Instance == null || GameManager.Instance.state != GameState.Playing)
            yield return null;

        yield return new WaitForSeconds(hintDelay);

        if (!hintShown)
        {
            hintShown = true;
            ShowHint();
            yield return new WaitForSeconds(hintDuration);
            HideHint();
        }
    }

    IEnumerator FadeHintOut()
    {
        yield return FadeTo(0f, fadeOutDuration);
        isVisible = false;
        showingHint = false;
    }

    IEnumerator FadeTo(float targetAlpha, float duration)
    {
        float startAlpha = canvasGroup.alpha;
        float t = 0f;

        while (t < duration)
        {
            t += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, Mathf.Clamp01(t / duration));
            yield return null;
        }
        canvasGroup.alpha = targetAlpha;
    }

    // ── UI Construction ────────────────────────────────────────────────────────

    void BuildUI()
    {
        var canvasGO = new GameObject("_ControlsOverlayCanvas");
        canvasGO.transform.SetParent(transform, false);

        canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode  = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 190;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode        = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight  = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();

        canvasGroup = canvasGO.AddComponent<CanvasGroup>();
        canvasGroup.interactable   = false;
        canvasGroup.blocksRaycasts = false;

        // ── "Tab — Controls" hint (shown briefly) ──
        hintGO = new GameObject("TabHint");
        hintGO.transform.SetParent(canvasGO.transform, false);

        var hintRect = hintGO.AddComponent<RectTransform>();
        hintRect.anchorMin = new Vector2(1f, 0f);
        hintRect.anchorMax = new Vector2(1f, 0f);
        hintRect.pivot     = new Vector2(1f, 0f);
        hintRect.anchoredPosition = new Vector2(-30f, 30f);
        hintRect.sizeDelta = new Vector2(300f, 40f);

        var hintTMP = hintGO.AddComponent<TextMeshProUGUI>();
        string hintKeyHex  = ColorUtility.ToHtmlStringRGBA(keyColor);
        string hintActHex  = ColorUtility.ToHtmlStringRGBA(new Color(1f, 1f, 1f, 0.5f));
        hintTMP.text = $"<color=#{hintActHex}>Press</color> " +
                       $"<color=#{hintKeyHex}><b>Tab</b></color> " +
                       $"<color=#{hintActHex}>to view controls</color>";
        hintTMP.fontSize  = controlsFontSize * 0.85f;
        hintTMP.alignment = TextAlignmentOptions.Right;
        hintTMP.textWrappingMode = TextWrappingModes.NoWrap;
        hintTMP.richText  = true;
        hintTMP.raycastTarget = false;
        hintTMP.characterSpacing = 4f;
        ApplyDropShadow(hintTMP);

        hintGO.SetActive(false); // starts hidden

        // ── Full controls panel ──
        controlsPanelGO = new GameObject("ControlsPanel");
        controlsPanelGO.transform.SetParent(canvasGO.transform, false);

        var panelRect = controlsPanelGO.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(1f, 0.5f);
        panelRect.anchorMax = new Vector2(1f, 0.5f);
        panelRect.pivot     = new Vector2(1f, 0.5f);
        panelRect.anchoredPosition = new Vector2(-30f, -40f);
        panelRect.sizeDelta = new Vector2(350f, 400f);

        var panelLayout = controlsPanelGO.AddComponent<VerticalLayoutGroup>();
        panelLayout.childAlignment         = TextAnchor.MiddleRight;
        panelLayout.spacing                = 6f;
        panelLayout.childControlWidth      = true;
        panelLayout.childControlHeight     = true;
        panelLayout.childForceExpandWidth  = true;
        panelLayout.childForceExpandHeight = false;

        // Control lines
        CreateControlLine(controlsPanelGO.transform, "WASD",  "Swim");
        CreateControlLine(controlsPanelGO.transform, "Mouse", "move cursor");
        CreateControlLine(controlsPanelGO.transform, "E",     "Call");
        CreateControlLine(controlsPanelGO.transform, "F",     "Call to baby");
        CreateControlLine(controlsPanelGO.transform, "Shift", "Sprint");
        CreateControlLine(controlsPanelGO.transform, "Control", "Dive");
        CreateControlLine(controlsPanelGO.transform, "Space", "Ascend");
        CreateControlLine(controlsPanelGO.transform, "M",     "Expand map");


        // Spacer
        var spacer = new GameObject("Spacer");
        spacer.transform.SetParent(controlsPanelGO.transform, false);
        spacer.AddComponent<RectTransform>();
        spacer.AddComponent<LayoutElement>().preferredHeight = 12f;

        // Goal text
        CreateSimpleTextLine(controlsPanelGO.transform, goalText,
            goalFontSize, goalColor, FontStyles.Italic, TextAlignmentOptions.Right);

        controlsPanelGO.SetActive(false); // starts hidden
    }

    // ── Helpers ─────────────────────────────────────────────────────────────────

    void CreateControlLine(Transform parent, string key, string action)
    {
        var go = new GameObject("Control");
        go.transform.SetParent(parent, false);

        var tmp = go.AddComponent<TextMeshProUGUI>();
        string keyHex    = ColorUtility.ToHtmlStringRGBA(keyColor);
        string dshHex    = ColorUtility.ToHtmlStringRGBA(dashColor);
        string actionHex = ColorUtility.ToHtmlStringRGBA(actionColor);

        tmp.text = $"<color=#{keyHex}><b>{key}</b></color>  " +
                   $"<color=#{dshHex}>—</color>  " +
                   $"<color=#{actionHex}>{action}</color>";
        tmp.fontSize  = controlsFontSize;
        tmp.alignment = TextAlignmentOptions.Right;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.richText = true;
        tmp.characterSpacing = 4f;
        tmp.raycastTarget = false;

        ApplyDropShadow(tmp);

        var layoutElement = go.AddComponent<LayoutElement>();
        layoutElement.preferredHeight = controlsFontSize * 1.5f;
    }

    void CreateSimpleTextLine(Transform parent, string text, float fontSize, Color color,
                              FontStyles style, TextAlignmentOptions align)
    {
        var go = new GameObject("Line");
        go.transform.SetParent(parent, false);

        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text      = text;
        tmp.fontSize  = fontSize;
        tmp.color     = color;
        tmp.alignment = align;
        tmp.fontStyle = style;
        tmp.characterSpacing = 4f;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.raycastTarget = false;

        ApplyDropShadow(tmp);

        var layoutElement = go.AddComponent<LayoutElement>();
        layoutElement.preferredHeight = fontSize * 1.5f;
    }

    void ApplyDropShadow(TextMeshProUGUI tmp)
    {
        tmp.fontMaterial.EnableKeyword("UNDERLAY_ON");
        tmp.fontMaterial.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.35f));
        tmp.fontMaterial.SetFloat("_UnderlayOffsetX", 1f);
        tmp.fontMaterial.SetFloat("_UnderlayOffsetY", -1f);
        tmp.fontMaterial.SetFloat("_UnderlaySoftness", 0.3f);
    }
}
