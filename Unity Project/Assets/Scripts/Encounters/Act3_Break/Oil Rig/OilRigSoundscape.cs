using System.Collections;
using UnityEngine;
using UnityEngine.Audio;

/* Controls oil rig ambience, drilling pulses, damage, and environmental audio effects. */
public class OilRigSoundscape : MonoBehaviour
{
    [Header("Player")]

    // Reference to the player whale.
    public Transform playerWhale;

    [Header("Mixer")]

    // Audio mixer group used for oil rig sounds.
    public AudioMixerGroup oilRigMixerGroup;

    [Header("Proximity Volume")]

    // Maximum hearing distance for the oil rig.
    public float maxHearingDistance = 220f;

    // Distance where oil rig sounds reach full volume.
    public float minHearingDistance = 35f;

    // Maximum overall volume multiplier.
    [Range(0f, 1f)]
    public float maxOverallVolume = 1f;

    [Header("Ambient Loop")]

    // Continuous ambient loop clip.
    public AudioClip ambientLoop;

    // Ambient loop volume multiplier.
    [Range(0f, 1f)]
    public float ambientVolume = 0.7f;

    [Header("Random Rig Sounds")]

    // Random environmental oil rig sound clips.
    public AudioClip[] randomClips;

    // Minimum delay between random sounds.
    public float minRandomDelay = 2f;

    // Maximum delay between random sounds.
    public float maxRandomDelay = 6f;

    // Minimum random sound volume.
    [Range(0f, 1f)]
    public float randomMinVolume = 0.35f;

    // Maximum random sound volume.
    [Range(0f, 1f)]
    public float randomMaxVolume = 0.85f;

    // Fade in duration for random sounds.
    public float randomFadeInTime = 0.15f;

    // Fade out duration for random sounds.
    public float randomFadeOutTime = 0.35f;

    [Header("Environment Noise")]

    // Whether the oil rig contributes to global boat noise.
    public bool contributesToBoatNoise = true;

    [Header("Drilling Pulse")]

    // Whether drilling pulse effects are enabled.
    public bool enableDrillingPulse = true;

    // Minimum delay between drilling pulses.
    public float minDrillingPulseDelay = 3f;

    // Maximum delay between drilling pulses.
    public float maxDrillingPulseDelay = 7f;

    [Tooltip("How strong the screen shake is when close to the rig.")]

    // Maximum screen shake intensity.
    public float maxShakeIntensity = 0.25f;

    // Duration of the drilling shake effect.
    public float shakeDuration = 0.35f;

    [Tooltip("Optional rumble clip that plays with the shake.")]

    // Optional drilling rumble sound effect.
    public AudioClip drillingRumbleClip;

    // Volume multiplier for the drilling rumble.
    [Range(0f, 1f)]
    public float drillingRumbleVolume = 0.8f;

    // Fade in duration for drilling rumble.
    public float drillingFadeInTime = 0.05f;

    // Fade out duration for drilling rumble.
    public float drillingFadeOutTime = 0.25f;

    [Header("Oil Rig Damage")]

    // Collider used to detect damaging oil rig range.
    public Collider damageZoneCollider;

    // Damage dealt during drilling pulses.
    public float oilRigDamage = 10f;

    [Header("Screen Feedback")]

    // Screen flash effect triggered by oil rig damage.
    public SonarDamageScreenFlash screenFlash;

    // Tracks whether the player is inside the damage zone.
    private bool playerInsideDamageZone = false;

    // Cached player whale health reference.
    private WhaleHealth playerHealth;

    // Prevents repeated first-hit notifications.
    private bool hasShownFirstOilRigHitNotification = false;

    // Coroutine handling drilling pulses.
    private Coroutine drillingPulseRoutine;

    // AudioSource used for ambient audio playback.
    private AudioSource ambientSource;

    // Coroutine handling random environmental sounds.
    private Coroutine randomSoundRoutine;

    /* Initializes references, ambience, and drilling systems. */
    void Start()
    {
        FindPlayerWhale();

        SetupAmbientSource();

        // Configure and start ambient loop playback.
        if (ambientLoop != null)
        {
            ambientSource.clip = ambientLoop;
            ambientSource.loop = true;
            ambientSource.Play();
        }

        // Start looping random environmental sounds.
        randomSoundRoutine = StartCoroutine(RandomRigSoundLoop());

        // Start drilling pulse behaviour if enabled.
        if (enableDrillingPulse)
        {
            drillingPulseRoutine = StartCoroutine(DrillingPulseLoop());
        }

    }

    /* Updates oil rig ambience volume based on player proximity. */
    void Update()
    {
        UpdateAmbientVolume();
    }

    /* Stops active coroutines when disabled. */
    void OnDisable()
    {
        if (randomSoundRoutine != null)
        {
            StopCoroutine(randomSoundRoutine);
            randomSoundRoutine = null;
        }

        if (drillingPulseRoutine != null)
        {
            StopCoroutine(drillingPulseRoutine);
            drillingPulseRoutine = null;
        }
    }

