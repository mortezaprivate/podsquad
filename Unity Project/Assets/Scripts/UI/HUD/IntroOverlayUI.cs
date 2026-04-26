using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Persistent controls overlay that shows control hints and a goal message.
/// Auto-shows on start, toggleable via a keyboard key (default: Tab).
/// Positioned on the right side of the screen, slightly below centre.
///
/// Scene Setup:
///   Attach this to any persistent GameObject (e.g. GameManager).
///   No Canvas or TextMeshPro setup needed — everything is created at runtime.
/// </summary>
public class IntroOverlayUI : MonoBehaviour
{
    [Header("Timing")]
    [Tooltip("Seconds to wait after Start() before the overlay first appears.")]
    public float initialDelay = 1.5f;

    [Tooltip("Seconds to fade in.")]
    public float fadeInDuration = 0.25f;

    [Tooltip("Seconds to fade out.")]
    public float fadeOutDuration = 0.15f;

    [Header("Toggle")]
    [Tooltip("Key to toggle the controls overlay on/off.")]
    public Key toggleKey = Key.Tab;

    [Header("Goal Text")]
    [Tooltip("The motivational goal line shown below the controls.")]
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
    bool        isVisible = false;
    Coroutine   fadeRoutine;

    // ── Lifecycle ──────────────────────────────────────────────────────────────

    void Start()
    {
        BuildUI();
        canvasGroup.alpha = 0f;
        isVisible = false;

        StartCoroutine(AutoShowAfterDelay());
    }

    void Update()
    {
        if (Keyboard.current == null) return;

        if (Keyboard.current.tabKey.wasPressedThisFrame)
        {
            if (isVisible)
                Hide();
            else
                Show();
        }
    }

    // ── Show / Hide ────────────────────────────────────────────────────────────

    public void Show()
    {
        if (isVisible) return;
        isVisible = true;

        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeTo(1f, fadeInDuration));
    }

    public void Hide()
    {
        if (!isVisible) return;
        isVisible = false;

        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeTo(0f, fadeOutDuration));
    }

    // ── Animation ──────────────────────────────────────────────────────────────

    IEnumerator AutoShowAfterDelay()
    {
        yield return new WaitForSeconds(initialDelay);
        Show();
    }

    IEnumerator FadeTo(float targetAlpha, float duration)
    {
        float startAlpha = canvasGroup.alpha;
        float t = 0f;

        while (t < duration)
        {
            t += Time.deltaTime;
            float normalised = Mathf.Clamp01(t / duration);
            float eased = targetAlpha > startAlpha
                ? EaseOutCubic(normalised)
                : EaseInCubic(normalised);
            canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, eased);
            yield return null;
        }
        canvasGroup.alpha = targetAlpha;
        fadeRoutine = null;
    }

    // ── Easing ─────────────────────────────────────────────────────────────────

    static float EaseOutCubic(float x) => 1f - Mathf.Pow(1f - x, 3f);
    static float EaseInCubic(float x)  => x * x * x;

    // ── UI construction ────────────────────────────────────────────────────────

    void BuildUI()
    {
        // ── Canvas ──
        var canvasGO = new GameObject("_IntroOverlayCanvas");
        canvasGO.transform.SetParent(transform, false);

        canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 190;   // below BiomeTitleUI (200) so title shows on top

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();

        canvasGroup = canvasGO.AddComponent<CanvasGroup>();
        canvasGroup.interactable   = false;
        canvasGroup.blocksRaycasts = false;

        // ── Container — right side, slightly below centre ──
        var containerGO = new GameObject("Container");
        containerGO.transform.SetParent(canvasGO.transform, false);

        var containerRect = containerGO.AddComponent<RectTransform>();
        // Anchor to right-centre, offset slightly downward
        containerRect.anchorMin = new Vector2(1f, 0.5f);
        containerRect.anchorMax = new Vector2(1f, 0.5f);
        containerRect.pivot     = new Vector2(1f, 0.5f);
        containerRect.anchoredPosition = new Vector2(-60f, -60f);   // 60px from right, 60px below centre
        containerRect.sizeDelta = new Vector2(350f, 400f);

        // Use a VerticalLayoutGroup to stack control lines + goal
        var layout = containerGO.AddComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.UpperRight;
        layout.spacing = 4f;
        layout.childControlWidth  = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth  = true;
        layout.childForceExpandHeight = false;

        // ── Control lines ──
        string[][] controls = new string[][]
        {
            new[] { "WASD", "Swim" },
            new[] { "Space", "Surface" },
            new[] { "Ctrl", "Dive" },
            new[] { "Shift", "Sprint" },
            new[] { "E", "Sing" },
        };

        foreach (var pair in controls)
        {
            CreateControlLine(containerGO.transform, pair[0], pair[1]);
        }

        // ── Spacer ──
        var spacerGO = new GameObject("Spacer");
        spacerGO.transform.SetParent(containerGO.transform, false);
        spacerGO.AddComponent<RectTransform>();
        var spacerLayout = spacerGO.AddComponent<LayoutElement>();
        spacerLayout.minHeight = 24f;
        spacerLayout.preferredHeight = 24f;

        // ── Goal text ──
        CreateSimpleTextLine(containerGO.transform, goalText, goalFontSize, goalColor,
                             FontStyles.Italic, TextAlignmentOptions.Right);

        // ── Toggle hint ──
        CreateSimpleTextLine(containerGO.transform, "[Tab] Toggle",
                             controlsFontSize * 0.7f,
                             new Color(1f, 1f, 1f, 0.3f),
                             FontStyles.Normal, TextAlignmentOptions.Right);
    }

    /// <summary>
    /// Creates a formatted control line with the key highlighted differently from the action.
    /// Uses TMP rich text for the "KEY  —  Action" format.
    /// </summary>
    void CreateControlLine(Transform parent, string key, string action)
    {
        var go = new GameObject("Control");
        go.transform.SetParent(parent, false);

        var tmp = go.AddComponent<TextMeshProUGUI>();
        // Rich text: key in bold white, dash dimmed, action lighter
        string keyHex    = ColorUtility.ToHtmlStringRGBA(keyColor);
        string dashHex   = ColorUtility.ToHtmlStringRGBA(dashColor);
        string actionHex = ColorUtility.ToHtmlStringRGBA(actionColor);

        tmp.text = $"<color=#{keyHex}><b>{key}</b></color>  " +
                   $"<color=#{dashHex}>—</color>  " +
                   $"<color=#{actionHex}>{action}</color>";
        tmp.fontSize  = controlsFontSize;
        tmp.alignment = TextAlignmentOptions.Right;
        tmp.enableWordWrapping = false;
        tmp.richText = true;
        tmp.characterSpacing = 4f;

        // Drop shadow for readability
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
        tmp.enableWordWrapping = true;

        ApplyDropShadow(tmp);

        var layoutElement = go.AddComponent<LayoutElement>();
        layoutElement.preferredHeight = fontSize * 1.5f;
    }

    void ApplyDropShadow(TextMeshProUGUI tmp)
    {
        tmp.fontMaterial.EnableKeyword("UNDERLAY_ON");
        tmp.fontMaterial.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.3f));
        tmp.fontMaterial.SetFloat("_UnderlayOffsetX", 0.8f);
        tmp.fontMaterial.SetFloat("_UnderlayOffsetY", -0.8f);
        tmp.fontMaterial.SetFloat("_UnderlaySoftness", 0.2f);
    }
}
