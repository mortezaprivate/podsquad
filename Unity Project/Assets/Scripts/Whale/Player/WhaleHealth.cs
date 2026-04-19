using UnityEngine;
using UnityEngine.UI; // Required for accessing UI elements

public class WhaleHealth : MonoBehaviour
{
    [Header("Health Settings")]
    public float maxHealth = 100f;
    public float currentHealth;
    
    [Tooltip("The amount of health lost when hitting a ship (25 means 4 hits to die)")]
    public float damageFromShip = 25f;

    [Tooltip("How many seconds the whale is invincible after taking damage")]
    public float damageCooldown = 1.0f; // 1 second of invincibility
    
    private float lastDamageTime = -100f; // Track when we last took damage

    [Header("UI Elements")]
    [Tooltip("Drag your Health Bar UI Image here (the inner Fill Bar)")]
    public Image healthBarUI;
    
    // To store the original width of the bar for Sliced animation
    private float maxBarWidth;

    void Start()
    {
        // Initialize health
        currentHealth = maxHealth;
        
        // Record the maximum width of the UI bar so we know how long 100% is
        if (healthBarUI != null)
        {
            maxBarWidth = healthBarUI.rectTransform.rect.width;
        }

        UpdateHealthUI();
    }

    // Call this to reduce health
    public void TakeDamage(float damage)
    {
        // If the cooldown hasn't finished yet, ignore this damage!
        if (Time.time < lastDamageTime + damageCooldown)
        {
            return;
        }

        // Record the exact time we just took damage
        lastDamageTime = Time.time;

        currentHealth -= damage;

        // Prevent health from dropping below 0
        if (currentHealth < 0)
        {
            currentHealth = 0;
        }

        UpdateHealthUI();

        if (currentHealth <= 0)
        {
            // Handle what happens when the whale runs out of health
            Debug.Log("⚠️ The whale has lost all its health!");
        }
    }

    // A separate method for continuous damage like drowning, which ignores the 1-second invincibility timer
    public void TakeDrowningDamage(float damage)
    {
        currentHealth -= damage;

        if (currentHealth < 0)
        {
            currentHealth = 0;
        }

        UpdateHealthUI();

        if (currentHealth == 0)
        {
            Debug.Log("💀 The whale drowned!");
        }
    }

    // Updates the visuals of the health bar
    void UpdateHealthUI()
    {
        // Update the UI Bar width if it's assigned (for Sliced Images)
        if (healthBarUI != null)
        {
            // Calculate the percentage of health left (0.0 to 1.0)
            float percent = currentHealth / maxHealth;
            
            // Calculate the exact width in pixels the bar should be
            float targetWidth = maxBarWidth * percent;
            
            // Physically resize the width of the UI element
            healthBarUI.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, targetWidth);
        }
    }

    // --- TRIGGER DETECTION ---
    private void OnTriggerEnter(Collider other)
    {
        Debug.Log("[TRIGGER INTERSECTION] Whale touched by: " + other.gameObject.name);
        if (other.gameObject.CompareTag("Ship"))
        {
            TakeDamage(damageFromShip);
        }
    }
}