using UnityEngine;
using UnityEngine.UI;

public class WhaleStamina : MonoBehaviour
{
    [Header("Stamina Settings")]
    public float maxStamina = 100f;
    public float currentStamina;
    public float staminaDrainRate = 20f;    // How much stamina lost per second while sprinting
    public float staminaRegenRate = 15f;    // How much stamina recovered per second when not sprinting
    [Tooltip("Stamina must recharge to this percentage before sprinting is allowed again")]
    public float exhaustionThreshold = 20f; // Must recharge to 20% before you can sprint again

    [Header("Sprint Settings")]
    public float sprintMultiplier = 1.8f;   // How much faster the whale goes while sprinting

    [Header("UI Elements")]
    [Tooltip("Drag your Stamina Bar UI Image here (the inner Fill Bar)")]
    public Image staminaBarUI;

    // Internal state
    private float maxBarWidth;
    private bool isExhausted = false;       // If true, the whale ran out of stamina and must wait to recharge

    // Other scripts can read this to know if the whale is currently sprinting
    [HideInInspector] public bool isSprinting = false;

    void Start()
    {
        currentStamina = maxStamina;

        // Record the maximum width of the UI bar
        if (staminaBarUI != null)
        {
            maxBarWidth = staminaBarUI.rectTransform.rect.width;
        }
    }

    void Update()
    {
        // Read shift key directly from the keyboard
        var kb = UnityEngine.InputSystem.Keyboard.current;
        bool wantsSprint = kb != null && kb.leftShiftKey.isPressed;

        // If we ran out of stamina, the whale is "exhausted" and can't sprint
        // until the bar recharges past the exhaustion threshold
        if (isExhausted)
        {
            if (currentStamina >= exhaustionThreshold)
            {
                isExhausted = false; // Recovered enough to sprint again
            }
            wantsSprint = false; // Force no sprint while exhausted
        }

        if (wantsSprint && currentStamina > 0f)
        {
            // Sprinting! Drain stamina
            isSprinting = true;
            currentStamina -= staminaDrainRate * Time.deltaTime;

            if (currentStamina <= 0f)
            {
                currentStamina = 0f;
                isExhausted = true;
                isSprinting = false;
                Debug.Log("⚡ Stamina depleted! The whale is exhausted.");
            }
        }
        else
        {
            // Not sprinting — regenerate stamina
            isSprinting = false;
            currentStamina += staminaRegenRate * Time.deltaTime;
        }

        // Clamp stamina between 0 and max
        currentStamina = Mathf.Clamp(currentStamina, 0f, maxStamina);

        // Update the UI bar width
        if (staminaBarUI != null)
        {
            float percent = currentStamina / maxStamina;
            float targetWidth = maxBarWidth * percent;
            staminaBarUI.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, targetWidth);
        }
    }
}
