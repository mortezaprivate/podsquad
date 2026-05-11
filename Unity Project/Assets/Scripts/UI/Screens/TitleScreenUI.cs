using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Atmospheric title screen for the standalone intro scene.
/// Dark ocean backdrop, "PODSQUAD" title, "Press Space to begin" prompt.
///
/// Scene Setup:
///   1. Create a new scene called "IntroScene"
///   2. Add an empty GameObject, attach TitleScreenUI + IntroNarrativeUI (disabled)
///   3. Wire the IntroNarrativeUI reference on TitleScreenUI
///   4. In Build Settings: IntroScene = index 0, SampleScene = index 1
///
/// No camera needed — the script creates its own.
/// </summary>
public class TitleScreenUI : MonoBehaviour
{
    [Header("References")]
    [Tooltip("IntroNarrativeUI component to activate after the title fades out.")]
    public IntroNarrativeUI introNarrative;

    [Header("Audio")]
    [SerializeField] AudioClip ambientOceanLoop;
    [SerializeField] float ambientVolume = 0.3f;

    [Header("Timing")]
    public float fadeOutDuration = 1.5f;
    public float promptDelay = 1.5f;

    [Header("Appearance")]
    public float titleFontSize    = 112f;
    public float subtitleFontSize = 32f;
    public float promptFontSize   = 22f;
    public float titleLetterSpacing = 24f;

    public Color bgColor       = new Color(0.02f, 0.04f, 0.07f, 1f);
    public Color titleColor    = Color.white;
    public Color subtitleColor = new Color(0.75f, 0.88f, 1f, 0.65f);
    public Color promptColor   = new Color(1f, 1f, 1f, 0.4f);

    [Header("Prompt Pulse")]
    public float pulseSpeed = 2f;
    public float pulseMin   = 0.2f;
    public float pulseMax   = 0.5f;

    // ── Private ────────────────────────────────────────────────────────────────

    Canvas          canvas;
    CanvasGroup     canvasGroup;
    TextMeshProUGUI promptTMP;
    AudioSource     ambientSource;
    bool            transitioning;
    bool            promptVisible;

    // ── Lifecycle ──────────────────────────────────────────────────────────────

    void Awake()
    {
        // Configure camera — use existing or create one
        Camera cam = Camera.main;
        if (cam == null)
        {
            var camGO = new GameObject("IntroCamera");
            cam = camGO.AddComponent<Camera>();
            cam.tag = "MainCamera";
            camGO.AddComponent<AudioListener>();
        }
        cam.clearFlags      = CameraClearFlags.SolidColor;
        cam.backgroundColor = bgColor;

        BuildUI();
        canvasGroup.alpha = 1f;

        Cursor.visible   = false;
        Cursor.lockState = CursorLockMode.Locked;
        Time.timeScale   = 0f;

        // Ambient audio
        if (ambientOceanLoop != null)
        {
            ambientSource = gameObject.AddComponent<AudioSource>();
            ambientSource.clip   = ambientOceanLoop;
            ambientSource.loop   = true;
            ambientSource.volume = ambientVolume;
            ambientSource.playOnAwake = false;
            ambientSource.Play();
        }

        StartCoroutine(ShowPromptAfterDelay());
    }

    void Update()
    {
        if (transitioning) return;

        // Gentle alpha pulse on prompt
        if (promptVisible && promptTMP != null)
        {
            float t = (Mathf.Sin(Time.unscaledTime * pulseSpeed) + 1f) * 0.5f;
            promptTMP.color = new Color(promptColor.r, promptColor.g, promptColor.b,
                Mathf.Lerp(pulseMin, pulseMax, t));
        }

        // Space or Enter to begin
        if (Keyboard.current == null) return;
        if (Keyboard.current.spaceKey.wasPressedThisFrame ||
            Keyboard.current.enterKey.wasPressedThisFrame)
        {
            transitioning = true;
            StartCoroutine(FadeOutAndTransition());
        }
    }

    // ── Transition ─────────────────────────────────────────────────────────────

    IEnumerator ShowPromptAfterDelay()
    {
        float waited = 0f;
        while (waited < promptDelay)
        {
            waited += Time.unscaledDeltaTime;
            yield return null;
        }
        promptVisible = true;
    }

