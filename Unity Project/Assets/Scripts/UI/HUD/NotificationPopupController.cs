using System.Collections;
using TMPro;
using UnityEngine;

/* Controls temporary notification popups with fade and rise animations. */
public class NotificationPopupController : MonoBehaviour
{
    // Singleton instance for global access.
    public static NotificationPopupController Instance { get; private set; }

    [Header("References")]

    // Text element used to display popup messages.
    public TextMeshProUGUI popupText;

    // Canvas group used to fade the popup in and out.
    public CanvasGroup canvasGroup;

    // RectTransform used to animate popup movement.
    public RectTransform popupRect;

    [Header("Default Timing")]

    // Default fade in duration.
    public float defaultFadeInDuration = 0.25f;

    // Default time the popup remains visible.
    public float defaultVisibleDuration = 2.2f;

    // Default fade out duration.
    public float defaultFadeOutDuration = 0.6f;

    [Header("Animation")]

    // Distance the popup rises while visible.
    public float riseAmount = 20f;

    // Active popup animation coroutine.
    private Coroutine popupRoutine;

    // Starting anchored position of the popup.
    private Vector2 startAnchoredPosition;

    /* Sets up references and initializes the popup state. */
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // Use the popup text RectTransform if one was not assigned.
        if (popupRect == null && popupText != null)
            popupRect = popupText.GetComponent<RectTransform>();

        // Find or add a CanvasGroup for fading.
        if (canvasGroup == null && popupText != null)
            canvasGroup = popupText.GetComponent<CanvasGroup>();

        if (canvasGroup == null && popupText != null)
            canvasGroup = popupText.gameObject.AddComponent<CanvasGroup>();

        // Store the original popup position.
        if (popupRect != null)
            startAnchoredPosition = popupRect.anchoredPosition;

        HideInstantly();
    }

    /* Subscribes to pod join notification events. */
    void OnEnable()
    {
        EventBus.Subscribe<WhaleJoinedPodEvent>(OnWhaleJoinedPod);
    }

    /* Unsubscribes from pod join notification events. */
    void OnDisable()
    {
        EventBus.Unsubscribe<WhaleJoinedPodEvent>(OnWhaleJoinedPod);
    }

    /* Shows a notification when a whale joins the pod. */
    void OnWhaleJoinedPod(WhaleJoinedPodEvent joinedEvent)
    {
        Show($"{joinedEvent.whaleName} joined your pod!", 2.5f);
    }

    /* Shows a popup using default timing. */
    public void Show(string message)
    {
        Show(
            message,
            defaultVisibleDuration,
            defaultFadeInDuration,
            defaultFadeOutDuration
        );
    }

    /* Shows a popup with a custom visible duration. */
    public void Show(string message, float visibleDuration)
    {
        Show(
            message,
            visibleDuration,
            defaultFadeInDuration,
            defaultFadeOutDuration
        );
    }

    /* Shows a popup with custom timing values. */
    public void Show(string message, float visibleDuration, float fadeInDuration, float fadeOutDuration)
    {
        if (popupText == null || canvasGroup == null)
        {
            Debug.LogWarning("NotificationPopupController is missing popupText or canvasGroup.");
            return;
        }

        popupText.text = message;

        // Restart the popup animation if another popup is already showing.
        if (popupRoutine != null)
            StopCoroutine(popupRoutine);

        popupRoutine = StartCoroutine(ShowRoutine(
            visibleDuration,
            fadeInDuration,
            fadeOutDuration
        ));
    }

    /* Runs the full popup fade and rise animation. */
    IEnumerator ShowRoutine(float visibleDuration, float fadeInDuration, float fadeOutDuration)
    {
        if (popupRect != null)
            popupRect.anchoredPosition = startAnchoredPosition;

        yield return Fade(0f, 1f, fadeInDuration);

        float timer = 0f;

        // Keep popup visible while moving it upward.
        while (timer < visibleDuration)
        {
            timer += Time.deltaTime;

            if (popupRect != null)
            {
                float t = timer / visibleDuration;

                popupRect.anchoredPosition =
                    startAnchoredPosition + Vector2.up * (riseAmount * t);
            }

            yield return null;
        }

        yield return Fade(1f, 0f, fadeOutDuration);

        HideInstantly();

        popupRoutine = null;
    }

    /* Fades the popup canvas group between alpha values. */
    IEnumerator Fade(float from, float to, float duration)
    {
        if (duration <= 0f)
        {
            canvasGroup.alpha = to;
            yield break;
        }

        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.deltaTime;

            float t = timer / duration;

            canvasGroup.alpha = Mathf.Lerp(from, to, t);

            yield return null;
        }

        canvasGroup.alpha = to;
    }

    /* Immediately hides and resets the popup. */
    void HideInstantly()
    {
        if (canvasGroup != null)
            canvasGroup.alpha = 0f;

        if (popupRect != null)
            popupRect.anchoredPosition = startAnchoredPosition;
    }
}