using UnityEngine;

public class WhaleOxygen : MonoBehaviour
{
    [Header("Oxygen Settings")]
    public float maxOxygen = 100f;
    public float currentOxygen;
    public float oxygenDrainRate = 15f; // How much oxygen lost per second underwater
    public float oxygenRefillRate = 30f; // How much oxygen gained per second above water
    [Tooltip("How much health is lost per second when out of oxygen")]
    public float drownDamageRate = 15f;

    [Header("Environment References")]
    [Tooltip("Drag the Ocean Surface object here. The script uses its Y position to check if underwater.")]
    public Transform oceanSurface;
    
    [Header("UI Elements")]
    [Tooltip("Drag your Oxygen Bar UI Image here")]
    public UnityEngine.UI.Image oxygenBarUI;
    
    // To prevent the console from being spammed 60 times a second when at 0
    private bool outOfOxygenLogged = false;

    // To store the original width of the bar for Sliced animation
    private float maxBarWidth;

    void Start()
    {
        // Start with full oxygen
        currentOxygen = maxOxygen;
        
        // Record the maximum width of the UI bar so we know how long 100% is
        if (oxygenBarUI != null)
        {
            maxBarWidth = oxygenBarUI.rectTransform.rect.width;
        }
    }

    void Update()
    {
        if (oceanSurface == null)
        {
            Debug.LogWarning("Ocean surface object is not assigned in the WhaleOxygen script!");
            return;
        }

        // Check if the whale's Y position is lower than the ocean's Y position
        if (transform.position.y < oceanSurface.position.y)
        {
            // Whale is underwater, drain oxygen
            currentOxygen -= oxygenDrainRate * Time.deltaTime;
        }
        else
        {
            // Whale is above water, refill oxygen
            currentOxygen += oxygenRefillRate * Time.deltaTime;
            
            // If they got completely to 0 but came back up, reset the warning flag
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
            // Calculate the percentage of oxygen left (0.0 to 1.0)
            float percent = currentOxygen / maxOxygen;
            
            // Calculate the exact width in pixels the bar should be
            float targetWidth = maxBarWidth * percent;
            
            // Physically resize the width of the UI element
            oxygenBarUI.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, targetWidth);
        }

        // Detect when no oxygen remains and handle taking damage
        if (currentOxygen <= 0f)
        {
            if (!outOfOxygenLogged)
            {
                Debug.Log("⚠️ The whale has run out of oxygen and is taking damage!");
                outOfOxygenLogged = true; // Mark as logged so the text doesn't spam
            }

            // Grab the health script on this same object and deal continuous damage
            WhaleHealth healthScript = GetComponent<WhaleHealth>();
            if (healthScript != null)
            {
                // Multiply by Time.deltaTime so the damage operates smoothly per-second rather than per-frame
                healthScript.TakeDrowningDamage(drownDamageRate * Time.deltaTime);
            }
        }
    }
}
