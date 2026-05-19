using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Immersive gameplay tutorial. Cinematic, contextual prompts that
/// guide the player through controls one at a time.
///
/// Flow:
///   1. Scene fades in from black
///   2. Movement prompt:  WASD · Swim
///   3. Look prompt:      Mouse · Look around
///   4. Call prompt:      E · Call your pod
///   5. Navigation:       Follow the migration south
///   6. Tab hint:         Tab · View controls
///   7. Oxygen:           Surface for air (triggered by depth)
///
/// Each prompt appears centered with a subtle dark band behind it,
/// wide letter spacing, and smooth easing — matching the intro's tone.
///
/// Scene Setup:
///   Attach to GameManager. Auto-starts when GameState = Playing.
/// </summary>
public class GameplayPromptUI : MonoBehaviour
{
    public static GameplayPromptUI Instance { get; private set; }

    [Header("Timing")]
    [Tooltip("Seconds of black-to-clear scene fade when gameplay starts.")]
    public float sceneFadeIn = 1.0f;

    [Tooltip("Seconds after scene fade before the first prompt.")]
    public float firstPromptDelay = 0.5f;

    [Tooltip("Seconds between prompts.")]
    public float pauseBetweenPrompts = 1.5f;

    [Header("Prompt Animation")]
    public float promptFadeIn   = 1.0f;
    public float promptHold     = 3.5f;
    public float promptFadeOut  = 0.8f;

    [Header("Appearance")]
    public float keyFontSize    = 42f;
    public float actionFontSize = 34f;
    public float hintFontSize   = 26f;
    public float letterSpacing  = 8f;

    public Color keyColor       = new Color(1f, 1f, 1f, 0.95f);
    public Color separatorColor = new Color(1f, 1f, 1f, 0.25f);
    public Color actionColor    = new Color(0.75f, 0.88f, 1f, 0.7f);
    public Color narrativeColor = new Color(0.75f, 0.88f, 1f, 0.55f);
    public Color bandColor      = new Color(0f, 0f, 0f, 0f);

    // ── State tracking ─────────────────────────────────────────────────────────

    bool callShown;
    bool oxygenShown;
    bool gameplayStarted;

    // ── UI references ──────────────────────────────────────────────────────────

    Canvas          canvas;
    CanvasGroup     sceneOverlayGroup;    // full-screen black for scene fade
    Image           sceneOverlayImage;
    CanvasGroup     promptGroup;          // the prompt text area
    TextMeshProUGUI promptTMP;
    Image           bandImage;
    Coroutine       activePrompt;
    Coroutine       tutorialRoutine;

