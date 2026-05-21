/* victory screen. fades to blue, cycles through narrative lines one by one, then show retry/title options */
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class VictoryScreenUI : MonoBehaviour
{
    // singleton so other scripts can trigger the victory screen
    public static VictoryScreenUI Instance { get; private set; }

    [Header("Narrative Lines (shown sequentially)")]
    [TextArea(1, 3)]
    public string[] narrativeLines = new string[]
    {
        "The migration is complete.",
        "Every year, humpback whales travel over 5,000 km\nalong the east coast of Australia.",
        "Their survival depends on the health of the ocean.",
        "Despite the pollution and immense human impact,\nyour pod found its way.",
        "But the journey never truly ends.\nEach year, the call of the south draws them back.",
        "The ocean they return to is up to us."
    };

    [Header("Scene Management")]
    [Tooltip("Build index of the gameplay scene to load on retry.")]
    public int gameplaySceneIndex = 1;

    [Header("Timing")]
    public float darkenDuration     = 3.0f;
    public float initialPause       = 1.5f;
    public float lineFadeIn         = 1.5f;
    public float lineHold           = 3.0f;
    public float lineFadeOut        = 1.0f;
    public float linePause          = 0.8f;
    public float finalLineHold      = 4.0f;
    public float buttonsFadeIn      = 0.8f;

    [Header("Per-line hold overrides (seconds, 0 = use default lineHold)")]
    [Tooltip("Override hold duration for each line index. Array can be shorter than narrativeLines.")]
    public float[] holdOverrides = new float[] { 3.0f, 3.5f, 3.0f, 3.5f, 3.5f, 4.0f };

    [Header("Appearance")]
    public float fontSize        = 32f;
    public float firstLineFontSize = 42f;
    public float lastLineFontSize  = 36f;
    public float letterSpacing   = 6f;
    public float buttonFontSize  = 22f;

    public Color overlayColor     = new Color(0.02f, 0.06f, 0.14f, 1f);
    public Color textColor        = Color.white;
    public Color subtleTextColor  = new Color(0.75f, 0.85f, 0.92f, 0.70f);
    public Color buttonTextColor  = new Color(1f, 1f, 1f, 0.5f);

    [Header("Audio")]
    [SerializeField] AudioClip victoryAmbience;
    [SerializeField] float ambienceVolume = 0.20f;

    // ui elements built on run
    Canvas          canvas;
    CanvasGroup     canvasGroup;
    Image           overlayImage;
    TextMeshProUGUI lineTMP;
    CanvasGroup     textGroup;
    CanvasGroup     buttonsGroup;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        // show the victory screen as soon active
        Show();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    bool isShowing;

    public void Show()
    {
        if (isShowing) return;
        isShowing = true;

        // build the whole ui and start victory sequence
        BuildUI();
        StartCoroutine(VictorySequence());
    }

    IEnumerator VictorySequence()
    {
        Debug.Log("[VictoryScreenUI] VictorySequence started.");

        // freeze player during the sequence
        LockPlayer(true);

        // play audio
        if (victoryAmbience != null)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = victoryAmbience;
            source.loop = true;
            source.volume = ambienceVolume;
            source.Play();
        }

        // gradually fade the game audio in the background
        StartCoroutine(FadeAudio());

        canvasGroup.alpha = 0f;
        yield return FadeCanvasGroup(canvasGroup, 0f, 1f, darkenDuration);

        yield return new WaitForSecondsRealtime(initialPause);

        // show each narrative line one at a time
        for (int i = 0; i < narrativeLines.Length; i++)
        {
            string line = narrativeLines[i];
            if (string.IsNullOrWhiteSpace(line)) continue;

            lineTMP.text = line;

            bool isFirst = (i == 0);
            bool isLast  = (i == narrativeLines.Length - 1);

            // style the text per line
            if (isFirst)
            {
                // first line big and white for impact
                lineTMP.fontSize  = firstLineFontSize;
                lineTMP.color     = textColor;
                lineTMP.fontStyle = FontStyles.Normal;
                lineTMP.characterSpacing = letterSpacing + 2f;
            }
            else if (isLast)
            {
                // last line prominent
                lineTMP.fontSize  = lastLineFontSize;
                lineTMP.color     = textColor;
                lineTMP.fontStyle = FontStyles.Normal;
                lineTMP.characterSpacing = letterSpacing + 2f;
            }
            else
            {
                // middle lines softer and italic
                lineTMP.fontSize  = fontSize;
                lineTMP.color     = subtleTextColor;
                lineTMP.fontStyle = FontStyles.Italic;
                lineTMP.characterSpacing = letterSpacing;
            }

            // fade the line in
            yield return FadeCanvasGroup(textGroup, 0f, 1f, lineFadeIn);

            // determines how long to hold line on screen
            float hold = lineHold;
            if (holdOverrides != null && i < holdOverrides.Length && holdOverrides[i] > 0f)
                hold = holdOverrides[i];
            if (isLast) hold = finalLineHold;

            yield return new WaitForSecondsRealtime(hold);

            // fade out everything except the last line
            if (!isLast)
            {
                yield return FadeCanvasGroup(textGroup, 1f, 0f, lineFadeOut);
                yield return new WaitForSecondsRealtime(linePause);
            }
        }

        // bring in the buttons below the final line
        yield return FadeCanvasGroup(buttonsGroup, 0f, 1f, buttonsFadeIn);

        // pause and show cursor so the player can choose
        Time.timeScale = 0f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;
    }

    IEnumerator FadeAudio()
    {
        // lower the global volume over the darken duration
        float startVol = AudioListener.volume;
        float t = 0f;
        while (t < darkenDuration)
        {
            t += Time.unscaledDeltaTime;
            AudioListener.volume = Mathf.Lerp(startVol, 0.20f, Mathf.Clamp01(t / darkenDuration));
            yield return null;
        }
    }

    void OnRetryClicked()
    {
        // restore defaults and reload the gameplay scene
        Time.timeScale = 1f;
        AudioListener.volume = 1f;
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;

        isShowing = false;
        StopAllCoroutines();

        if (GameManager.Instance != null)
            GameManager.Instance.SetState(GameState.Playing);

        SceneManager.LoadScene(gameplaySceneIndex);
    }

    void OnTitleClicked()
    {
        // go back to the title screen
        Time.timeScale = 1f;
        AudioListener.volume = 1f;
        isShowing = false;
        StopAllCoroutines();

        if (GameManager.Instance != null)
            GameManager.Instance.SetState(GameState.MainMenu);

        // scene 0 is the intro/title
        SceneManager.LoadScene(0);
    }

    void LockPlayer(bool locked)
    {
        // try the game manager first to find the whale
        GameObject whale = GameManager.Instance != null ? GameManager.Instance.playerWhale : null;
        if (whale == null)
        {
            // fallback to scan the scene for the whale movement component
            var mov = FindFirstObjectByType<WhaleMovement>();
            if (mov != null) whale = mov.gameObject;
        }
        if (whale == null) return;

        // lock/unlock movement and input
        var movement = whale.GetComponent<WhaleMovement>();
        if (movement != null) movement.movementLocked = locked;
        var input = whale.GetComponent<WhaleInput>();
        if (input != null) input.enabled = !locked;
    }

    IEnumerator FadeCanvasGroup(CanvasGroup cg, float from, float to, float dur)
    {
        // ease out for fading in, ease in for fading out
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

    void Update()
    {
        if (!isShowing) return;

        // don't accept input until the buttons are visible
        if (buttonsGroup == null || buttonsGroup.alpha < 0.5f) return;

        if (Keyboard.current == null) return;

        // R to retry, T for title screen
        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            OnRetryClicked();
        }
        else if (Keyboard.current.tKey.wasPressedThisFrame)
        {
            OnTitleClicked();
        }
    }

    void BuildUI()
    {
        // create root canvas that gets destroyed on scene load
        var canvasGO = new GameObject("_VictoryCanvas", typeof(RectTransform));

        canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 400;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode        = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight  = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();

        // start fully transparent and non-interactable
        canvasGroup = canvasGO.AddComponent<CanvasGroup>();
        canvasGroup.alpha          = 0f;
        canvasGroup.interactable   = false;
        canvasGroup.blocksRaycasts = false;

        // blue overlay
        var overlayGO = new GameObject("Overlay");
        overlayGO.transform.SetParent(canvasGO.transform, false);
        overlayImage = overlayGO.AddComponent<Image>();
        overlayImage.color = overlayColor;
        overlayImage.raycastTarget = false;
        StretchFull(overlayGO);

        // one centred text area for all lines
        var textGO = new GameObject("TextContainer", typeof(RectTransform));
        textGO.transform.SetParent(canvasGO.transform, false);

        textGroup = textGO.AddComponent<CanvasGroup>();
        textGroup.alpha = 0f;

        var tcRect = textGO.GetComponent<RectTransform>();
        tcRect.anchorMin = new Vector2(0.10f, 0.30f);
        tcRect.anchorMax = new Vector2(0.90f, 0.70f);
        tcRect.offsetMin = Vector2.zero;
        tcRect.offsetMax = Vector2.zero;

        // the text element that gets reused for each line
        var lineGO = new GameObject("NarrativeText");
        lineGO.transform.SetParent(textGO.transform, false);

        lineTMP = lineGO.AddComponent<TextMeshProUGUI>();
        lineTMP.text      = "";
        lineTMP.fontSize  = fontSize;
        lineTMP.color     = textColor;
        lineTMP.alignment = TextAlignmentOptions.Center;
        lineTMP.fontStyle = FontStyles.Normal;
        lineTMP.characterSpacing   = letterSpacing;
        lineTMP.textWrappingMode   = TextWrappingModes.Normal;
        lineTMP.raycastTarget      = false;

        // drop shadow for readability against dark background
        lineTMP.fontMaterial.EnableKeyword("UNDERLAY_ON");
        lineTMP.fontMaterial.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.35f));
        lineTMP.fontMaterial.SetFloat("_UnderlayOffsetX", 1f);
        lineTMP.fontMaterial.SetFloat("_UnderlayOffsetY", -1f);
        lineTMP.fontMaterial.SetFloat("_UnderlaySoftness", 0.4f);

        // stretch text to fill container
        var lRect = lineGO.GetComponent<RectTransform>();
        lRect.anchorMin = Vector2.zero;
        lRect.anchorMax = Vector2.one;
        lRect.offsetMin = Vector2.zero;
        lRect.offsetMax = Vector2.zero;

        // buttons container at the bottom of the screen
        var buttonsGO = new GameObject("Buttons", typeof(RectTransform));
        buttonsGO.transform.SetParent(canvasGO.transform, false);

        buttonsGroup = buttonsGO.AddComponent<CanvasGroup>();
        buttonsGroup.alpha = 0f;

        var buttonsRect = buttonsGO.GetComponent<RectTransform>();
        buttonsRect.anchorMin = new Vector2(0.25f, 0.10f);
        buttonsRect.anchorMax = new Vector2(0.75f, 0.25f);
        buttonsRect.offsetMin = Vector2.zero;
        buttonsRect.offsetMax = Vector2.zero;

        // stack the button prompts vertically
        var buttonsLayout = buttonsGO.AddComponent<VerticalLayoutGroup>();
        buttonsLayout.childAlignment         = TextAnchor.MiddleCenter;
        buttonsLayout.spacing                = 12f;
        buttonsLayout.childControlWidth      = true;
        buttonsLayout.childControlHeight     = true;
        buttonsLayout.childForceExpandWidth  = true;
        buttonsLayout.childForceExpandHeight = false;

        // retry and title prompts with a spacer
        CreateTextPrompt(buttonsGO.transform, "[R]  Retry Migration");

        var spacer = new GameObject("Spacer");
        spacer.transform.SetParent(buttonsGO.transform, false);
        spacer.AddComponent<RectTransform>();
        spacer.AddComponent<LayoutElement>().preferredHeight = 4f;

        CreateTextPrompt(buttonsGO.transform, "[T]  Return to Title");
    }

    void CreateTextPrompt(Transform parent, string label)
    {
        // text only button prompt
        var go = new GameObject("Prompt");
        go.transform.SetParent(parent, false);

        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text      = label;
        tmp.fontSize  = buttonFontSize;
        tmp.color     = buttonTextColor;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontStyle = FontStyles.Normal;
        tmp.characterSpacing   = 6f;
        tmp.textWrappingMode   = TextWrappingModes.NoWrap;
        tmp.raycastTarget      = false;

        var layout = go.AddComponent<LayoutElement>();
        layout.preferredHeight = 40f;
    }

    void StretchFull(GameObject go)
    {
        // stretch a rect transform to fill parent
        var rect = go.GetComponent<RectTransform>();
        if (rect == null) rect = go.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
