using UnityEngine;
using UnityEngine.UI;

/* Controls the whale call cooldown indicator icon and ready-line animation. */
public class WhaleCallIndicatorUI : MonoBehaviour
{
    [Header("References")]

    // Whale icon image that changes colour based on readiness.
    [SerializeField] private Image whaleIcon;

    // Canvas group containing the ready sound-wave lines.
    [SerializeField] private CanvasGroup readyLinesGroup;

    [Header("Icon Colours")]

    // Icon colour when the whale call is ready.
    [SerializeField] private Color readyIconColour = Color.white;

    // Icon colour when the whale call is on cooldown.
    [SerializeField] private Color notReadyIconColour = new Color(0.45f, 0.45f, 0.45f, 0.45f);

    [Header("Fade")]

    // Speed used for fading icon and lines.
    [SerializeField] private float fadeSpeed = 6f;

    [Header("Ready Pop Animation")]

    // Delay before the ready lines pop after becoming ready.
    [SerializeField] private float popDelay = 0.18f;

    // Maximum scale used during the ready pop.
    [SerializeField] private float popScale = 1.25f;

    // Duration of the ready pop animation.
    [SerializeField] private float popDuration = 0.22f;

    // Whether the whale call is currently ready.
    private bool isReady;

    // Whether the whale call was ready during the previous frame.
    private bool wasReady;

    // Original scale of the ready lines group.
    private Vector3 originalLinesScale;

    // Timer used before starting the pop animation.
    private float popDelayTimer;

    // Timer used during the pop animation.
    private float popTimer;

    // Whether the indicator is waiting to start the pop animation.
    private bool waitingToPop;

    // Whether the pop animation is currently playing.
    private bool isPopping;

    /* Initializes ready-line visuals and applies the starting state. */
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

    /* Updates icon colour and ready-line animation every frame. */
    private void Update()
    {
        UpdateIconColour();
        UpdateReadyLines();

        wasReady = isReady;
    }

    /* Sets whether the whale call is ready. */
    public void SetReady(bool ready)
    {
        isReady = ready;

        // Start the ready pop when changing from not ready to ready.
        if (isReady && !wasReady)
        {
            StartReadyPopDelay();
        }

        // Reset pop animation when no longer ready.
        if (!isReady)
        {
            waitingToPop = false;
            isPopping = false;

            if (readyLinesGroup != null)
                readyLinesGroup.transform.localScale = originalLinesScale;
        }
    }

    /* Starts the delay before the ready pop animation. */
    private void StartReadyPopDelay()
    {
        popDelayTimer = 0f;
        popTimer = 0f;
        waitingToPop = true;
        isPopping = false;

        if (readyLinesGroup != null)
            readyLinesGroup.transform.localScale = originalLinesScale;
    }

    /* Starts the ready pop animation. */
    private void StartReadyPop()
    {
        popTimer = 0f;
        waitingToPop = false;
        isPopping = true;
    }

    /* Smoothly updates the whale icon colour. */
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

    /* Smoothly updates the ready-line fade and pop animation. */
    private void UpdateReadyLines()
    {
        if (readyLinesGroup == null) return;

        float targetAlpha = isReady ? 1f : 0f;

        readyLinesGroup.alpha = Mathf.MoveTowards(
            readyLinesGroup.alpha,
            targetAlpha,
            Time.deltaTime * fadeSpeed
        );

        // Wait briefly before triggering the pop animation.
        if (waitingToPop)
        {
            popDelayTimer += Time.deltaTime;

            if (popDelayTimer >= popDelay)
                StartReadyPop();

            readyLinesGroup.transform.localScale = originalLinesScale;
            return;
        }

        // Play the pop animation.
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

        // Return ready lines to normal scale.
        readyLinesGroup.transform.localScale = Vector3.Lerp(
            readyLinesGroup.transform.localScale,
            originalLinesScale,
            Time.deltaTime * fadeSpeed
        );
    }

    /* Immediately applies the current readiness visual state. */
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