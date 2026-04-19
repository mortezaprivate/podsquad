using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD "Call / Sing" button. Mirrors pressing E — calls WhaleCall.TryCall() on click.
/// Styled to match the underwater ocean aesthetic with translucent blues and a gentle pulse.
///
/// Scene Setup:
///   1. In SampleScene, create: GameObject → UI → Canvas (Screen Space – Overlay).
///   2. Inside the Canvas, create: UI → Button – TextMeshPro. Name it "CallButton".
///   3. Position it bottom-centre (Anchor: bottom-centre, Pos Y ≈ 80).
///   4. Attach this CallButtonUI script to the "CallButton" GameObject.
///   5. In the Inspector:
///        whaleCall   → drag the player whale's WhaleCall component
///        buttonLabel → drag the TMP label inside the button
/// </summary>
[RequireComponent(typeof(Button))]
public class CallButtonUI : MonoBehaviour
{
    [Header("References")]
    [Tooltip("WhaleCall component on the player whale. Drag from the Hierarchy.")]
    public WhaleCall whaleCall;

    [Tooltip("TextMeshPro label on the button (optional; leave null to skip text changes).")]
    public TextMeshProUGUI buttonLabel;

    [Header("Appearance")]
    public string readyText    = "Call";
    public string cooldownText = "Calling";

    [Tooltip("Button background when ready — translucent ocean blue.")]
    public Color readyColor    = new Color(0.15f, 0.45f, 0.65f, 0.75f);

    [Tooltip("Button background during cooldown — dimmed blue-grey.")]
    public Color cooldownColor = new Color(0.25f, 0.35f, 0.42f, 0.55f);

    [Tooltip("Highlight color on hover — lighter aqua.")]
    public Color hoverColor    = new Color(0.25f, 0.60f, 0.80f, 0.85f);

    [Tooltip("Press color — bright flash.")]
    public Color pressColor    = new Color(0.50f, 0.85f, 1.00f, 0.90f);

    [Tooltip("Text color when ready.")]
    public Color readyTextColor    = new Color(0.85f, 0.95f, 1.00f, 1f);

    [Tooltip("Text color during cooldown.")]
    public Color cooldownTextColor = new Color(0.55f, 0.65f, 0.70f, 1f);

    [Header("Pulse Animation")]
    [Tooltip("Subtle alpha pulse on the ready button to draw attention.")]
    public bool  enablePulse  = true;
    public float pulseSpeed   = 2f;
    public float pulseAmount  = 0.08f;   // alpha oscillation range

    // ── Internal ──────────────────────────────────────────────────────────
    Button btn;
    Image  btnImage;
    bool   onCooldown;
    float  cooldownRemaining;
    float  cooldownTotal;

    // ── Lifecycle ──────────────────────────────────────────────────────────

    void Awake()
    {
        btn      = GetComponent<Button>();
        btnImage = GetComponent<Image>();
        btn.onClick.AddListener(OnCallButtonPressed);

        // Configure the full button color block
        var cols = btn.colors;
        cols.normalColor      = readyColor;
        cols.highlightedColor = hoverColor;
        cols.pressedColor     = pressColor;
        cols.disabledColor    = cooldownColor;
        cols.colorMultiplier  = 1f;
        cols.fadeDuration     = 0.15f;
        btn.colors = cols;

        SetButtonState(ready: true);
    }

    void OnEnable()
    {
        if (whaleCall != null)
            whaleCall.OnPingSent += HandlePingSent;
    }

    void OnDisable()
    {
        if (whaleCall != null)
            whaleCall.OnPingSent -= HandlePingSent;
    }

    // ── Cooldown display ──────────────────────────────────────────────────

    void HandlePingSent()
    {
        cooldownTotal     = whaleCall.pingCooldown;
        cooldownRemaining = cooldownTotal;
        onCooldown        = true;
        SetButtonState(ready: false);
    }

    void Update()
    {
        if (onCooldown)
        {
            cooldownRemaining -= Time.deltaTime;

            if (cooldownRemaining <= 0f)
            {
                onCooldown = false;
                SetButtonState(ready: true);
            }
        }
        else if (enablePulse && btnImage != null)
        {
            // Gentle breathing pulse on the ready button
            float pulse = Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
            Color c = readyColor;
            c.a = Mathf.Clamp01(c.a + pulse);
            btnImage.color = c;
        }
    }

    // ── Button callback ───────────────────────────────────────────────────

    void OnCallButtonPressed()
    {
        if (onCooldown || whaleCall == null) return;
        whaleCall.TryCall();
    }

    // ── Helpers ───────────────────────────────────────────────────────────

    void SetButtonState(bool ready)
    {
        btn.interactable = ready;

        if (buttonLabel != null)
        {
            buttonLabel.text  = ready ? readyText : cooldownText;
            buttonLabel.color = ready ? readyTextColor : cooldownTextColor;
        }

        var cols = btn.colors;
        cols.normalColor   = ready ? readyColor   : cooldownColor;
        cols.disabledColor = cooldownColor;
        btn.colors = cols;

        if (btnImage != null)
            btnImage.color = ready ? readyColor : cooldownColor;
    }
}
