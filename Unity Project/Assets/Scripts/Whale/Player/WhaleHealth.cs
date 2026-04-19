using UnityEngine;
using UnityEngine.UI; // Required for accessing UI elements

public class WhaleHealth : MonoBehaviour
{
    [Header("Health Settings")]
    public int maxHealth = 3;
    private int currentHealth;

    [Header("UI Elements")]
    public Image[] hearts;      // Array to hold your heart UI images
    public Sprite fullHeart;    // The red/full heart sprite
    public Sprite hollowHeart;  // The empty/hollow heart sprite

    void Start()
    {
        // Initialize health
        currentHealth = maxHealth;
        UpdateHealthUI();
    }

    // Call this to reduce health
    public void TakeDamage(int damage)
    {
        currentHealth -= damage;

        // Prevent health from dropping below 0
        if (currentHealth < 0)
        {
            currentHealth = 0;
        }

        UpdateHealthUI();

        if (currentHealth == 0)
        {
            // Handle what happens when the whale runs out of health
            Debug.Log("The whale has lost all its hearts!");
        }
    }

    // Updates the visuals of the hearts
    void UpdateHealthUI()
    {
        for (int i = 0; i < hearts.Length; i++)
        {
            // If the current index is less than the current health, show a full heart
            if (i < currentHealth)
            {
                hearts[i].sprite = fullHeart;
            }
            // Otherwise, show the hollow heart
            else
            {
                hearts[i].sprite = hollowHeart;
            }

            // Ensure we only display hearts up to the maxHealth limit
            if (i < maxHealth)
            {
                hearts[i].enabled = true;
            }
            else
            {
                hearts[i].enabled = false;
            }
        }
    }

    // // --- TRIGGER DETECTION ---
    private void OnTriggerEnter(Collider other)
    {
        Debug.Log("[TRIGGER INTERSECTION] Whale touched by: " + other.gameObject.name);
        if (other.gameObject.CompareTag("Ship"))
        {
            TakeDamage(1);
        }
    }
}