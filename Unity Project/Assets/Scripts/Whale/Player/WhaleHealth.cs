using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;

public class WhaleHealth : MonoBehaviour
{
    public float maxHealth = 10f;
    public float currentHealth;
    public float damageFromShip = 25f;

    public float damageFromPlastic = 10f;
    public float damageCooldown = 1.0f;
    
    private float lastDamageTime = -100f;
    public Image healthBarUI;
    private float maxBarWidth;

    public AudioClip[] hitWhaleClips;
    public AudioClip[] plasticHitClips;
    public AudioMixerGroup soundFXMixerGroup;

    private bool hasShownFirstDamagePopup = false;

    private GameManager gameManager;

    [Header("Screen Feedback")]
    public SonarDamageScreenFlash screenFlash;

    void Start()
    {
        // Starting Health
        currentHealth = maxHealth;

        gameManager = GameManager.Instance;
        
        // Record the maximum width of the UI bar so we know how long 100% is
        if (healthBarUI != null)
        {
            maxBarWidth = healthBarUI.rectTransform.rect.width;
        }

        UpdateHealthUI();
    }

    /* Handles the damage taken by the whale from collisions */
    public bool TakeDamage(float damage)
    {
        // Cooldown for damage
        if (Time.time < lastDamageTime + damageCooldown)
        {
            return false;
        }

        // Record time when damage was taken
        lastDamageTime = Time.time;

        currentHealth -= damage;

        // Prevent health from dropping below 0
        if (currentHealth < 0)
        {
            currentHealth = 0;
        }

        UpdateHealthUI();

        // Whale dies
        if (currentHealth <= 0)
        {
            gameManager.SetState(GameState.GameOver);
            Debug.Log("Whale has died!");
        }
        return true;
    }

    /* Handles damage taken by the whale from drowning */
    public void TakeDrowningDamage(float damage)
    {
        currentHealth -= damage;

        if (currentHealth < 0)
        {
            currentHealth = 0;
        }

        UpdateHealthUI();

        // Whale dies
        if (currentHealth <= 0 && gameManager.state != GameState.GameOver)
        {
            gameManager.SetState(GameState.GameOver);
            Debug.Log("Whale has drowned!");
        }
    }

    /* Updates the visuals of the health bar */
    void UpdateHealthUI()
    {
        // Update the UI Bar width if assigned
        if (healthBarUI != null)
        {
            // Percentage of health left
            float percent = currentHealth / maxHealth;
            
            // Width of the bar
            float targetWidth = maxBarWidth * percent;
            
            // Resize the width of the UI element
            healthBarUI.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, targetWidth);
        }
    }

    /* Detects whether the whale has collided with any objects with tags */
    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.CompareTag("Ship"))
        {
            TakeDamage(damageFromShip);
        } else if (other.gameObject.tag == "Plastic")
        {
            if (TakeDamage(damageFromPlastic))
            {
                if (screenFlash != null)
                {
                    screenFlash.Pulse(1f);
                }

                ShowFirstDamagePopup();

                // Play audio
                TryPlayPlasticHitClip();
            }
        }
    }

     /* Handles the damage taken by the sonar */
    public void TakeSonarDamage(float damage)
    {
        Debug.Log($"TakeSonarDamage called. Damage: {damage:F1}, health before: {currentHealth:F1}");

        currentHealth -= damage;

        if (currentHealth < 0)
        {
            currentHealth = 0;
        }

        UpdateHealthUI();

        Debug.Log($"Health after sonar damage: {currentHealth:F1}");

        // Whale has died
        if (currentHealth <= 0 && gameManager.state != GameState.GameOver)
        {
            gameManager.SetState(GameState.GameOver);
            Debug.Log("Whale has died from sonar!");
        }
    }

    /* Display a message at the first damage instance */
    private void ShowFirstDamagePopup()
    {
        if (hasShownFirstDamagePopup)
            return;

        hasShownFirstDamagePopup = true;

        if (NotificationPopupController.Instance != null)
        {
            NotificationPopupController.Instance.Show(
                "You are hurt! Avoid rubbish, ships and other hazards to survive.",
                3f
            );
        }
    }

    /* Handles the audio for interacting with a plastic object */
    private void TryPlayPlasticHitClip()
    {
        if (plasticHitClips == null || plasticHitClips.Length == 0)
            return;

        if (SoundFXManager.instance == null)
        {
            Debug.LogWarning("No SoundFXManager instance found. Cannot play hit whale clip.");
            return;
        }

        // play plastic sound
        SoundFXManager.instance.PlayRandomSoundFXClipWithFade(plasticHitClips, transform, 0.7f, 0.05f, 0.2f, null, soundFXMixerGroup);

        
        // play whale hurt 30% chance by default
        if (Random.value > 0.4f)
            return;

        if (hitWhaleClips == null || hitWhaleClips.Length == 0)
            return;

        SoundFXManager.instance.PlayWhaleCall(hitWhaleClips, transform, 0.8f, 0f, 0.15f);
    }
}
