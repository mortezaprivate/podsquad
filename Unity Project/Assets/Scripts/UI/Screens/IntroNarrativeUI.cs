using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Cinematic intro narrative for the standalone intro scene.
/// Displays text lines that fade in/out over a dark backdrop, then
/// loads the gameplay scene.
///
/// Scene Setup:
///   Same GameObject as TitleScreenUI. Start DISABLED — TitleScreenUI enables it.
/// </summary>
public class IntroNarrativeUI : MonoBehaviour
{
    [Header("Narrative Lines")]
    [TextArea(1, 3)]
    public string[] narrativeLines = new string[]
    {
        "Every year, whales travel thousands of kilometres across the ocean.",
        "They rely on sound to navigate, communicate, and stay together.",
        "But the ocean is changing.",
        "Human activity is disrupting communication.",
        "Follow the migration south to ensure the survival of the next generation.",
        "Your migration begins."
    };

    [Header("Gameplay Scene")]
    [Tooltip("Build index of the gameplay scene to load after the intro.")]
    public int gameplaySceneIndex = 1;

    [Header("Timing")]
    public float lineFadeIn    = 1.2f;
    public float lineHold     = 2.5f;
    public float lineFadeOut  = 0.8f;
    public float linePause    = 0.6f;
    public float sceneTransitionFade = 1.5f;

    [Header("Appearance")]
    public float textFontSize      = 38f;
    public float textLetterSpacing = 6f;
    public Color textColor         = Color.white;
    public Color bgColor           = new Color(0.02f, 0.04f, 0.07f, 1f);

    [Header("Audio (Optional)")]
    [SerializeField] AudioClip whaleCallClip;
    [SerializeField] float whaleCallVolume = 0.25f;
    [SerializeField] AudioClip disruptionClip;
    [SerializeField] float disruptionVolume = 0.15f;

    Canvas          canvas;
    CanvasGroup     canvasGroup;
    Image           overlayImage;
    TextMeshProUGUI lineTMP;
    CanvasGroup     textCanvasGroup;

    public void BeginSequence()
    {
        Debug.Log("[IntroNarrativeUI] BeginSequence called.");
        BuildUI();
        StartCoroutine(PlayNarrative());
    }

    IEnumerator PlayNarrative()
    {
        canvasGroup.alpha     = 1f;
        overlayImage.color    = bgColor;
        textCanvasGroup.alpha = 0f;

        for (int i = 0; i < narrativeLines.Length; i++)
        {
            TriggerAudioCue(i);
            lineTMP.text = narrativeLines[i];
            yield return FadeText(0f, 1f, lineFadeIn);
            yield return new WaitForSeconds(lineHold);
            yield return FadeText(1f, 0f, lineFadeOut);
            if (i < narrativeLines.Length - 1)
                yield return new WaitForSeconds(linePause);
        }

        // Hold briefly then load gameplay — keep overlay solid (no blank flash)
        yield return new WaitForSeconds(1.0f);
        SceneManager.LoadScene(gameplaySceneIndex);
    }

    void TriggerAudioCue(int i)
    {
        if (i == 1 && whaleCallClip != null)
            PlayClip(whaleCallClip, whaleCallVolume);
        if (i == 2 && disruptionClip != null)
            PlayClip(disruptionClip, disruptionVolume);
    }

