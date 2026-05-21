using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Runs the first gameplay tutorial prompts and waits for the player to perform each action.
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
    public float promptFadeIn = 1.0f;
    public float promptHold = 3.5f;
    public float promptFadeOut = 0.8f;

    [Header("Interactive Steps")]
    public float actionPromptTimeout = 8f;
    public float responsePromptTimeout = 6f;
    public float completedActionPause = 0.8f;
    public float wasdPromptMinimumDuration = 5.5f;

    [Header("Appearance")]
    public float keyFontSize = 42f;
    public float actionFontSize = 34f;
    public float hintFontSize = 26f;
    public float letterSpacing = 8f;

    public Color keyColor = new Color(1f, 1f, 1f, 0.95f);
    public Color separatorColor = new Color(1f, 1f, 1f, 0.25f);
    public Color actionColor = new Color(0.75f, 0.88f, 1f, 0.7f);
    public Color narrativeColor = new Color(0.75f, 0.88f, 1f, 0.55f);
    public Color bandColor = new Color(0f, 0f, 0f, 0f);

    [Header("Key Prompt Appearance")]
    public Vector2 keyCapSize = new Vector2(96f, 72f);
    public float keyActionGap = 86f;
    public float keyActionWidth = 520f;
    public Color keyCapColor = new Color(0.03f, 0.07f, 0.10f, 0.92f);
    public Color keyCapBorderColor = new Color(0.62f, 0.92f, 1f, 0.8f);
    public Color keyPulseColor = new Color(0.42f, 0.86f, 1f, 0.42f);
    public Color keyFlashColor = new Color(1f, 1f, 1f, 0.92f);

    [Header("Compass Focus")]
    public float compassFocusDuration = 9f;
    public float whaleHeadingSearchTimeout = 24f;
    public float whaleHeadingAlignedDegrees = 6f;
    public Color compassDimColor = new Color(0f, 0.02f, 0.04f, 0.58f);
    public Color compassGuideColor = new Color(0.58f, 0.94f, 1f, 0.86f);

    bool callShown;
    bool oxygenShown;
    bool gameplayStarted;
    bool pingSent;
    bool whaleResponseReceived;
    bool hasWhaleResponseOrigin;
    float lookInputMagnitude;
    float lookPromptIgnoreTime;
    Vector3 whaleResponseOrigin;

    Canvas canvas;
    CanvasGroup sceneOverlayGroup;
    Image sceneOverlayImage;
    CanvasGroup promptGroup;
    TextMeshProUGUI promptTMP;
    TextMeshProUGUI keyActionTMP;
    Image bandImage;

    RectTransform keyPromptRoot;
    RectTransform singleKeyRoot;
    RectTransform wasdRoot;
    RectTransform cursorRoot;
    RectTransform[] wasdKeyRects;
    Image[] wasdKeyImages;
    bool[] wasdKeySeen;
    RectTransform pulseRoot;
    RectTransform flashRoot;
    CanvasGroup compassFocusGroup;
    RectTransform compassGuideRoot;
    TextMeshProUGUI compassGuideTMP;

    Coroutine activePrompt;
    Coroutine tutorialRoutine;
    Coroutine keyPulseRoutine;
    Coroutine compassGuideRoutine;

    CompassBarUI compassBar;

    void Awake()
    {
        // Keep one tutorial UI alive in the scene.
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        BuildUI();
    }

    void OnEnable()
    {
        // Whale call events let the tutorial react even if input is handled by another script.
        EventBus.Subscribe<WhaleCallSentEvent>(OnWhaleCallSent);
        EventBus.Subscribe<WhaleCallResponseEvent>(OnWhaleCallResponse);
    }

    void OnDisable()
    {
        EventBus.Unsubscribe<WhaleCallSentEvent>(OnWhaleCallSent);
        EventBus.Unsubscribe<WhaleCallResponseEvent>(OnWhaleCallResponse);
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Start()
    {
        compassBar = UnityEngine.Object.FindAnyObjectByType<CompassBarUI>();
        StartCoroutine(WaitForGameplayThenStart());
    }

    IEnumerator WaitForGameplayThenStart()
    {
        // Wait until the game has actually started before showing tutorial UI.
        while (GameManager.Instance == null || GameManager.Instance.state != GameState.Playing)
            yield return null;

        BeginTutorial();
    }

    void BeginTutorial()
    {
        if (gameplayStarted)
            return;

        // This guard stops other scripts from accidentally starting the sequence twice.
        gameplayStarted = true;
        tutorialRoutine = StartCoroutine(TutorialSequence());
    }

    IEnumerator TutorialSequence()
    {
        // Fade from black, then teach each core input one step at a time.
        sceneOverlayGroup.alpha = 1f;
        yield return FadeCanvasGroup(sceneOverlayGroup, 1f, 0f, sceneFadeIn);
        sceneOverlayImage.raycastTarget = false;

        yield return new WaitForSeconds(firstPromptDelay);

        yield return ShowWasdPrompt();
        yield return new WaitForSeconds(pauseBetweenPrompts);

        ResetLookTracking();
        yield return ShowKeyPromptUntil("Mouse", "move cursor", HasLookInput, false, actionPromptTimeout);
        yield return new WaitForSeconds(pauseBetweenPrompts);

        yield return ShowKeyPromptUntil("F", "Whisper to your calf", HasCalfPingInput, false, actionPromptTimeout, 1.5f);
        yield return new WaitForSeconds(pauseBetweenPrompts);

        if (!callShown)
        {
            callShown = true;
            yield return ShowWhaleCallTutorial();
            yield return new WaitForSeconds(pauseBetweenPrompts);
        }

        yield return ShowKeyPromptUntil("M", "Open minimap", HasMinimapInput, false, actionPromptTimeout);
        yield return new WaitForSeconds(pauseBetweenPrompts);

        yield return ShowNarrativeUntil("Minimap tracks your migration route", responsePromptTimeout);
        yield return new WaitForSeconds(pauseBetweenPrompts);

        yield return ShowNarrativeUntil("Follow the migration south", responsePromptTimeout);
    }

    public void ShowCallPrompt()
    {
        if (callShown)
            return;

        // External systems can call this if the whale-call prompt should appear early.
        callShown = true;
        StopActivePrompt();
        activePrompt = StartCoroutine(ShowKeyPromptUntil("E", "Call to other whales", HasPingInputOrEvent, false, actionPromptTimeout));
    }

    public void ShowOxygenPrompt()
    {
        if (oxygenShown)
            return;

        oxygenShown = true;
        StopActivePrompt();
        activePrompt = StartCoroutine(ShowNarrativeUntil("Surface for air", promptHold));
    }

    IEnumerator ShowKeyPromptUntil(string key, string action, Func<bool> completed, bool useWasd, float timeout, float minimumVisibleDuration = 0f)
    {
        if (promptGroup == null || bandImage == null)
            yield break;

        // Show the keycap, then keep it on-screen until the player acts or the timeout ends.
        ShowKeyPrompt(key, action, useWasd);
        yield return FadePromptIn();

        float elapsed = 0f;
        bool didComplete = false;
        bool completionTriggered = false;
        while (elapsed < timeout)
        {
            if (!completionTriggered && completed != null && completed())
                completionTriggered = true;

            // Some prompts stay visible briefly even if the player completes them immediately.
            bool canComplete = elapsed >= minimumVisibleDuration;
            if (canComplete && completionTriggered)
            {
                didComplete = true;
                break;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (didComplete)
        {
            yield return FlashKeyPrompt();
            yield return new WaitForSeconds(completedActionPause);
        }

        yield return FadePromptOut();
    }

    IEnumerator ShowWasdPrompt()
    {
        if (promptGroup == null || bandImage == null)
            yield break;

        // WASD has four keycaps, so it gets special per-key feedback.
        ResetWasdFeedback();
        ShowKeyPrompt("WASD", "Swim", true);
        yield return FadePromptIn();

        float elapsed = 0f;
        bool hasMoved = false;
        float timeout = Mathf.Max(actionPromptTimeout, wasdPromptMinimumDuration);

        while (elapsed < timeout)
        {
            hasMoved |= UpdateWasdFeedback();

            if (elapsed >= wasdPromptMinimumDuration && hasMoved)
                break;

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (hasMoved)
        {
            yield return FlashKeyPrompt();
            yield return new WaitForSeconds(completedActionPause);
        }

        yield return FadePromptOut();
    }

    IEnumerator ShowWhaleCallTutorial()
    {
        // This step is two-part: send a call, then point the player toward the response.
        pingSent = false;
        whaleResponseReceived = false;
        hasWhaleResponseOrigin = false;

        ShowKeyPrompt("E", "Call to other whales", false);
        yield return FadePromptIn();

        bool didPing = false;
        float elapsed = 0f;
        while (elapsed < actionPromptTimeout)
        {
            if (HasPingInputOrEvent())
            {
                didPing = true;
                break;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (didPing)
            yield return FlashKeyPrompt();

        SetKeyActionText("Find the response on the compass");
        SetCompassFocusVisible(true);
        AnimateCompassGuide();

        // Give the player time to read the compass before checking if they are aimed correctly.
        float searchElapsed = 0f;
        float minimumLookTime = Mathf.Min(compassFocusDuration, whaleHeadingSearchTimeout);
        while (searchElapsed < whaleHeadingSearchTimeout)
        {
            bool hadTimeToRead = searchElapsed >= minimumLookTime;
            if (hadTimeToRead && HasWhaleResponseNearHeading())
                break;

            searchElapsed += Time.deltaTime;
            yield return null;
        }

        StopCompassGuide();
        SetCompassFocusVisible(false);
        yield return FadePromptOut();
    }

    IEnumerator ShowNarrativeUntil(string text, float hold)
    {
        if (promptTMP == null || bandImage == null)
            yield break;

        // Narrative prompts are just styled text, no keycap needed.
        SetKeyPromptVisible(false, false);
        string hex = ColorUtility.ToHtmlStringRGBA(narrativeColor);
        promptTMP.fontSize = actionFontSize;
        promptTMP.text = $"<color=#{hex}><i>{text}</i></color>";
        promptTMP.characterSpacing = letterSpacing + 2f;
        bandImage.gameObject.SetActive(true);

        yield return FadePromptIn(promptFadeIn * 1.2f);
        yield return new WaitForSeconds(hold);
        yield return FadePromptOut();
    }

    IEnumerator ShowHint(string richText)
    {
        if (promptTMP == null || bandImage == null)
            yield break;

        SetKeyPromptVisible(false, false);
        promptTMP.fontSize = hintFontSize;
        promptTMP.text = richText;
        promptTMP.characterSpacing = letterSpacing;
        bandImage.gameObject.SetActive(false);

        yield return FadeCanvasGroup(promptGroup, 0f, 0.6f, promptFadeIn);
        yield return new WaitForSeconds(promptHold * 0.8f);
        yield return FadeCanvasGroup(promptGroup, 0.6f, 0f, promptFadeOut);
        activePrompt = null;
    }

    void ShowKeyPrompt(string key, string action, bool useWasd)
    {
        if (promptTMP != null)
            promptTMP.text = "";

        // Decide which visual to show: one key, WASD group, or mouse cursor.
        bandImage.gameObject.SetActive(true);
        bool useCursor = key == "Mouse";
        SetKeyPromptVisible(true, useWasd, useCursor);
        SetKeyActionText(action);

        if (useWasd)
        {
            SetWasdScale(1f);
            if (flashRoot != null && wasdRoot != null)
                flashRoot.sizeDelta = wasdRoot.sizeDelta + new Vector2(26f, 26f);
        }
        else if (useCursor)
        {
            if (pulseRoot != null && cursorRoot != null)
                pulseRoot.sizeDelta = cursorRoot.sizeDelta + new Vector2(18f, 18f);
            if (flashRoot != null && cursorRoot != null)
                flashRoot.sizeDelta = cursorRoot.sizeDelta + new Vector2(26f, 26f);
        }
        else
        {
            SetSingleKeyText(key);
        }

        StopKeyPulse();
        keyPulseRoutine = StartCoroutine(AnimateKeyPulse(useWasd, useCursor));
    }

    void SetKeyActionText(string text)
    {
        if (keyActionTMP == null)
            return;

        string hex = ColorUtility.ToHtmlStringRGBA(actionColor);
        keyActionTMP.text = $"<color=#{hex}>{text}</color>";
    }

    void SetSingleKeyText(string key)
    {
        if (singleKeyRoot == null)
            return;

        // Longer labels like "Mouse" need a wider keycap and smaller type.
        var tmp = singleKeyRoot.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null)
        {
            tmp.text = key;
            tmp.fontSize = key.Length > 1 ? keyFontSize * 0.62f : keyFontSize;
        }

        Vector2 size = key.Length > 1
            ? new Vector2(keyCapSize.x + 72f, keyCapSize.y)
            : keyCapSize;

        singleKeyRoot.sizeDelta = size;

        if (pulseRoot != null)
            pulseRoot.sizeDelta = size + new Vector2(18f, 18f);
        if (flashRoot != null)
            flashRoot.sizeDelta = size + new Vector2(26f, 26f);
    }

    void SetKeyPromptVisible(bool visible, bool useWasd, bool useCursor = false)
    {
        if (keyPromptRoot != null)
            keyPromptRoot.gameObject.SetActive(visible);
        if (singleKeyRoot != null)
            singleKeyRoot.gameObject.SetActive(visible && !useWasd && !useCursor);
        if (wasdRoot != null)
            wasdRoot.gameObject.SetActive(visible && useWasd);
        if (cursorRoot != null)
            cursorRoot.gameObject.SetActive(visible && useCursor);
        if (pulseRoot != null)
            pulseRoot.gameObject.SetActive(visible);
        if (flashRoot != null)
            flashRoot.gameObject.SetActive(false);
    }

    IEnumerator FadePromptIn(float duration = -1f)
    {
        // Fade the text/keycap and slide in the background band at the same time.
        activePrompt = StartCoroutine(AnimateBand(true));
        yield return FadeCanvasGroup(promptGroup, 0f, 1f, duration > 0f ? duration : promptFadeIn);
    }

    IEnumerator FadePromptOut()
    {
        StopKeyPulse();
        yield return FadeCanvasGroup(promptGroup, promptGroup.alpha, 0f, promptFadeOut);
        StartCoroutine(AnimateBand(false));
        activePrompt = null;
    }

    IEnumerator FlashKeyPrompt()
    {
        if (flashRoot == null)
            yield break;

        // The flash is the "you did it" feedback after the correct input.
        flashRoot.gameObject.SetActive(true);
        var image = flashRoot.GetComponent<Image>();
        float duration = 0.38f;
        float t = 0f;

        while (t < duration)
        {
            t += Time.deltaTime;
            float n = Mathf.Clamp01(t / duration);
            float alpha = Mathf.Lerp(keyFlashColor.a, 0f, EaseOutCubic(n));
            float scale = Mathf.Lerp(0.92f, 1.35f, EaseOutCubic(n));
            flashRoot.localScale = Vector3.one * scale;

            if (image != null)
            {
                Color c = keyFlashColor;
                c.a = alpha;
                image.color = c;
            }

            yield return null;
        }

        flashRoot.gameObject.SetActive(false);
    }

    IEnumerator AnimateKeyPulse(bool useWasd, bool useCursor = false)
    {
        if (pulseRoot == null)
            yield break;

        // Pulse loops forever until StopKeyPulse is called by the prompt flow.
        var image = pulseRoot.GetComponent<Image>();
        pulseRoot.gameObject.SetActive(true);

        while (true)
        {
            if (useWasd)
                pulseRoot.sizeDelta = new Vector2(keyCapSize.x * 1.9f, keyCapSize.y * 1.55f);
            else if (useCursor && cursorRoot != null)
                pulseRoot.sizeDelta = cursorRoot.sizeDelta + new Vector2(18f, 18f);
            else
                pulseRoot.sizeDelta = CurrentSingleKeySize() + new Vector2(18f, 18f);

            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 4.2f);
            float scale = Mathf.Lerp(1f, 1.18f, pulse);
            float alpha = Mathf.Lerp(0.12f, keyPulseColor.a, pulse);
            pulseRoot.localScale = Vector3.one * scale;

            if (image != null)
            {
                Color c = keyPulseColor;
                c.a = alpha;
                image.color = c;
            }

            yield return null;
        }
    }

    Vector2 CurrentSingleKeySize()
    {
        return singleKeyRoot != null ? singleKeyRoot.sizeDelta : keyCapSize;
    }

    void ResetWasdFeedback()
    {
        if (wasdKeySeen == null)
            return;

        for (int i = 0; i < wasdKeySeen.Length; i++)
        {
            wasdKeySeen[i] = false;
            SetWasdKeyVisual(i, false, false);
        }
    }

    bool UpdateWasdFeedback()
    {
        var kb = Keyboard.current;
        if (kb == null || wasdKeySeen == null)
            return false;

        // Remember each key once pressed, so completed keys stay highlighted.
        bool anySeen = false;
        for (int i = 0; i < wasdKeySeen.Length; i++)
        {
            bool pressed = i switch
            {
                0 => kb.wKey.isPressed,
                1 => kb.aKey.isPressed,
                2 => kb.sKey.isPressed,
                3 => kb.dKey.isPressed,
                _ => false
            };

            if (pressed)
                wasdKeySeen[i] = true;

            anySeen |= wasdKeySeen[i];
            SetWasdKeyVisual(i, pressed, wasdKeySeen[i]);
        }

        return anySeen;
    }

    void SetWasdKeyVisual(int index, bool pressed, bool seen)
    {
        if (wasdKeyImages == null || wasdKeyRects == null || index < 0 || index >= wasdKeyImages.Length)
            return;

        if (wasdKeyImages[index] != null)
        {
            Color c = pressed ? keyFlashColor : seen ? keyPulseColor : keyCapColor;
            c.a = pressed ? 0.95f : seen ? 0.78f : keyCapColor.a;
            wasdKeyImages[index].color = c;
        }

        if (wasdKeyRects[index] != null)
        {
            float scale = pressed ? 1.14f : seen ? 1.05f : 1f;
            wasdKeyRects[index].localScale = Vector3.one * scale;
        }
    }

    void StopKeyPulse()
    {
        if (keyPulseRoutine != null)
        {
            StopCoroutine(keyPulseRoutine);
            keyPulseRoutine = null;
        }

        if (pulseRoot != null)
        {
            pulseRoot.localScale = Vector3.one;
            pulseRoot.gameObject.SetActive(false);
        }
    }

    void SetWasdScale(float scale)
    {
        if (wasdRoot != null)
            wasdRoot.localScale = Vector3.one * scale;
    }

    void SetCompassFocusVisible(bool visible)
    {
        if (compassFocusGroup == null)
            return;

        compassFocusGroup.gameObject.SetActive(visible);
        compassFocusGroup.alpha = visible ? 1f : 0f;
    }

    void AnimateCompassGuide()
    {
        StopCompassGuide();
        compassGuideRoutine = StartCoroutine(AnimateCompassGuideRoutine());
    }

    IEnumerator AnimateCompassGuideRoutine()
    {
        if (compassGuideRoot == null || compassGuideTMP == null)
            yield break;

        // This little guide points at the compass so the player knows where to look.
        compassGuideRoot.gameObject.SetActive(true);
        while (true)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 4.4f);
            compassGuideRoot.anchoredPosition = new Vector2(0f, -132f - pulse * 8f);
            compassGuideRoot.localScale = Vector3.one * Mathf.Lerp(0.96f, 1.08f, pulse);

            Color c = compassGuideColor;
            c.a = Mathf.Lerp(0.42f, compassGuideColor.a, pulse);
            compassGuideTMP.color = c;

            yield return null;
        }
    }

    void StopCompassGuide()
    {
        if (compassGuideRoutine != null)
        {
            StopCoroutine(compassGuideRoutine);
            compassGuideRoutine = null;
        }

        if (compassGuideRoot != null)
            compassGuideRoot.gameObject.SetActive(false);
    }

    void StopActivePrompt()
    {
        if (activePrompt != null)
        {
            StopCoroutine(activePrompt);
            activePrompt = null;
        }

        StopKeyPulse();
        StopCompassGuide();
        SetCompassFocusVisible(false);
    }

    void OnWhaleCallSent(WhaleCallSentEvent sentEvent)
    {
        // Input polling and event polling both feed this same flag.
        pingSent = true;
    }

    void OnWhaleCallResponse(WhaleCallResponseEvent response)
    {
        if (response.suppressCompassMarker)
            return;

        // Store where the response came from so the compass step can check player heading.
        whaleResponseReceived = true;
        hasWhaleResponseOrigin = true;
        whaleResponseOrigin = response.origin;
    }

    bool HasMovementInput()
    {
        var kb = Keyboard.current;
        if (kb == null)
            return false;

        return kb.wKey.isPressed
            || kb.aKey.isPressed
            || kb.sKey.isPressed
            || kb.dKey.isPressed
            || kb.spaceKey.isPressed
            || kb.leftCtrlKey.isPressed;
    }

    void ResetLookTracking()
    {
        lookInputMagnitude = 0f;
        lookPromptIgnoreTime = 0.18f;
    }

    bool HasLookInput()
    {
        var mouse = Mouse.current;
        if (mouse == null)
            return false;

        // Ignore tiny mouse movements right after the prompt appears.
        if (lookPromptIgnoreTime > 0f)
        {
            lookPromptIgnoreTime -= Time.deltaTime;
            mouse.delta.ReadValue();
            return false;
        }

        lookInputMagnitude += mouse.delta.ReadValue().magnitude;
        return lookInputMagnitude > 32f;
    }

    bool HasPingInputOrEvent()
    {
        if (pingSent)
            return true;

        var kb = Keyboard.current;
        return kb != null && kb.eKey.wasPressedThisFrame;
    }

    bool HasCalfPingInput()
    {
        var kb = Keyboard.current;
        return kb != null && kb.fKey.wasPressedThisFrame;
    }

    bool HasMinimapInput()
    {
        var kb = Keyboard.current;
        return kb != null && kb.mKey.wasPressedThisFrame;
    }

    bool HasWhaleResponseNearHeading()
    {
        if (compassBar == null)
            compassBar = UnityEngine.Object.FindAnyObjectByType<CompassBarUI>();

        if (compassBar != null && compassBar.HasWhaleTargetNearHeading(whaleHeadingAlignedDegrees))
            return true;

        if (!whaleResponseReceived || !hasWhaleResponseOrigin)
            return false;

        Transform source = GetHeadingSource();
        if (source == null)
            return false;

        // Compare the current heading to the response direction using only horizontal movement.
        Vector3 toTarget = whaleResponseOrigin - source.position;
        toTarget.y = 0f;
        if (toTarget.sqrMagnitude < 0.01f)
            return false;

        float heading = Mathf.Atan2(source.forward.x, source.forward.z) * Mathf.Rad2Deg;
        float bearing = Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg;
        return Mathf.Abs(Mathf.DeltaAngle(heading, bearing)) <= whaleHeadingAlignedDegrees;
    }

    Transform GetHeadingSource()
    {
        if (Camera.main != null)
            return Camera.main.transform;

        var whale = UnityEngine.Object.FindAnyObjectByType<WhaleMovement>();
        return whale != null ? whale.transform : null;
    }

    string FormatHintKey(string prefix, string key, string suffix)
    {
        string keyHex = ColorUtility.ToHtmlStringRGBA(keyColor);
        string actHex = ColorUtility.ToHtmlStringRGBA(actionColor);
        return $"<color=#{actHex}>{prefix}</color><color=#{keyHex}><b>{key}</b></color><color=#{actHex}>{suffix}</color>";
    }

    IEnumerator FadeCanvasGroup(CanvasGroup cg, float from, float to, float dur)
    {
        if (cg == null)
            yield break;

        if (dur <= 0f)
        {
            cg.alpha = to;
            yield break;
        }

        float t = 0f;
        while (t < dur)
        {
            if (cg == null)
                yield break;

            t += Time.deltaTime;
            float n = Mathf.Clamp01(t / dur);
            float e = to > from ? EaseOutCubic(n) : EaseInCubic(n);
            cg.alpha = Mathf.Lerp(from, to, e);
            yield return null;
        }

        if (cg != null)
            cg.alpha = to;
    }

    IEnumerator AnimateBand(bool show)
    {
        if (bandImage == null)
            yield break;

        float target = show ? bandColor.a : 0f;
        float start = bandImage.color.a;
        float dur = show ? promptFadeIn : promptFadeOut;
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
    static float EaseInCubic(float x) => x * x * x;

    void BuildUI()
    {
        // This canvas is generated in code so the tutorial does not need a prefab.
        var canvasGO = new GameObject("_TutorialCanvas", typeof(RectTransform));

        canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        BuildSceneFade(canvasGO.transform);
        BuildPromptBand(canvasGO.transform);
        BuildCompassFocus(canvasGO.transform);
        BuildPromptContainer(canvasGO.transform);
    }

    void BuildSceneFade(Transform parent)
    {
        // Full-screen overlay handles the black-to-clear opening fade.
        var overlayGO = new GameObject("SceneFadeOverlay");
        overlayGO.transform.SetParent(parent, false);

        sceneOverlayImage = overlayGO.AddComponent<Image>();
        sceneOverlayImage.color = new Color(0.02f, 0.04f, 0.07f, 1f);
        sceneOverlayImage.raycastTarget = true;

        sceneOverlayGroup = overlayGO.AddComponent<CanvasGroup>();
        sceneOverlayGroup.alpha = 0f;

        var rect = overlayGO.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(-20f, -20f);
        rect.offsetMax = new Vector2(20f, 20f);
    }

    void BuildPromptBand(Transform parent)
    {
        // The band sits behind tutorial text/keycaps for readability.
        var bandGO = new GameObject("PromptBand");
        bandGO.transform.SetParent(parent, false);

        bandImage = bandGO.AddComponent<Image>();
        bandImage.color = new Color(bandColor.r, bandColor.g, bandColor.b, 0f);
        bandImage.raycastTarget = false;

        var rect = bandGO.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0.24f);
        rect.anchorMax = new Vector2(1f, 0.36f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    void BuildPromptContainer(Transform parent)
    {
        // Prompt container holds both the normal text and keycap-style UI.
        var promptContainerGO = new GameObject("PromptContainer", typeof(RectTransform));
        promptContainerGO.transform.SetParent(parent, false);

        promptGroup = promptContainerGO.AddComponent<CanvasGroup>();
        promptGroup.alpha = 0f;

        var containerRect = promptContainerGO.GetComponent<RectTransform>();
        containerRect.anchorMin = new Vector2(0f, 0.24f);
        containerRect.anchorMax = new Vector2(1f, 0.38f);
        containerRect.offsetMin = Vector2.zero;
        containerRect.offsetMax = Vector2.zero;

        var textGO = new GameObject("PromptText");
        textGO.transform.SetParent(promptContainerGO.transform, false);

        promptTMP = textGO.AddComponent<TextMeshProUGUI>();
        promptTMP.text = "";
        promptTMP.fontSize = keyFontSize;
        promptTMP.color = keyColor;
        promptTMP.alignment = TextAlignmentOptions.Center;
        promptTMP.characterSpacing = letterSpacing;
        promptTMP.textWrappingMode = TextWrappingModes.NoWrap;
        promptTMP.richText = true;
        promptTMP.raycastTarget = false;
        AddTextShadow(promptTMP, 0.4f);

        var textRect = textGO.GetComponent<RectTransform>();
        Stretch(textRect);

        BuildKeyPrompt(promptContainerGO.transform);
    }

    void BuildKeyPrompt(Transform parent)
    {
        // Key prompt is generated from UI primitives instead of needing a prefab.
        keyPromptRoot = MakeChild("KeyPrompt", parent);
        keyPromptRoot.anchorMin = keyPromptRoot.anchorMax = new Vector2(0.5f, 0.5f);
        keyPromptRoot.pivot = new Vector2(0.5f, 0.5f);
        keyPromptRoot.sizeDelta = new Vector2(760f, 150f);
        keyPromptRoot.anchoredPosition = Vector2.zero;

        float leftWidth = keyCapSize.x * 1.8f;
        float totalWidth = leftWidth + keyActionGap + keyActionWidth;
        float leftCenterX = -totalWidth * 0.5f + leftWidth * 0.5f;
        float textCenterX = leftCenterX + leftWidth * 0.5f + keyActionGap + keyActionWidth * 0.5f;

        pulseRoot = MakeChild("KeyPulse", keyPromptRoot);
        pulseRoot.anchorMin = pulseRoot.anchorMax = new Vector2(0.5f, 0.5f);
        pulseRoot.pivot = new Vector2(0.5f, 0.5f);
        pulseRoot.anchoredPosition = new Vector2(leftCenterX, 0f);
        pulseRoot.sizeDelta = keyCapSize + new Vector2(18f, 18f);
        var pulse = pulseRoot.gameObject.AddComponent<Image>();
        pulse.color = keyPulseColor;
        pulse.raycastTarget = false;

        singleKeyRoot = MakeChild("SingleKey", keyPromptRoot);
        singleKeyRoot.anchorMin = singleKeyRoot.anchorMax = new Vector2(0.5f, 0.5f);
        singleKeyRoot.pivot = new Vector2(0.5f, 0.5f);
        singleKeyRoot.anchoredPosition = new Vector2(leftCenterX, 0f);
        singleKeyRoot.sizeDelta = keyCapSize;
        AddKeyCap(singleKeyRoot, "E", keyFontSize);

        wasdRoot = MakeChild("WASD", keyPromptRoot);
        wasdRoot.anchorMin = wasdRoot.anchorMax = new Vector2(0.5f, 0.5f);
        wasdRoot.pivot = new Vector2(0.5f, 0.5f);
        wasdRoot.anchoredPosition = new Vector2(leftCenterX, 0f);
        wasdRoot.sizeDelta = new Vector2(keyCapSize.x * 1.9f, keyCapSize.y * 1.55f);
        BuildWasdCluster(wasdRoot);

        cursorRoot = MakeChild("CursorPrompt", keyPromptRoot);
        cursorRoot.anchorMin = cursorRoot.anchorMax = new Vector2(0.5f, 0.5f);
        cursorRoot.pivot = new Vector2(0.5f, 0.5f);
        cursorRoot.anchoredPosition = new Vector2(leftCenterX, 0f);
        cursorRoot.sizeDelta = new Vector2(170f, 132f);
        BuildCursorCluster(cursorRoot);

        flashRoot = MakeChild("KeyFlash", keyPromptRoot);
        flashRoot.anchorMin = flashRoot.anchorMax = new Vector2(0.5f, 0.5f);
        flashRoot.pivot = new Vector2(0.5f, 0.5f);
        flashRoot.anchoredPosition = new Vector2(leftCenterX, 0f);
        flashRoot.sizeDelta = keyCapSize + new Vector2(26f, 26f);
        var flash = flashRoot.gameObject.AddComponent<Image>();
        flash.color = Color.clear;
        flash.raycastTarget = false;

        var actionGO = new GameObject("ActionText");
        actionGO.transform.SetParent(keyPromptRoot, false);
        keyActionTMP = actionGO.AddComponent<TextMeshProUGUI>();
        keyActionTMP.fontSize = actionFontSize;
        keyActionTMP.color = actionColor;
        keyActionTMP.alignment = TextAlignmentOptions.Left;
        keyActionTMP.textWrappingMode = TextWrappingModes.NoWrap;
        keyActionTMP.richText = true;
        keyActionTMP.raycastTarget = false;
        keyActionTMP.characterSpacing = 0f;
        AddTextShadow(keyActionTMP, 0.36f);

        var actionRect = actionGO.GetComponent<RectTransform>();
        actionRect.anchorMin = actionRect.anchorMax = new Vector2(0.5f, 0.5f);
        actionRect.pivot = new Vector2(0.5f, 0.5f);
        actionRect.anchoredPosition = new Vector2(textCenterX, 0f);
        actionRect.sizeDelta = new Vector2(keyActionWidth, 74f);

        SetKeyPromptVisible(false, false);
    }

    void BuildCursorCluster(RectTransform parent)
    {
        var box = MakeChild("CursorBox", parent);
        box.anchorMin = box.anchorMax = new Vector2(0.5f, 0.5f);
        box.pivot = new Vector2(0.5f, 0.5f);
        box.anchoredPosition = Vector2.zero;
        box.sizeDelta = new Vector2(84f, 58f);

        var image = box.gameObject.AddComponent<Image>();
        image.color = keyCapColor;
        image.raycastTarget = false;

        var outline = box.gameObject.AddComponent<Outline>();
        outline.effectColor = keyCapBorderColor;
        outline.effectDistance = new Vector2(3f, -3f);
        outline.useGraphicAlpha = true;

        AddCursorArrow(parent, "UpArrow", "↑", new Vector2(0f, 48f));
        AddCursorArrow(parent, "DownArrow", "↓", new Vector2(0f, -48f));
        AddCursorArrow(parent, "LeftArrow", "←", new Vector2(-66f, 0f));
        AddCursorArrow(parent, "RightArrow", "→", new Vector2(66f, 0f));
    }

    void AddCursorArrow(RectTransform parent, string name, string label, Vector2 position)
    {
        var rt = MakeChild(name, parent);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = new Vector2(42f, 42f);

        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = keyFontSize * 0.72f;
        tmp.color = keyColor;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontStyle = FontStyles.Bold;
        tmp.raycastTarget = false;
        tmp.characterSpacing = 0f;
        AddTextShadow(tmp, 0.34f);
    }

    void BuildWasdCluster(RectTransform parent)
    {
        wasdKeyRects = new RectTransform[4];
        wasdKeyImages = new Image[4];
        wasdKeySeen = new bool[4];

        float keyW = 54f;
        float keyH = 46f;
        float gap = 8f;
        Vector2 size = new Vector2(keyW, keyH);
        wasdKeyRects[0] = MakeWasdKey(parent, "W", new Vector2(0f, keyH * 0.5f + gap * 0.5f), size);
        wasdKeyRects[1] = MakeWasdKey(parent, "A", new Vector2(-keyW - gap, -keyH * 0.5f - gap * 0.5f), size);
        wasdKeyRects[2] = MakeWasdKey(parent, "S", new Vector2(0f, -keyH * 0.5f - gap * 0.5f), size);
        wasdKeyRects[3] = MakeWasdKey(parent, "D", new Vector2(keyW + gap, -keyH * 0.5f - gap * 0.5f), size);

        wasdKeyImages[0] = AddKeyCap(wasdKeyRects[0], "W", keyFontSize * 0.76f);
        wasdKeyImages[1] = AddKeyCap(wasdKeyRects[1], "A", keyFontSize * 0.76f);
        wasdKeyImages[2] = AddKeyCap(wasdKeyRects[2], "S", keyFontSize * 0.76f);
        wasdKeyImages[3] = AddKeyCap(wasdKeyRects[3], "D", keyFontSize * 0.76f);
    }

    RectTransform MakeWasdKey(RectTransform parent, string name, Vector2 position, Vector2 size)
    {
        var rt = MakeChild(name, parent);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        return rt;
    }

    Image AddKeyCap(RectTransform root, string label, float fontSize)
    {
        var image = root.gameObject.AddComponent<Image>();
        image.color = keyCapColor;
        image.raycastTarget = false;

        var outline = root.gameObject.AddComponent<Outline>();
        outline.effectColor = keyCapBorderColor;
        outline.effectDistance = new Vector2(3f, -3f);
        outline.useGraphicAlpha = true;

        var textGO = new GameObject("Label");
        textGO.transform.SetParent(root, false);
        var tmp = textGO.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = fontSize;
        tmp.color = keyColor;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontStyle = FontStyles.Bold;
        tmp.raycastTarget = false;
        tmp.characterSpacing = 0f;
        AddTextShadow(tmp, 0.28f);

        var textRect = textGO.GetComponent<RectTransform>();
        Stretch(textRect);

        return image;
    }

    void BuildCompassFocus(Transform parent)
    {
        var root = new GameObject("CompassFocus", typeof(RectTransform));
        root.transform.SetParent(parent, false);

        compassFocusGroup = root.AddComponent<CanvasGroup>();
        compassFocusGroup.alpha = 0f;
        compassFocusGroup.blocksRaycasts = false;
        compassFocusGroup.interactable = false;

        var rect = root.GetComponent<RectTransform>();
        Stretch(rect);

        AddDimPanel(rect, "DimBody", new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(0f, -172f));

        compassGuideRoot = MakeChild("CompassGuide", rect);
        compassGuideRoot.anchorMin = compassGuideRoot.anchorMax = new Vector2(0.5f, 1f);
        compassGuideRoot.pivot = new Vector2(0.5f, 1f);
        compassGuideRoot.anchoredPosition = new Vector2(0f, -132f);
        compassGuideRoot.sizeDelta = new Vector2(360f, 58f);

        var guideGO = new GameObject("GuideText");
        guideGO.transform.SetParent(compassGuideRoot, false);
        compassGuideTMP = guideGO.AddComponent<TextMeshProUGUI>();
        compassGuideTMP.text = "^";
        compassGuideTMP.fontSize = 46f;
        compassGuideTMP.alignment = TextAlignmentOptions.Center;
        compassGuideTMP.fontStyle = FontStyles.Bold;
        compassGuideTMP.color = compassGuideColor;
        compassGuideTMP.raycastTarget = false;
        AddTextShadow(compassGuideTMP, 0.5f);

        var guideRect = guideGO.GetComponent<RectTransform>();
        Stretch(guideRect);

        compassGuideRoot.gameObject.SetActive(false);
        root.SetActive(false);
    }

    void AddDimPanel(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        var rt = MakeChild(name, parent);
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;

        var image = rt.gameObject.AddComponent<Image>();
        image.color = compassDimColor;
        image.raycastTarget = false;
    }

    void AddTextShadow(TextMeshProUGUI tmp, float alpha)
    {
        tmp.fontMaterial.EnableKeyword("UNDERLAY_ON");
        tmp.fontMaterial.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, alpha));
        tmp.fontMaterial.SetFloat("_UnderlayOffsetX", 1f);
        tmp.fontMaterial.SetFloat("_UnderlayOffsetY", -1f);
        tmp.fontMaterial.SetFloat("_UnderlaySoftness", 0.4f);
    }

    static RectTransform MakeChild(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.AddComponent<RectTransform>();
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
