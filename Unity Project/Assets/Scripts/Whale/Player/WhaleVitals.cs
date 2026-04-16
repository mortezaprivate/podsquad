using System;
using UnityEngine;

/// <summary>
/// Manages oxygen and health for the player whale.
/// Encounters modify oxygenDrainMultiplier, canSurface, etc.
/// UI scripts subscribe to the C# events.
/// </summary>
public class WhaleVitals : MonoBehaviour
{
    [Header("Oxygen")]
    public float maxOxygen = 100f;
    public float oxygen = 100f;
    public float oxygenDrainRate = 5f;      // per second while submerged
    public float oxygenRefillRate = 30f;    // per second while at surface
    public float surfaceThreshold = 0.3f;   // Y offset above wave height to count as "surfaced"

    [Header("Health")]
    public int maxHealth = 3;
    public int health = 3;

    [Header("State (modified by encounters)")]
    public float oxygenDrainMultiplier = 1f;
    public bool canSurface = true;

    [Header("References")]
    public OceanWavesStylised ocean;

    // C# events for direct subscribers (UI, audio, vignette)
    public event Action<float, float> OnOxygenChanged;  // (current, max)
    public event Action<int, int> OnHealthChanged;       // (current, max)
    public event Action<string> OnDied;

    bool isSubmerged;
    bool wasSubmerged;

    void Update()
    {
        UpdateSurfaceState();
        UpdateOxygen();
    }

    void UpdateSurfaceState()
    {
        float surfaceY = 0f;
        if (ocean != null)
        {
            float t = Application.isPlaying ? Time.time * ocean.speed : 0f;
            surfaceY = ocean.transform.position.y +
                       ocean.SampleHeight(transform.position.x, transform.position.z, t);
        }

        isSubmerged = transform.position.y < surfaceY - surfaceThreshold;

        if (isSubmerged && !wasSubmerged)
            EventBus.Publish(new SubmergedEvent());
        else if (!isSubmerged && wasSubmerged)
            EventBus.Publish(new SurfacedEvent());

        wasSubmerged = isSubmerged;
    }

    void UpdateOxygen()
    {
        if (isSubmerged)
        {
            oxygen -= oxygenDrainRate * oxygenDrainMultiplier * Time.deltaTime;
        }
        else if (canSurface)
        {
            oxygen += oxygenRefillRate * Time.deltaTime;
        }

        oxygen = Mathf.Clamp(oxygen, 0f, maxOxygen);

        OnOxygenChanged?.Invoke(oxygen, maxOxygen);
        EventBus.Publish(new OxygenChangedEvent { oxygen = oxygen, maxOxygen = maxOxygen });

        // Oxygen depleted — take damage
        if (oxygen <= 0f)
        {
            TakeDamage(1);
            oxygen = maxOxygen * 0.2f; // gasp: small refill to avoid instant death loop
        }
    }

    public void TakeDamage(int amount)
    {
        health = Mathf.Max(0, health - amount);
        OnHealthChanged?.Invoke(health, maxHealth);
        EventBus.Publish(new HealthChangedEvent { health = health, maxHealth = maxHealth });

        if (health <= 0)
        {
            OnDied?.Invoke("oxygen");
            EventBus.Publish(new WhaleKilledEvent { cause = "oxygen" });
            GameManager.Instance?.SetState(GameState.GameOver);
        }
    }

    public void Heal(int amount)
    {
        health = Mathf.Min(maxHealth, health + amount);
        OnHealthChanged?.Invoke(health, maxHealth);
    }
}
