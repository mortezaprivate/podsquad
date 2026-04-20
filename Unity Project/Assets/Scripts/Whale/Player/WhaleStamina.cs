using UnityEngine;
using UnityEngine.UI;

public class WhaleStamina : MonoBehaviour
{
    public float maxStamina = 100f;
    public float currentStamina;
    public float staminaDrainRate = 20f;
    public float staminaRegenRate = 15f;
    public float exhaustionThreshold = 20f;

    public float sprintMultiplier = 1.8f;

    public Image staminaBarUI;

    private float maxBarWidth;
    private bool isExhausted = false;

    public bool isSprinting = false;

    void Start()
    {
        // Starting stamina
        currentStamina = maxStamina;

        // Maximum width of UI tracked
        if (staminaBarUI != null)
        {
            maxBarWidth = staminaBarUI.rectTransform.rect.width;
        }
    }

    void Update()
    {
        // Get shift key from keyboard
        var kb = UnityEngine.InputSystem.Keyboard.current;
        bool wantsSprint = kb != null && kb.leftShiftKey.isPressed;

        if (isExhausted)
        {
            if (currentStamina >= exhaustionThreshold)
            {
                // Can sprint again
                isExhausted = false;
            }
            // Can't sprint due to running out of stamina
            wantsSprint = false;
        }

        // Can sprint
        if (wantsSprint && currentStamina > 0f)
        {
            isSprinting = true;
            currentStamina -= staminaDrainRate * Time.deltaTime;

            if (currentStamina <= 0f)
            {
                currentStamina = 0f;
                isExhausted = true;
                isSprinting = false;
                Debug.Log("No more stamina!");
            }
        }
        else
        {
            // Regenerating stamina
            isSprinting = false;
            currentStamina += staminaRegenRate * Time.deltaTime;
        }

        // Keep stamina between 0 and max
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
