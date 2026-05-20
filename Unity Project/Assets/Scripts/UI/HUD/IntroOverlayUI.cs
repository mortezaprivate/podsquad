using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Controls overlay toggled via Tab. A persistent "Tab — Controls" hint
/// is always visible on the left side during gameplay.
///
/// Scene Setup:
///   Attach to GameManager. No Canvas or prefab setup needed.
/// </summary>
public class IntroOverlayUI : MonoBehaviour
{
    [Header("Timing")]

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

    GameObject  controlsPanelGO;

    // Permanent small hint always visible during gameplay
    GameObject     persistentHintGO;
    CanvasGroup    persistentHintCG;

    bool isVisible = false;
    Coroutine fadeRoutine;

    // ── Lifecycle ──────────────────────────────────────────────────────────────

    void Start()
    {
        BuildUI();
        canvasGroup.alpha = 0f;
        isVisible = false;

        // Persistent hint starts hidden, fades in with gameplay
        if (persistentHintCG != null) persistentHintCG.alpha = 0f;

        StartCoroutine(WaitForGameplayThenShowPersistentHint());
    }

    void Update()
    {
        if (Keyboard.current == null) return;

        // Only allow toggle during gameplay
        if (GameManager.Instance != null && GameManager.Instance.state != GameState.Playing)
            return;

        if (Keyboard.current.tabKey.wasPressedThisFrame)
        {
            if (isVisible)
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

        if (controlsPanelGO != null) controlsPanelGO.SetActive(true);

        // Dim persistent hint while full panel is open
        if (persistentHintCG != null) persistentHintCG.alpha = 0.15f;

        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeTo(1f, fadeInDuration));
    }

    public void Hide()
    {
        if (!isVisible) return;
        isVisible = false;

        // Restore persistent hint visibility
        if (persistentHintCG != null) persistentHintCG.alpha = 0.35f;

        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeTo(0f, fadeOutDuration));
    }

    // ── Animation ──────────────────────────────────────────────────────────────

    IEnumerator WaitForGameplayThenShowPersistentHint()
    {
        // Wait until gameplay has started
        while (GameManager.Instance == null || GameManager.Instance.state != GameState.Playing)
            yield return null;

        // Fade in the persistent hint once gameplay begins
        if (persistentHintCG != null)
            StartCoroutine(FadeCanvasGroup(persistentHintCG, 0f, 0.35f, 1f));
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

    IEnumerator FadeCanvasGroup(CanvasGroup cg, float from, float to, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            cg.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
            yield return null;
        }
        cg.alpha = to;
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

        // ── Persistent "Tab — Controls" hint (always visible during gameplay) ──
        BuildPersistentHint();
    }

    void BuildPersistentHint()
    {
        // Separate canvas so the overlay's CanvasGroup (alpha 0) doesn't hide this
        var hintCanvasGO = new GameObject("_PersistentTabHintCanvas");
        hintCanvasGO.transform.SetParent(transform, false);

        var hintCanvas = hintCanvasGO.AddComponent<Canvas>();
        hintCanvas.renderMode  = RenderMode.ScreenSpaceOverlay;
        hintCanvas.sortingOrder = 189; // just below the controls overlay (190)

        var scaler = hintCanvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode        = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight  = 0.5f;

        persistentHintGO = new GameObject("PersistentTabHint");
        persistentHintGO.transform.SetParent(hintCanvasGO.transform, false);

        var rect = persistentHintGO.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot     = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(20f, 0f);
        rect.sizeDelta = new Vector2(220f, 30f);

        // Own CanvasGroup for independent fade control
        persistentHintCG = hintCanvasGO.AddComponent<CanvasGroup>();
        persistentHintCG.interactable   = false;
        persistentHintCG.blocksRaycasts = false;
        persistentHintCG.alpha          = 0f; // faded in by WaitForGameplayThenShowPersistentHint

        var tmp = persistentHintGO.AddComponent<TextMeshProUGUI>();
        string kHex = ColorUtility.ToHtmlStringRGBA(keyColor);
        string aHex = ColorUtility.ToHtmlStringRGBA(actionColor);
        string bracketHex = ColorUtility.ToHtmlStringRGBA(dashColor);
        tmp.text = $"<color=#{bracketHex}>[</color> " +
                   $"<color=#{kHex}><b>Tab</b></color>" +
                   $" <color=#{bracketHex}>]</color>  " +
                   $"<color=#{aHex}>Controls</color>";
        tmp.fontSize  = controlsFontSize * 0.8f;
        tmp.alignment = TextAlignmentOptions.Left;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.richText  = true;
        tmp.raycastTarget = false;
        tmp.characterSpacing = 3f;
        ApplyDropShadow(tmp);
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