    /* Attempts to automatically locate the player whale. */
    void FindPlayerWhale()
    {
        if (playerWhale != null)
            return;

        WhaleMovement movement = FindAnyObjectByType<WhaleMovement>();

        if (movement != null)
        {
            playerWhale = movement.transform;
            return;
        }

        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player != null)
            playerWhale = player.transform;
    }

    /* Configures the ambient oil rig AudioSource. */
    void SetupAmbientSource()
    {
        ambientSource = gameObject.AddComponent<AudioSource>();

        ambientSource.playOnAwake = false;
        ambientSource.loop = true;
        ambientSource.spatialBlend = 1f;
        ambientSource.rolloffMode = AudioRolloffMode.Linear;
        ambientSource.minDistance = minHearingDistance;
        ambientSource.maxDistance = maxHearingDistance;
        ambientSource.outputAudioMixerGroup = oilRigMixerGroup;
        ambientSource.volume = 0f;
    }

    /* Updates ambient volume and environmental noise contribution. */
    void UpdateAmbientVolume()
    {
        float proximityVolume = GetProximityVolume();

        // Scale ambient loop volume by player proximity.
        if (ambientSource != null)
        {
            ambientSource.volume = ambientVolume * proximityVolume;
        }

        // Contribute to global boat noise system.
        if (contributesToBoatNoise && GameManager.Instance != null)
        {
            GameManager.Instance.AddBoatNoiseContribution(proximityVolume);
        }
    }

    /* Continuously triggers random oil rig environmental sounds. */
    IEnumerator RandomRigSoundLoop()
    {
        while (true)
        {
            float delay = Random.Range(minRandomDelay, maxRandomDelay);

            yield return new WaitForSeconds(delay);

            PlayRandomRigSound();
        }
    }

    /* Plays a random environmental oil rig sound. */
    void PlayRandomRigSound()
    {
        if (SoundFXManager.instance == null)
            return;

        if (randomClips == null || randomClips.Length == 0)
            return;

        float proximityVolume = GetProximityVolume();

        // Skip sound playback if too far away.
        if (proximityVolume <= 0f)
            return;

        float randomClipVolume = Random.Range(randomMinVolume, randomMaxVolume);

        float finalVolume = randomClipVolume * proximityVolume;

        // Play a random rig sound with fade effects.
        SoundFXManager.instance.PlayRandomSoundFXClipWithFade(
            randomClips,
            transform,
            finalVolume,
            randomFadeInTime,
            randomFadeOutTime,
            null,
            oilRigMixerGroup
        );
    }

    /* Calculates oil rig audio volume based on player distance. */
    float GetProximityVolume()
    {
        if (playerWhale == null)
        {
            FindPlayerWhale();

            if (playerWhale == null)
                return 0f;
        }

        float distance = Vector3.Distance(transform.position, playerWhale.position);

        // Convert distance into a 0-1 proximity value.
        float t = Mathf.InverseLerp(maxHearingDistance, minHearingDistance, distance);

        return Mathf.Clamp01(t) * maxOverallVolume;
    }

    /* Continuously triggers drilling pulse events. */
    IEnumerator DrillingPulseLoop()
    {
        while (true)
        {
            float delay = Random.Range(minDrillingPulseDelay, maxDrillingPulseDelay);

            yield return new WaitForSeconds(delay);

            TriggerDrillingPulse();
        }
    }

    /* Triggers drilling audio, screen shake, and damage effects. */
    void TriggerDrillingPulse()
    {
        float proximityVolume = GetProximityVolume();

        // Skip drilling effects if too far away.
        if (proximityVolume <= 0f)
            return;

        // Play optional drilling rumble audio.
        if (drillingRumbleClip != null && SoundFXManager.instance != null)
        {
            SoundFXManager.instance.PlaySoundFXClipWithFade(
                drillingRumbleClip,
                transform,
                drillingRumbleVolume * proximityVolume,
                drillingFadeInTime,
                drillingFadeOutTime,
                null,
                oilRigMixerGroup
            );
        }

        // Apply screen shake based on proximity.
        if (ScreenShakeProjection.Instance != null)
        {
            ScreenShakeProjection.Instance.Shake(
                maxShakeIntensity * proximityVolume,
                shakeDuration
            );
        }

        // Damage the player if inside the danger zone.
        if (PlayerIsInsideDamageZone())
        {
            WhaleHealth health = playerWhale.GetComponent<WhaleHealth>();

            if (health != null)
            {
                health.TakeDamage(oilRigDamage);

                ShowFirstOilRigHitNotification();

                // Trigger screen flash feedback.
                if (screenFlash != null)
                {
                    screenFlash.Pulse(0.3f);
                }
            }
        }
    }

    /* Tracks when the player enters the oil rig damage zone. */
    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerInsideDamageZone = true;

        playerHealth = other.GetComponent<WhaleHealth>();
    }

    /* Tracks when the player exits the oil rig damage zone. */
    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerInsideDamageZone = false;

        playerHealth = null;
    }

    /* Checks whether the player whale is inside the damage collider. */
    private bool PlayerIsInsideDamageZone()
    {
        if (damageZoneCollider == null || playerWhale == null)
            return false;

        Vector3 closestPoint = damageZoneCollider.ClosestPoint(playerWhale.position);

        // ClosestPoint equals the whale position when inside the collider.
        return Vector3.Distance(closestPoint, playerWhale.position) < 0.01f;
    }

    /* Shows the first oil rig damage warning notification. */
    private void ShowFirstOilRigHitNotification()
    {
        if (hasShownFirstOilRigHitNotification)
            return;

        hasShownFirstOilRigHitNotification = true;

        if (NotificationPopupController.Instance != null)
        {
            NotificationPopupController.Instance.Show(
                "You are too close to the oil rig! You're getting hurt!",
                3f
            );
        }
        else
        {
            Debug.LogWarning("No NotificationPopupController instance found.");
        }

    }
}