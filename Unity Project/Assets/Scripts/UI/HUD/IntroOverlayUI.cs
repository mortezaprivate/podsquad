/* controls overlay you toggle with tab — also shows a persistent "Tab — Controls" hint during gameplay */
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class IntroOverlayUI : MonoBehaviour
{
    [Header("Timing")]
    public float fadeInDuration = 0.15f;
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

    Canvas      canvas;
    CanvasGroup canvasGroup;

    GameObject  controlsPanelGO;

    // persistent tab for control hint text
    GameObject     persistentHintGO;
    CanvasGroup    persistentHintCG;

    bool isVisible = false;
    Coroutine fadeRoutine;

    void Start()
    {
        BuildUI();
        canvasGroup.alpha = 0f;
        isVisible = false;

        // keep the persistent hint invisible until gameplay starts
        if (persistentHintCG != null) persistentHintCG.alpha = 0f;

        StartCoroutine(WaitForGameplayThenShowPersistentHint());
    }

    void Update()
    {
        if (Keyboard.current == null) return;

        // only let the player toggle controls during actual gameplay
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

    // opens the full controls panel
    public void ShowControls()
    {
        if (isVisible) return;
        isVisible = true;

        if (controlsPanelGO != null) controlsPanelGO.SetActive(true);

        // dim persistent hint while big panel is open
        if (persistentHintCG != null) persistentHintCG.alpha = 0.15f;

        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeTo(1f, fadeInDuration));
    }

    public void Hide()
    {
        if (!isVisible) return;
        isVisible = false;

        // bring the persistent hint back when closing the panel
        if (persistentHintCG != null) persistentHintCG.alpha = 0.35f;

        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeTo(0f, fadeOutDuration));
    }

    // waits for gameplay to begin, then fades in the persistent hint
    IEnumerator WaitForGameplayThenShowPersistentHint()
    {
        while (GameManager.Instance == null || GameManager.Instance.state != GameState.Playing)
            yield return null;

        if (persistentHintCG != null)
            StartCoroutine(FadeCanvasGroup(persistentHintCG, 0f, 0.35f, 1f));
    }

    // lerps the overlay alpha to the target value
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

    // canvas group fade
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

    // makes the UI hierarchy on run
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

        // build the controls panel (anchored to left side of screen)
        controlsPanelGO = new GameObject("ControlsPanel");
        controlsPanelGO.transform.SetParent(canvasGO.transform, false);

        var panelRect = controlsPanelGO.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0f, 0.5f);
        panelRect.anchorMax = new Vector2(0f, 0.5f);
        panelRect.pivot     = new Vector2(0f, 0.5f);
        panelRect.anchoredPosition = new Vector2(32f, -40f);
        panelRect.sizeDelta = new Vector2(350f, 400f);

        var panelLayout = controlsPanelGO.AddComponent<VerticalLayoutGroup>();
        panelLayout.childAlignment         = TextAnchor.MiddleLeft;
        panelLayout.spacing                = 6f;
        panelLayout.childControlWidth      = true;
        panelLayout.childControlHeight     = true;
        panelLayout.childForceExpandWidth  = true;
        panelLayout.childForceExpandHeight = false;

        // keybinds
        CreateControlLine(controlsPanelGO.transform, "WASD",  "Swim");
        CreateControlLine(controlsPanelGO.transform, "Mouse", "move cursor");
        CreateControlLine(controlsPanelGO.transform, "E",     "Call");
        CreateControlLine(controlsPanelGO.transform, "F",     "Call to baby");
        CreateControlLine(controlsPanelGO.transform, "Shift", "Sprint");
        CreateControlLine(controlsPanelGO.transform, "Control", "Dive");
        CreateControlLine(controlsPanelGO.transform, "Space", "Ascend");
        CreateControlLine(controlsPanelGO.transform, "M",     "Expand map");


        // gap before the goal text
        var spacer = new GameObject("Spacer");
        spacer.transform.SetParent(controlsPanelGO.transform, false);
        spacer.AddComponent<RectTransform>();
        spacer.AddComponent<LayoutElement>().preferredHeight = 12f;

        // motivational goal text at the bottom
        CreateSimpleTextLine(controlsPanelGO.transform, goalText,
            goalFontSize, goalColor, FontStyles.Italic, TextAlignmentOptions.Left);

        controlsPanelGO.SetActive(false); // hidden by default

        // build persistent hint on its own canvas
        BuildPersistentHint();
    }

    void BuildPersistentHint()
    {
        // separate canvas so the main overlay's alpha=0 doesn't hide this
        var hintCanvasGO = new GameObject("_PersistentTabHintCanvas");
        hintCanvasGO.transform.SetParent(transform, false);

        var hintCanvas = hintCanvasGO.AddComponent<Canvas>();
        hintCanvas.renderMode  = RenderMode.ScreenSpaceOverlay;
        hintCanvas.sortingOrder = 189; // just below the controls overlay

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
        rect.anchoredPosition = new Vector2(20f, 210f);
        rect.sizeDelta = new Vector2(220f, 30f);

        // own canvas group for independent fade
        persistentHintCG = hintCanvasGO.AddComponent<CanvasGroup>();
        persistentHintCG.interactable   = false;
        persistentHintCG.blocksRaycasts = false;
        persistentHintCG.alpha          = 0f; // faded in later once gameplay starts

        // build the rich text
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

    // creates a single key for action line in the controls panel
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
        tmp.alignment = TextAlignmentOptions.Left;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.richText = true;
        tmp.characterSpacing = 4f;
        tmp.raycastTarget = false;

        ApplyDropShadow(tmp);

        var layoutElement = go.AddComponent<LayoutElement>();
        layoutElement.preferredHeight = controlsFontSize * 1.5f;
    }

    // creates a styled text line (used for goal text)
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

    // add a shadow for readability
    void ApplyDropShadow(TextMeshProUGUI tmp)
    {
        tmp.fontMaterial.EnableKeyword("UNDERLAY_ON");
        tmp.fontMaterial.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.35f));
        tmp.fontMaterial.SetFloat("_UnderlayOffsetX", 1f);
        tmp.fontMaterial.SetFloat("_UnderlayOffsetY", -1f);
        tmp.fontMaterial.SetFloat("_UnderlaySoftness", 0.3f);
    }
}