    // ── Lifecycle ──────────────────────────────────────────────────────────────

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        BuildUI();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        Debug.Log("[GameplayPromptUI] Start() called — waiting for Playing state...");
        StartCoroutine(WaitForGameplayThenStart());
    }

    IEnumerator WaitForGameplayThenStart()
    {
        while (GameManager.Instance == null || GameManager.Instance.state != GameState.Playing)
            yield return null;

        Debug.Log("[GameplayPromptUI] Playing state detected — starting tutorial.");
        BeginTutorial();
    }

    void BeginTutorial()
    {
        if (gameplayStarted) return;
        gameplayStarted = true;
        Debug.Log("[GameplayPromptUI] Tutorial sequence starting.");
        tutorialRoutine = StartCoroutine(TutorialSequence());
    }

    // ── Tutorial sequence ──────────────────────────────────────────────────────

    IEnumerator TutorialSequence()
    {
        // Phase 1: Fade scene in from black
        sceneOverlayGroup.alpha = 1f;
        yield return FadeCanvasGroup(sceneOverlayGroup, 1f, 0f, sceneFadeIn);
        sceneOverlayImage.raycastTarget = false;

        yield return new WaitForSeconds(firstPromptDelay);

        // Phase 2: Movement
        yield return ShowPrompt(FormatKey("WASD") + FormatAction("Swim"));
        yield return new WaitForSeconds(pauseBetweenPrompts);

        // Phase 3: Look
        yield return ShowPrompt(FormatKey("Mouse") + FormatAction("Look around"));
        yield return new WaitForSeconds(pauseBetweenPrompts);

        // Phase 4: Call
        if (!callShown)
        {
            callShown = true;
            yield return ShowPrompt(FormatKey("E") + FormatAction("Call your pod"));
            yield return new WaitForSeconds(pauseBetweenPrompts);
        }

        // Phase 5: Navigation (narrative style — no key)
        yield return ShowNarrative("Follow the migration south");
        yield return new WaitForSeconds(pauseBetweenPrompts * 1.5f);

        // Phase 6: Tab hint (smaller, subtler)
        yield return ShowHint(FormatHintKey("Press ", "Tab", " to view controls"));
    }

    // ── Public API for external triggers ───────────────────────────────────────

    public void ShowCallPrompt()
    {
        if (callShown) return;
        callShown = true;
        if (activePrompt != null) StopCoroutine(activePrompt);
        activePrompt = StartCoroutine(
            ShowPrompt(FormatKey("E") + FormatAction("Call your pod")));
    }

    public void ShowOxygenPrompt()
    {
        if (oxygenShown) return;
        oxygenShown = true;
        if (activePrompt != null) StopCoroutine(activePrompt);
        activePrompt = StartCoroutine(ShowNarrative("Surface for air"));
    }

    // ── Rich text formatting ───────────────────────────────────────────────────

    string FormatKey(string key)
    {
        string hex = ColorUtility.ToHtmlStringRGBA(keyColor);
        return $"<color=#{hex}><b>{key}</b></color>";
    }

    string FormatAction(string action)
    {
        string sepHex = ColorUtility.ToHtmlStringRGBA(separatorColor);
        string actHex = ColorUtility.ToHtmlStringRGBA(actionColor);
        return $"  <color=#{sepHex}>\u00B7</color>  <color=#{actHex}>{action}</color>";
    }

    string FormatHintKey(string prefix, string key, string suffix)
    {
        string keyHex = ColorUtility.ToHtmlStringRGBA(keyColor);
        string actHex = ColorUtility.ToHtmlStringRGBA(actionColor);
        return $"<color=#{actHex}>{prefix}</color><color=#{keyHex}><b>{key}</b></color><color=#{actHex}>{suffix}</color>";
    }

    // ── Prompt display ─────────────────────────────────────────────────────────

    IEnumerator ShowPrompt(string richText)
    {
        if (promptTMP == null || bandImage == null) yield break;
        promptTMP.fontSize = keyFontSize;
        promptTMP.text = richText;
        promptTMP.characterSpacing = letterSpacing;
        bandImage.gameObject.SetActive(true);

        activePrompt = StartCoroutine(AnimateBand(true));
        yield return FadeCanvasGroup(promptGroup, 0f, 1f, promptFadeIn);
        yield return new WaitForSeconds(promptHold);
        yield return FadeCanvasGroup(promptGroup, 1f, 0f, promptFadeOut);
        StartCoroutine(AnimateBand(false));
        activePrompt = null;
    }

    IEnumerator ShowNarrative(string text)
    {
        if (promptTMP == null || bandImage == null) yield break;
        string hex = ColorUtility.ToHtmlStringRGBA(narrativeColor);
        promptTMP.fontSize = actionFontSize;
        promptTMP.text = $"<color=#{hex}><i>{text}</i></color>";
        promptTMP.characterSpacing = letterSpacing + 2f;
        bandImage.gameObject.SetActive(true);

        activePrompt = StartCoroutine(AnimateBand(true));
        yield return FadeCanvasGroup(promptGroup, 0f, 1f, promptFadeIn * 1.2f);
        yield return new WaitForSeconds(promptHold * 1.2f);
        yield return FadeCanvasGroup(promptGroup, 1f, 0f, promptFadeOut);
        StartCoroutine(AnimateBand(false));
        activePrompt = null;
    }

    IEnumerator ShowHint(string richText)
    {
        if (promptTMP == null || bandImage == null) yield break;
        promptTMP.fontSize = hintFontSize;
        promptTMP.text = richText;
        promptTMP.characterSpacing = letterSpacing;
        bandImage.gameObject.SetActive(false); // no band for hint

        activePrompt = StartCoroutine(AnimateBand(false));
        yield return FadeCanvasGroup(promptGroup, 0f, 0.6f, promptFadeIn);
        yield return new WaitForSeconds(promptHold * 0.8f);
        yield return FadeCanvasGroup(promptGroup, 0.6f, 0f, promptFadeOut);
        activePrompt = null;
    }

    // ── Animation helpers ──────────────────────────────────────────────────────

    IEnumerator FadeCanvasGroup(CanvasGroup cg, float from, float to, float dur)
    {
        float t = 0f;
        while (t < dur)
        {
            if (cg == null) yield break;
            t += Time.deltaTime;
            float n = Mathf.Clamp01(t / dur);
            float e = to > from ? EaseOutCubic(n) : EaseInCubic(n);
            cg.alpha = Mathf.Lerp(from, to, e);
            yield return null;
        }
        if (cg != null) cg.alpha = to;
    }

    IEnumerator AnimateBand(bool show)
    {
        if (bandImage == null) yield break;
        float target = show ? bandColor.a : 0f;
        float start  = bandImage.color.a;
        float dur    = show ? promptFadeIn : promptFadeOut;
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float a = Mathf.Lerp(start, target, Mathf.Clamp01(t / dur));
            bandImage.color = new Color(bandColor.r, bandColor.g, bandColor.b, a);
            yield return null;
        }
        bandImage.color = new Color(bandColor.r, bandColor.g, bandColor.b, target);
    }

    static float EaseOutCubic(float x) => 1f - Mathf.Pow(1f - x, 3f);
    static float EaseInCubic(float x)  => x * x * x;

    // ── UI construction ────────────────────────────────────────────────────────

    void BuildUI()
    {
        var canvasGO = new GameObject("_TutorialCanvas", typeof(RectTransform));
        // Do NOT parent to transform (GameManager) so it gets destroyed on scene load!

        canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;  // above HUD, below menus

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode        = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight  = 0.5f;

        // ── Scene fade overlay (full-screen black) ──
        var overlayGO = new GameObject("SceneFadeOverlay");
        overlayGO.transform.SetParent(canvasGO.transform, false);

        sceneOverlayImage = overlayGO.AddComponent<Image>();
        sceneOverlayImage.color = new Color(0.02f, 0.04f, 0.07f, 1f);
        sceneOverlayImage.raycastTarget = true; // blocks input during fade

        sceneOverlayGroup = overlayGO.AddComponent<CanvasGroup>();
        sceneOverlayGroup.alpha = 0f;  // starts transparent — tutorial sets to 1 then fades

        var overlayRect = overlayGO.GetComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = new Vector2(-20f, -20f);
        overlayRect.offsetMax = new Vector2( 20f,  20f);

        // ── Dark gradient band behind prompts ──
        var bandGO = new GameObject("PromptBand");
        bandGO.transform.SetParent(canvasGO.transform, false);

        bandImage = bandGO.AddComponent<Image>();
        bandImage.color = new Color(bandColor.r, bandColor.g, bandColor.b, 0f);
        bandImage.raycastTarget = false;

        var bandRect = bandGO.GetComponent<RectTransform>();
        bandRect.anchorMin = new Vector2(0f, 0.24f);
        bandRect.anchorMax = new Vector2(1f, 0.36f);
        bandRect.offsetMin = Vector2.zero;
        bandRect.offsetMax = Vector2.zero;

        // ── Prompt text container ──
        var promptContainerGO = new GameObject("PromptContainer", typeof(RectTransform));
        promptContainerGO.transform.SetParent(canvasGO.transform, false);

        promptGroup = promptContainerGO.AddComponent<CanvasGroup>();
        promptGroup.alpha = 0f;

        var containerRect = promptContainerGO.GetComponent<RectTransform>();
        containerRect.anchorMin = new Vector2(0f, 0.26f);
        containerRect.anchorMax = new Vector2(1f, 0.34f);
        containerRect.offsetMin = Vector2.zero;
        containerRect.offsetMax = Vector2.zero;

        // ── Prompt text ──
        var textGO = new GameObject("PromptText");
        textGO.transform.SetParent(promptContainerGO.transform, false);

        promptTMP = textGO.AddComponent<TextMeshProUGUI>();
        promptTMP.text      = "";
        promptTMP.fontSize  = keyFontSize;
        promptTMP.color     = keyColor;
        promptTMP.alignment = TextAlignmentOptions.Center;
        promptTMP.fontStyle = FontStyles.Normal;
        promptTMP.characterSpacing   = letterSpacing;
        promptTMP.textWrappingMode   = TextWrappingModes.NoWrap;
        promptTMP.richText           = true;
        promptTMP.raycastTarget      = false;

        // Drop shadow
        promptTMP.fontMaterial.EnableKeyword("UNDERLAY_ON");
        promptTMP.fontMaterial.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.4f));
        promptTMP.fontMaterial.SetFloat("_UnderlayOffsetX", 1f);
        promptTMP.fontMaterial.SetFloat("_UnderlayOffsetY", -1f);
        promptTMP.fontMaterial.SetFloat("_UnderlaySoftness", 0.4f);

        var textRect = textGO.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
    }
}
