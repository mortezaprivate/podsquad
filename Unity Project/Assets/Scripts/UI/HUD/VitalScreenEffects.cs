using UnityEngine;
using UnityEngine.UI;

public class VitalScreenEffects : MonoBehaviour
{
    [Header("References")]
    [SerializeField] WhaleOxygen whaleOxygen;
    [SerializeField] WhaleHealth whaleHealth;

    [Header("UI")]
    [SerializeField] Image oxygenOverlay;
    [SerializeField] Image healthVignette;

    public float fadeSpeed = 2f;

    float currentOxygenAlpha;
    float currentHealthAlpha;

    void Update()
    {
        UpdateOxygenEffect();
        UpdateHealthEffect();
    }

    /* Changes the visual effects of drowning */
    void UpdateOxygenEffect()
    {
        // Oxygen remaining
        float oxygenPercent =
            whaleOxygen.currentOxygen / whaleOxygen.maxOxygen;

        float targetAlpha = 0f;
        float flashSpeed = 0f;

        // Determines the effect at different percentages of oxygen remaining
        if (oxygenPercent <= 0.4f)
        {
            if (oxygenPercent > 0.3f)
            {
                targetAlpha = 0.4f;
                flashSpeed = 5f;
            }
            else if (oxygenPercent > 0.2f)
            {
                targetAlpha = 0.6f;
                flashSpeed = 7f;
            }
            else if (oxygenPercent > 0.15f)
            {
                targetAlpha = 0.7f;
                flashSpeed = 9f;
            }
            else if (oxygenPercent > 0.1f)
            {
                targetAlpha = 0.9f;
                flashSpeed = 11f;    
            }
            else
            {
                targetAlpha = 1f;
                flashSpeed = 14f; 
            }
        }
        // Flashing effect
        float flash =
            (Mathf.Sin(Time.time * flashSpeed) + 1f) * 1f;

        float finalAlpha =
            targetAlpha * flash;

        // Smooth fade
        currentOxygenAlpha = Mathf.Lerp(
            currentOxygenAlpha,
            finalAlpha,
            Time.deltaTime * fadeSpeed
        );

        // Change colour
        Color c = oxygenOverlay.color;
        c.a = currentOxygenAlpha;
        oxygenOverlay.color = c;
    }

    /* Changes the visual effects at different health */
    void UpdateHealthEffect()
    {
        // Health remaining
        float healthPercent =
            whaleHealth.currentHealth / whaleHealth.maxHealth;

        float targetAlpha = 0f;

        // Determines the effect at different percentages of health remaining
        if (healthPercent <= 0.5f)
        {
            if (healthPercent > 0.4f)
            {
                targetAlpha = 0.2f;
            }
            else if (healthPercent > 0.3f)
            {
                targetAlpha = 0.3f;
            }
            else if (healthPercent > 0.2f)
            {
                targetAlpha = 0.5f;
            }
            else if (healthPercent > 0.1f)
            {
                targetAlpha = 0.6f;
            }
            else
            {
                targetAlpha = 0.8f;
            }
        }

        // Smooth fade
        currentHealthAlpha = Mathf.Lerp(
            currentHealthAlpha,
            targetAlpha,
            Time.deltaTime * fadeSpeed
        );

        // Change colour
        Color c = healthVignette.color;
        c.a = currentHealthAlpha;
        healthVignette.color = c;
    }
}