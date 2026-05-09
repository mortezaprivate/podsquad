using UnityEngine;
using UnityEngine.UI;

public class WhaleCallIndicatorUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Image whaleIcon;
    [SerializeField] private CanvasGroup readyLinesGroup;

    [Header("Icon Colours")]
    [SerializeField] private Color readyIconColour = Color.white;
    [SerializeField] private Color notReadyIconColour = new Color(0.45f, 0.45f, 0.45f, 0.45f);

    [Header("Fade")]
    [SerializeField] private float fadeSpeed = 6f;

    [Header("Ready Pop Animation")]
    [SerializeField] private float popDelay = 0.18f;
    [SerializeField] private float popScale = 1.25f;
    [SerializeField] private float popDuration = 0.22f;

    private bool isReady;
    private bool wasReady;

    private Vector3 originalLinesScale;

    private float popDelayTimer;
    private float popTimer;

    private bool waitingToPop;
    private bool isPopping;

    private void Awake()
    {
        if (readyLinesGroup != null)
        {
            originalLinesScale = readyLinesGroup.transform.localScale;
            readyLinesGroup.alpha = 0f;
            readyLinesGroup.interactable = false;
            readyLinesGroup.blocksRaycasts = false;
        }

        ApplyInstantVisualState();
    }

    private void Update()
    {
        UpdateIconColour();
        UpdateReadyLines();

        wasReady = isReady;
    }

    public void SetReady(bool ready)
    {
        isReady = ready;

        if (isReady && !wasReady)
        {
            StartReadyPopDelay();
        }

        if (!isReady)
        {
            waitingToPop = false;
            isPopping = false;

            if (readyLinesGroup != null)
                readyLinesGroup.transform.localScale = originalLinesScale;
        }
    }

    private void StartReadyPopDelay()
    {
        popDelayTimer = 0f;
        popTimer = 0f;
        waitingToPop = true;
        isPopping = false;

        if (readyLinesGroup != null)
            readyLinesGroup.transform.localScale = originalLinesScale;
    }

    private void StartReadyPop()
    {
        popTimer = 0f;
        waitingToPop = false;
        isPopping = true;
    }

    private void UpdateIconColour()
    {
        if (whaleIcon == null) return;

        Color targetColour = isReady ? readyIconColour : notReadyIconColour;

        whaleIcon.color = Color.Lerp(
            whaleIcon.color,
            targetColour,
            Time.deltaTime * fadeSpeed
        );
    }

    private void UpdateReadyLines()
    {
        if (readyLinesGroup == null) return;

        float targetAlpha = isReady ? 1f : 0f;

        readyLinesGroup.alpha = Mathf.MoveTowards(
            readyLinesGroup.alpha,
            targetAlpha,
            Time.deltaTime * fadeSpeed
        );

        if (waitingToPop)
        {
            popDelayTimer += Time.deltaTime;

            if (popDelayTimer >= popDelay)
                StartReadyPop();

            readyLinesGroup.transform.localScale = originalLinesScale;
            return;
        }

        if (isPopping)
        {
            popTimer += Time.deltaTime;

            float t = Mathf.Clamp01(popTimer / popDuration);

            float popCurve = Mathf.Sin(t * Mathf.PI);
            float scale = Mathf.Lerp(1f, popScale, popCurve);

            readyLinesGroup.transform.localScale = originalLinesScale * scale;

            if (t >= 1f)
            {
                isPopping = false;
                readyLinesGroup.transform.localScale = originalLinesScale;
            }

            return;
        }

        readyLinesGroup.transform.localScale = Vector3.Lerp(
            readyLinesGroup.transform.localScale,
            originalLinesScale,
            Time.deltaTime * fadeSpeed
        );
    }

    private void ApplyInstantVisualState()
    {
        if (whaleIcon != null)
        {
            whaleIcon.color = isReady ? readyIconColour : notReadyIconColour;
        }

        if (readyLinesGroup != null)
        {
            readyLinesGroup.alpha = isReady ? 1f : 0f;
            readyLinesGroup.transform.localScale = originalLinesScale;
        }
    }
}