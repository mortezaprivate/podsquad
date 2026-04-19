using UnityEngine;

public class WhaleOxygen : MonoBehaviour
{
    [Header("Oxygen Settings")]
    public float maxOxygen = 100f;
    public float currentOxygen;
    public float oxygenDrainRate = 15f; // How much oxygen lost per second underwater
    public float oxygenRefillRate = 30f; // How much oxygen gained per second above water

    [Header("Environment References")]
    [Tooltip("Drag the Ocean Surface object here. The script uses its Y position to check if underwater.")]
    public Transform oceanSurface;
    
    [Header("UI Elements")]
    [Tooltip("Drag your Radial Oxygen Ring UI Image here")]
    public UnityEngine.UI.Image oxygenRingUI;
    
    // To prevent the console from being spammed 60 times a second when at 0
    private bool outOfOxygenLogged = false;

    void Start()
    {
        // Start with full oxygen
        currentOxygen = maxOxygen;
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

        // Update the UI Ring if it's assigned
        if (oxygenRingUI != null)
        {
            oxygenRingUI.fillAmount = currentOxygen / maxOxygen;
        }

        // Detect when no oxygen remains and log it
        if (currentOxygen <= 0f && !outOfOxygenLogged)
        {
            Debug.Log("⚠️ The whale has run out of oxygen!");
            outOfOxygenLogged = true; // Mark as logged so it doesn't spam the console
            
            // You can optionally connect this to WhaleHealth later to take damage
            // GetComponent<WhaleHealth>().TakeDamage(1);
        }
    }
}
