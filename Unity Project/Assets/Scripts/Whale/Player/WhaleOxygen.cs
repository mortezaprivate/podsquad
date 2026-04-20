using UnityEngine;

public class WhaleOxygen : MonoBehaviour
{
    public float maxOxygen = 100f;
    public float currentOxygen;
    public float oxygenDrainRate = 15f;
    public float oxygenRefillRate = 30f;
    public float drownDamageRate = 15f;
    public Transform oceanSurface;
    public UnityEngine.UI.Image oxygenBarUI;
    
    // Flag to prevent the console from spamming 
    private bool outOfOxygenLogged = false;

    private float maxBarWidth;

    void Start()
    {
        // Starting oxygen
        currentOxygen = maxOxygen;
        
        // Maximum width of UI tracked
        if (oxygenBarUI != null)
        {
            maxBarWidth = oxygenBarUI.rectTransform.rect.width;
        }
    }

    void Update()
    {
        // If there isn't an ocean surface assigned, return
        if (oceanSurface == null)
        {
            return;
        }

        // Check position of the whale and ocean
        if (transform.position.y < oceanSurface.position.y)
        {
            // Whale is under water, so drain
            currentOxygen -= oxygenDrainRate * Time.deltaTime;
        }
        else
        {
            // Whale is above water, so refill
            currentOxygen += oxygenRefillRate * Time.deltaTime;
            
            // Reset flag when above 0
            if (currentOxygen > 0)
            {
               outOfOxygenLogged = false; 
            }
        }

        // Keep the oxygen safely between 0 and maxOxygen
        currentOxygen = Mathf.Clamp(currentOxygen, 0f, maxOxygen);

        // Update the UI Bar width if it's assigned (for Sliced Images)
        if (oxygenBarUI != null)
        {
            // Percentage of oxygen left
            float percent = currentOxygen / maxOxygen;
            
            // Width of the bar
            float targetWidth = maxBarWidth * percent;
            
            // Resize the width of the UI element
            oxygenBarUI.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, targetWidth);
        }

        // No more oxygen
        if (currentOxygen <= 0f)
        {
            if (!outOfOxygenLogged)
            {
                Debug.Log("The whale is drowning!");
                // Flag to prevent console from spamming when held down
                outOfOxygenLogged = true;
            }

            // Deal continuous damage
            WhaleHealth healthScript = GetComponent<WhaleHealth>();
            if (healthScript != null)
            {
                // Multiply by deltaTime so it's damage per second
                healthScript.TakeDrowningDamage(drownDamageRate * Time.deltaTime);
            }
        }
    }
}
