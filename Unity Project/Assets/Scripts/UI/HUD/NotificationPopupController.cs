using System.Collections;
using TMPro;
using UnityEngine;

public class NotificationPopupController : MonoBehaviour
{
    public static NotificationPopupController Instance { get; private set; }

    [Header("References")]
    public TextMeshProUGUI popupText;
    public CanvasGroup canvasGroup;
    public RectTransform popupRect;

    [Header("Default Timing")]
    public float defaultFadeInDuration = 0.25f;
    public float defaultVisibleDuration = 2.2f;
    public float defaultFadeOutDuration = 0.6f;

    [Header("Animation")]
    public float riseAmount = 20f;

    private Coroutine popupRoutine;
    private Vector2 startAnchoredPosition;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (popupRect == null && popupText != null)
            popupRect = popupText.GetComponent<RectTransform>();

        if (canvasGroup == null && popupText != null)
            canvasGroup = popupText.GetComponent<CanvasGroup>();

        if (canvasGroup == null && popupText != null)
            canvasGroup = popupText.gameObject.AddComponent<CanvasGroup>();

        if (popupRect != null)
            startAnchoredPosition = popupRect.anchoredPosition;

        HideInstantly();
    }

    void OnEnable()
    {
        EventBus.Subscribe<WhaleJoinedPodEvent>(OnWhaleJoinedPod);
    }

    void OnDisable()
    {
        EventBus.Unsubscribe<WhaleJoinedPodEvent>(OnWhaleJoinedPod);
    }

    void OnWhaleJoinedPod(WhaleJoinedPodEvent joinedEvent)
    {
        Show($"{joinedEvent.whaleName} joined your pod!", 2.5f);
    }

    public void Show(string message)
    {
        Show(
            message,
            defaultVisibleDuration,
            defaultFadeInDuration,
            defaultFadeOutDuration
        );
    }

    public void Show(string message, float visibleDuration)
    {
        Show(
            message,
            visibleDuration,
            defaultFadeInDuration,
            defaultFadeOutDuration
        );
    }

    public void Show(string message, float visibleDuration, float fadeInDuration, float fadeOutDuration)
    {
        if (popupText == null || canvasGroup == null)
        {
            Debug.LogWarning("NotificationPopupController is missing popupText or canvasGroup.");
            return;
        }

        popupText.text = message;

        if (popupRoutine != null)
            StopCoroutine(popupRoutine);

        popupRoutine = StartCoroutine(ShowRoutine(
            visibleDuration,
            fadeInDuration,
            fadeOutDuration
        ));
    }

    IEnumerator ShowRoutine(float visibleDuration, float fadeInDuration, float fadeOutDuration)
    {
        if (popupRect != null)
            popupRect.anchoredPosition = startAnchoredPosition;

        yield return Fade(0f, 1f, fadeInDuration);

        float timer = 0f;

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

    void HideInstantly()
    {
        if (canvasGroup != null)
            canvasGroup.alpha = 0f;

        if (popupRect != null)
            popupRect.anchoredPosition = startAnchoredPosition;
    }
}