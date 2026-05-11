using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Reflective narrative failure screen. Replaces the traditional "Game Over"
/// with an atmospheric, emotionally resonant sequence:
///
///   1. Audio muffles, screen slowly darkens
///   2. "The journey ends here." fades in
///   3. Pause, then environmental message fades in
///   4. "Retry Migration" / "Return to Title" appear
///
/// Framing: consequence → reflection → choice
/// NOT: arcade punishment → retry
///
/// Scene Setup:
///   Attach to GameManager. The old prefab-based GameOverScreenUI can be removed.
///   This builds all UI in code. Called automatically via GameManager.SetState(GameOver).
/// </summary>
public class GameOverScreenUI : MonoBehaviour
{
    public static GameOverScreenUI Instance { get; private set; }

    [Header("Narrative Text")]
    [TextArea(1, 3)]
    public string primaryText = "The journey ends here.";
    [TextArea(1, 3)]
    public string environmentalText = "Human activity continues to disrupt whale communication\nand migration routes.";

    [Header("Scene Management")]
    [Tooltip("Build index of the gameplay scene to load on retry.")]
    public int gameplaySceneIndex = 1;

    [Header("Timing")]
    public float darkenDuration    = 5.0f;
    public float primaryDelay     = 1.5f;
    public float primaryFadeIn    = 1.5f;
    public float primaryHold      = 3.0f;
    public float envFadeIn        = 1.2f;
    public float envHold          = 2.0f;
    public float buttonsFadeIn    = 0.8f;

    [Header("Appearance")]
    public float primaryFontSize  = 42f;
    public float envFontSize      = 22f;
    public float buttonFontSize   = 22f;
    public float letterSpacing    = 8f;

    public Color overlayColor     = Color.black;
    public Color primaryColor     = Color.white;
    public Color envColor         = new Color(0.65f, 0.78f, 0.9f, 0.55f);
    public Color buttonTextColor  = new Color(1f, 1f, 1f, 0.5f);
    public Color buttonHoverColor = new Color(1f, 1f, 1f, 0.85f);

    [Header("Audio")]
    [SerializeField] AudioClip failureAmbience;
    [SerializeField] float ambienceVolume = 0.15f;

    // ── Private ────────────────────────────────────────────────────────────────

    Canvas          canvas;
    CanvasGroup     canvasGroup;
    Image           overlayImage;
    TextMeshProUGUI primaryTMP;
    TextMeshProUGUI envTMP;
    CanvasGroup     primaryGroup;
    CanvasGroup     envGroup;
    CanvasGroup     buttonsGroup;

    // ── Lifecycle ──────────────────────────────────────────────────────────────

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        Show();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ── Public API ─────────────────────────────────────────────────────────────

    bool isShowing;

    public void Show()
    {
        Debug.Log("[GameOverScreenUI] Show called. isShowing = " + isShowing);
        if (isShowing) return;
        isShowing = true;

        BuildUI();
        StartCoroutine(FailureSequence());
    }

    // ── The sequence ───────────────────────────────────────────────────────────

    IEnumerator FailureSequence()
    {
        Debug.Log("[GameOverScreenUI] FailureSequence started.");
        // Lock player
        LockPlayer(true);

        // Play quiet ambient if assigned
        if (failureAmbience != null)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = failureAmbience;
            source.loop = true;
            source.volume = ambienceVolume;
            source.Play();
        }

        // Muffle audio — lower the global volume gradually
        StartCoroutine(MuffleAudio());

        // Phase 1: Slowly darken the screen
        canvasGroup.alpha = 0f;
        yield return FadeCanvasGroup(canvasGroup, 0f, 1f, darkenDuration);
        Debug.Log("[GameOverScreenUI] Phase 1 complete: Screen darkened.");

        // Phase 2: Primary text fades in
        yield return new WaitForSecondsRealtime(primaryDelay);
        yield return FadeCanvasGroup(primaryGroup, 0f, 1f, primaryFadeIn);
        Debug.Log("[GameOverScreenUI] Phase 2 complete: Primary text faded in.");

        // Hold
        yield return new WaitForSecondsRealtime(primaryHold);

        // Phase 3: Environmental message
        yield return FadeCanvasGroup(envGroup, 0f, 1f, envFadeIn);
        Debug.Log("[GameOverScreenUI] Phase 3 complete: Environmental text faded in.");

        // Hold
        yield return new WaitForSecondsRealtime(envHold);

        // Phase 4: Buttons appear
        yield return FadeCanvasGroup(buttonsGroup, 0f, 1f, buttonsFadeIn);
        Debug.Log("[GameOverScreenUI] Phase 4 complete: Buttons visible.");

