using UnityEngine;
using UnityEngine.Audio;

public class WhaleOxygen : MonoBehaviour
{
    public float maxOxygen = 10f;
    public float currentOxygen;
    public float oxygenDrainRate = 100f;
    public float oxygenRefillRate = 30f;
    public float drownDamageRate = 100f;
    public float oceanSurfaceOffset = 1.1f;
    public Transform oceanSurface;
    public UnityEngine.UI.Image oxygenBarUI;

    public AudioClip[] surfacingSounds;
    public float surfacingSoundCooldown = 2f;
    public AudioMixerGroup soundFXAudioMixer;


    private bool wasUnderwater = false;
    private float lastSurfacingSoundTime = -999f;
    
    // Flag to prevent the console from spamming 
    private bool outOfOxygenLogged = false;

    private float maxBarWidth;

    void Start()
    {
        // FORCE FAST DROWNING FOR TESTING
        maxOxygen = 10f;
        currentOxygen = 5f;      // Starts with 5 units of oxygen
        oxygenDrainRate = 2.5f;  // Drains in 2 seconds
        drownDamageRate = 100f;  // Kills fast once oxygen hits 0
        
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

        // Determine state
        bool isUnderwater = transform.position.y < (oceanSurface.position.y - oceanSurfaceOffset);

        if (isUnderwater)
        {
            // Drain oxygen
            currentOxygen -= oxygenDrainRate * Time.deltaTime;

            // Track that we are underwater
            wasUnderwater = true;
        }
        else
        {
            // JUST surfaced (transition check)
            if (wasUnderwater && Time.time - lastSurfacingSoundTime >= surfacingSoundCooldown)
            {
                SoundFXManager.instance.PlayRandomSoundFXClipWithFade(surfacingSounds, transform, 0.4f, 0.3f, 1f, null, soundFXAudioMixer);
                lastSurfacingSoundTime = Time.time;
            }

            wasUnderwater = false;

            // Refill oxygen
            currentOxygen += oxygenRefillRate * Time.deltaTime;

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