    IEnumerator FadeOutAndTransition()
    {
        // Fade the title out first
        float t = 0f;
        while (t < fadeOutDuration)
        {
            t += Time.unscaledDeltaTime;
            canvasGroup.alpha = 1f - EaseInCubic(Mathf.Clamp01(t / fadeOutDuration));
            yield return null;
        }
        canvasGroup.alpha = 0f;

        Time.timeScale = 1f;

        // Title is gone — now start the narrative
        if (introNarrative != null)
        {
            introNarrative.enabled = true;
            introNarrative.BeginSequence();
        }

        // Clean up title
        if (canvas != null)
            Destroy(canvas.gameObject);
        Destroy(this);
    }

    static float EaseInCubic(float x) => x * x * x;

    // ── UI construction ────────────────────────────────────────────────────────

    void BuildUI()
    {
        var canvasGO = new GameObject("_TitleScreenCanvas");
        canvasGO.transform.SetParent(transform, false);

        canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode  = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 300;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode        = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight  = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();

        canvasGroup = canvasGO.AddComponent<CanvasGroup>();
        canvasGroup.interactable   = false;
        canvasGroup.blocksRaycasts = false;

        // Background
        var bgGO = new GameObject("Background");
        bgGO.transform.SetParent(canvasGO.transform, false);
        var bgImage = bgGO.AddComponent<Image>();
        bgImage.color = bgColor;
        bgImage.raycastTarget = false;
        var bgRect = bgGO.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        // Centre container
        var containerGO = new GameObject("CentreContainer");
        containerGO.transform.SetParent(canvasGO.transform, false);
        var containerRect = containerGO.AddComponent<RectTransform>();
        containerRect.anchorMin = new Vector2(0.5f, 0.5f);
        containerRect.anchorMax = new Vector2(0.5f, 0.5f);
        containerRect.pivot     = new Vector2(0.5f, 0.5f);
        containerRect.anchoredPosition = new Vector2(0f, 30f);
        containerRect.sizeDelta = new Vector2(800f, 500f);

        var layout = containerGO.AddComponent<VerticalLayoutGroup>();
        layout.childAlignment         = TextAnchor.MiddleCenter;
        layout.spacing                = 20f;
        layout.childControlWidth      = true;
        layout.childControlHeight     = true;
        layout.childForceExpandWidth  = true;
        layout.childForceExpandHeight = false;

        // Title
        var titleGO = CreateText(containerGO.transform, "PODSQUAD",
            titleFontSize, titleColor, FontStyles.Bold);
        var titleTMP = titleGO.GetComponent<TextMeshProUGUI>();
        titleTMP.characterSpacing = titleLetterSpacing;
        titleTMP.textWrappingMode = TextWrappingModes.NoWrap;
        ApplyDropShadow(titleTMP);
        titleGO.AddComponent<LayoutElement>().preferredHeight = titleFontSize * 1.6f;

        // Subtitle
        var subtitleGO = CreateText(containerGO.transform, "A whale migration",
            subtitleFontSize, subtitleColor, FontStyles.Italic);
        subtitleGO.GetComponent<TextMeshProUGUI>().characterSpacing = 8f;
        ApplyDropShadow(subtitleGO.GetComponent<TextMeshProUGUI>());
        subtitleGO.AddComponent<LayoutElement>().preferredHeight = subtitleFontSize * 1.6f;

        // Spacer
        var spacer = new GameObject("Spacer");
        spacer.transform.SetParent(containerGO.transform, false);
        spacer.AddComponent<RectTransform>();
        spacer.AddComponent<LayoutElement>().preferredHeight = 80f;

        // Prompt
        var promptGO = CreateText(containerGO.transform, "Press  Space  to begin",
            promptFontSize, new Color(promptColor.r, promptColor.g, promptColor.b, 0f),
            FontStyles.Normal);
        promptTMP = promptGO.GetComponent<TextMeshProUGUI>();
        promptTMP.characterSpacing = 6f;
        promptTMP.textWrappingMode = TextWrappingModes.NoWrap;
        promptGO.AddComponent<LayoutElement>().preferredHeight = promptFontSize * 1.5f;
    }

    GameObject CreateText(Transform parent, string text, float fontSize,
        Color color, FontStyles style)
    {
        var go = new GameObject("Text");
        go.transform.SetParent(parent, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text      = text;
        tmp.fontSize  = fontSize;
        tmp.color     = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontStyle = style;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.raycastTarget = false;
        return go;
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