    void PlayClip(AudioClip clip, float vol)
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        AudioSource.PlayClipAtPoint(clip, cam.transform.position, vol);
    }

    IEnumerator FadeText(float from, float to, float dur)
    {
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float n = Mathf.Clamp01(t / dur);
            float e = to > from ? EaseOutCubic(n) : EaseInCubic(n);
            textCanvasGroup.alpha = Mathf.Lerp(from, to, e);
            yield return null;
        }
        textCanvasGroup.alpha = to;
    }

    static float EaseOutCubic(float x) => 1f - Mathf.Pow(1f - x, 3f);
    static float EaseInCubic(float x)  => x * x * x;

    void BuildUI()
    {
        var canvasGO = new GameObject("_IntroNarrativeCanvas");
        canvasGO.transform.SetParent(transform, false);

        canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 250;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode        = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight  = 0.5f;

        canvasGroup = canvasGO.AddComponent<CanvasGroup>();
        canvasGroup.interactable   = false;
        canvasGroup.blocksRaycasts = false;

        // Full-screen background overlay
        var overlayGO = new GameObject("Overlay");
        overlayGO.transform.SetParent(canvasGO.transform, false);
        overlayImage = overlayGO.AddComponent<Image>();
        overlayImage.color = bgColor;
        overlayImage.raycastTarget = false;
        var oRect = overlayGO.GetComponent<RectTransform>();
        oRect.anchorMin = Vector2.zero;
        oRect.anchorMax = Vector2.one;
        oRect.offsetMin = Vector2.zero;
        oRect.offsetMax = Vector2.zero;

        // Text container
        var textGO = new GameObject("TextContainer");
        textGO.transform.SetParent(canvasGO.transform, false);
        textCanvasGroup = textGO.AddComponent<CanvasGroup>();
        textCanvasGroup.alpha = 0f;
        var tcRect = textGO.AddComponent<RectTransform>();
        tcRect.anchorMin = new Vector2(0.1f, 0.3f);
        tcRect.anchorMax = new Vector2(0.9f, 0.7f);
        tcRect.offsetMin = Vector2.zero;
        tcRect.offsetMax = Vector2.zero;

        // Narrative text
        var lineGO = new GameObject("NarrativeText");
        lineGO.transform.SetParent(textGO.transform, false);
        lineTMP = lineGO.AddComponent<TextMeshProUGUI>();
        lineTMP.text      = "";
        lineTMP.fontSize  = textFontSize;
        lineTMP.color     = textColor;
        lineTMP.alignment = TextAlignmentOptions.Center;
        lineTMP.fontStyle = FontStyles.Normal;
        lineTMP.characterSpacing   = textLetterSpacing;
        lineTMP.textWrappingMode   = TextWrappingModes.Normal;
        lineTMP.raycastTarget      = false;

        // Drop shadow
        lineTMP.fontMaterial.EnableKeyword("UNDERLAY_ON");
        lineTMP.fontMaterial.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.35f));
        lineTMP.fontMaterial.SetFloat("_UnderlayOffsetX", 1f);
        lineTMP.fontMaterial.SetFloat("_UnderlayOffsetY", -1f);
        lineTMP.fontMaterial.SetFloat("_UnderlaySoftness", 0.3f);

        var lRect = lineGO.GetComponent<RectTransform>();
        lRect.anchorMin = Vector2.zero;
        lRect.anchorMax = Vector2.one;
        lRect.offsetMin = Vector2.zero;
        lRect.offsetMax = Vector2.zero;

        // Skip prompt in bottom right
        var skipGO = new GameObject("SkipPrompt");
        skipGO.transform.SetParent(canvasGO.transform, false);
        
        var skipTMP = skipGO.AddComponent<TextMeshProUGUI>();
        skipTMP.text      = "[Tab] Skip";
        skipTMP.fontSize  = 20f;
        skipTMP.color     = new Color(1f, 1f, 1f, 0.4f); // subtle
        skipTMP.alignment = TextAlignmentOptions.Right;
        
        var skipRect = skipGO.GetComponent<RectTransform>();
        skipRect.anchorMin = new Vector2(0.7f, 0.05f);
        skipRect.anchorMax = new Vector2(0.95f, 0.1f);
        skipRect.offsetMin = Vector2.zero;
        skipRect.offsetMax = Vector2.zero;
    }

    void Update()
    {
        if (Keyboard.current == null) return;

        if (Keyboard.current.tabKey.wasPressedThisFrame)
        {
            Debug.Log("[IntroNarrativeUI] Tab pressed! Skipping introduction.");
            StopAllCoroutines();
            SceneManager.LoadScene(gameplaySceneIndex);
        }
    }
}