        // Enable interaction
        Time.timeScale = 0f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;
    }

    IEnumerator MuffleAudio()
    {
        float startVol = AudioListener.volume;
        float t = 0f;
        while (t < darkenDuration)
        {
            t += Time.unscaledDeltaTime;
            AudioListener.volume = Mathf.Lerp(startVol, 0.15f, Mathf.Clamp01(t / darkenDuration));
            yield return null;
        }
    }

    // ── Button callbacks ───────────────────────────────────────────────────────

    void OnRetryClicked()
    {
        Time.timeScale = 1f;
        AudioListener.volume = 1f;
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;

        isShowing = false; // Reset for next time!
        StopAllCoroutines(); // Stop the sequence so it doesn't try to access destroyed UI!

        if (GameManager.Instance != null)
            GameManager.Instance.SetState(GameState.Playing);

        SceneManager.LoadScene(gameplaySceneIndex);
    }

    void OnTitleClicked()
    {
        Time.timeScale = 1f;
        AudioListener.volume = 1f;
        isShowing = false; // Reset for next time!
        StopAllCoroutines();

        if (GameManager.Instance != null)
            GameManager.Instance.SetState(GameState.MainMenu);

        SceneManager.LoadScene(0); // intro scene
    }

    // ── Player locking ─────────────────────────────────────────────────────────

    void LockPlayer(bool locked)
    {
        GameObject whale = GameManager.Instance != null ? GameManager.Instance.playerWhale : null;
        if (whale == null)
        {
            var mov = FindFirstObjectByType<WhaleMovement>();
            if (mov != null) whale = mov.gameObject;
        }
        if (whale == null) return;

        var movement = whale.GetComponent<WhaleMovement>();
        if (movement != null) movement.movementLocked = locked;
        var input = whale.GetComponent<WhaleInput>();
        if (input != null) input.enabled = !locked;
    }

    // ── Animation ──────────────────────────────────────────────────────────────

    IEnumerator FadeCanvasGroup(CanvasGroup cg, float from, float to, float dur)
    {
        float t = 0f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float n = Mathf.Clamp01(t / dur);
            cg.alpha = Mathf.Lerp(from, to, to > from ? EaseOutCubic(n) : EaseInCubic(n));
            yield return null;
        }
        cg.alpha = to;
    }

    static float EaseOutCubic(float x) => 1f - Mathf.Pow(1f - x, 3f);
    static float EaseInCubic(float x)  => x * x * x;

    // ── UI construction ────────────────────────────────────────────────────────

    void BuildUI()
    {
        var canvasGO = new GameObject("_FailureCanvas", typeof(RectTransform));
        // Do NOT parent to transform (GameManager) so it gets destroyed on scene load!

        canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 400; // above everything

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode        = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight  = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();

        canvasGroup = canvasGO.AddComponent<CanvasGroup>();
        canvasGroup.alpha          = 0f;
        canvasGroup.interactable   = false;
        canvasGroup.blocksRaycasts = false;

        // ── Dark overlay ──
        var overlayGO = new GameObject("Overlay");
        overlayGO.transform.SetParent(canvasGO.transform, false);
        overlayImage = overlayGO.AddComponent<Image>();
        overlayImage.color = overlayColor;
        overlayImage.raycastTarget = false;
        StretchFull(overlayGO);

        // ── Centre container ──
        var containerGO = new GameObject("Container");
        containerGO.transform.SetParent(canvasGO.transform, false);
        var containerRect = containerGO.AddComponent<RectTransform>();
        containerRect.anchorMin = new Vector2(0.15f, 0.2f);
        containerRect.anchorMax = new Vector2(0.85f, 0.8f);
        containerRect.offsetMin = Vector2.zero;
        containerRect.offsetMax = Vector2.zero;

        // ── Primary text: "The journey ends here." ──
        var primaryGO = new GameObject("PrimaryText");
        primaryGO.transform.SetParent(containerGO.transform, false);

        primaryGroup = primaryGO.AddComponent<CanvasGroup>();
        primaryGroup.alpha = 0f;

        primaryTMP = primaryGO.AddComponent<TextMeshProUGUI>();
        primaryTMP.text      = string.IsNullOrWhiteSpace(primaryText) ? "The journey ends here." : primaryText;
        primaryTMP.fontSize  = primaryFontSize;
        primaryTMP.color     = primaryColor;
        primaryTMP.alignment = TextAlignmentOptions.Center;
        primaryTMP.fontStyle = FontStyles.Normal;
        primaryTMP.characterSpacing = letterSpacing;
        primaryTMP.textWrappingMode = TextWrappingModes.Normal;
        primaryTMP.raycastTarget = false;
        ApplyDropShadow(primaryTMP);

        var primaryRect = primaryGO.GetComponent<RectTransform>();
        primaryRect.anchorMin = new Vector2(0f, 0.55f);
        primaryRect.anchorMax = new Vector2(1f, 0.75f);
        primaryRect.offsetMin = Vector2.zero;
        primaryRect.offsetMax = Vector2.zero;

        // ── Environmental text ──
        var envGO = new GameObject("EnvironmentalText");
        envGO.transform.SetParent(containerGO.transform, false);

        envGroup = envGO.AddComponent<CanvasGroup>();
        envGroup.alpha = 0f;

        envTMP = envGO.AddComponent<TextMeshProUGUI>();
        envTMP.text      = string.IsNullOrWhiteSpace(environmentalText) ? "Human activity continues to disrupt whale communication\nand migration routes." : environmentalText;
        envTMP.fontSize  = envFontSize;
        envTMP.color     = envColor;
        envTMP.alignment = TextAlignmentOptions.Center;
        envTMP.fontStyle = FontStyles.Italic;
        envTMP.characterSpacing = 4f;
        envTMP.textWrappingMode = TextWrappingModes.Normal;
        envTMP.raycastTarget = false;

        var envRect = envGO.GetComponent<RectTransform>();
        envRect.anchorMin = new Vector2(0.1f, 0.38f);
        envRect.anchorMax = new Vector2(0.9f, 0.55f);
        envRect.offsetMin = Vector2.zero;
        envRect.offsetMax = Vector2.zero;

        // ── Buttons container ──
        var buttonsGO = new GameObject("Buttons", typeof(RectTransform));
        buttonsGO.transform.SetParent(containerGO.transform, false);

        buttonsGroup = buttonsGO.AddComponent<CanvasGroup>();
        buttonsGroup.alpha = 0f;

        var buttonsRect = buttonsGO.GetComponent<RectTransform>();
        buttonsRect.anchorMin = new Vector2(0.2f, 0.12f);
        buttonsRect.anchorMax = new Vector2(0.8f, 0.32f);
        buttonsRect.offsetMin = Vector2.zero;
        buttonsRect.offsetMax = Vector2.zero;

        var buttonsLayout = buttonsGO.AddComponent<VerticalLayoutGroup>();
        buttonsLayout.childAlignment         = TextAnchor.MiddleCenter;
        buttonsLayout.spacing                = 12f;
        buttonsLayout.childControlWidth      = true;
        buttonsLayout.childControlHeight     = true;
        buttonsLayout.childForceExpandWidth  = true;
        buttonsLayout.childForceExpandHeight = false;

        // Retry prompt
        CreateTextPrompt(buttonsGO.transform, "[R]  Retry Migration");

        // Spacer
        var spacer = new GameObject("Spacer");
        spacer.transform.SetParent(buttonsGO.transform, false);
        spacer.AddComponent<RectTransform>();
        spacer.AddComponent<LayoutElement>().preferredHeight = 4f;

        // Title prompt
        CreateTextPrompt(buttonsGO.transform, "[T]  Return to Title");
    }

    void CreateTextPrompt(Transform parent, string label)
    {
        var go = new GameObject("Prompt");
        go.transform.SetParent(parent, false);

        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text      = label;
        tmp.fontSize  = buttonFontSize;
        tmp.color     = buttonTextColor;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontStyle = FontStyles.Normal;
        tmp.characterSpacing = 6f;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;

        var layout = go.AddComponent<LayoutElement>();
        layout.preferredHeight = 40f;
    }

    void Update()
    {
        if (!isShowing) return;
        
        // Wait until the buttons are actually visible/sequence is complete
        if (buttonsGroup == null || buttonsGroup.alpha < 0.5f) return;

        if (Keyboard.current == null) return;

        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            OnRetryClicked();
        }
        else if (Keyboard.current.tKey.wasPressedThisFrame)
        {
            OnTitleClicked();
        }
    }

    void StretchFull(GameObject go)
    {
        var rect = go.GetComponent<RectTransform>();
        if (rect == null) rect = go.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    void ApplyDropShadow(TextMeshProUGUI tmp)
    {
        tmp.fontMaterial.EnableKeyword("UNDERLAY_ON");
        tmp.fontMaterial.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.4f));
        tmp.fontMaterial.SetFloat("_UnderlayOffsetX", 1f);
        tmp.fontMaterial.SetFloat("_UnderlayOffsetY", -1f);
        tmp.fontMaterial.SetFloat("_UnderlaySoftness", 0.4f);
    }
}