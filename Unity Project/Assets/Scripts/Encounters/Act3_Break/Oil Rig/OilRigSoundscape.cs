using System.Collections;
using UnityEngine;
using UnityEngine.Audio;

public class OilRigSoundscape : MonoBehaviour
{
    [Header("Player")]
    public Transform playerWhale;

    [Header("Mixer")]
    public AudioMixerGroup oilRigMixerGroup;

    [Header("Proximity Volume")]
    public float maxHearingDistance = 220f;
    public float minHearingDistance = 35f;

    [Range(0f, 1f)]
    public float maxOverallVolume = 1f;

    [Header("Ambient Loop")]
    public AudioClip ambientLoop;

    [Range(0f, 1f)]
    public float ambientVolume = 0.7f;

    [Header("Random Rig Sounds")]
    public AudioClip[] randomClips;
    public float minRandomDelay = 2f;
    public float maxRandomDelay = 6f;

    [Range(0f, 1f)]
    public float randomMinVolume = 0.35f;

    [Range(0f, 1f)]
    public float randomMaxVolume = 0.85f;

    public float randomFadeInTime = 0.15f;
    public float randomFadeOutTime = 0.35f;

    [Header("Environment Noise")]
    public bool contributesToBoatNoise = true;

    [Header("Drilling Pulse")]
    public bool enableDrillingPulse = true;
    public float minDrillingPulseDelay = 3f;
    public float maxDrillingPulseDelay = 7f;

    [Tooltip("How strong the screen shake is when close to the rig.")]
    public float maxShakeIntensity = 0.25f;

    public float shakeDuration = 0.35f;

    [Tooltip("Optional rumble clip that plays with the shake.")]
    public AudioClip drillingRumbleClip;

    [Range(0f, 1f)]
    public float drillingRumbleVolume = 0.8f;

    public float drillingFadeInTime = 0.05f;
    public float drillingFadeOutTime = 0.25f;

    [Header("Oil Rig Damage")]
    public Collider damageZoneCollider;
    public float oilRigDamage = 10f;

    [Header("Screen Feedback")]
    public SonarDamageScreenFlash screenFlash;

    private bool playerInsideDamageZone = false;
    private WhaleHealth playerHealth;

    private bool hasShownFirstOilRigHitNotification = false;

    private Coroutine drillingPulseRoutine;

    private AudioSource ambientSource;
    private Coroutine randomSoundRoutine;

    void Start()
    {
        FindPlayerWhale();
        SetupAmbientSource();

        if (ambientLoop != null)
        {
            ambientSource.clip = ambientLoop;
            ambientSource.loop = true;
            ambientSource.Play();
        }

        randomSoundRoutine = StartCoroutine(RandomRigSoundLoop());

        if (enableDrillingPulse)
        {
            drillingPulseRoutine = StartCoroutine(DrillingPulseLoop());
        }

    }

    void Update()
    {
        UpdateAmbientVolume();
    }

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

    void UpdateAmbientVolume()
    {
        float proximityVolume = GetProximityVolume();

        if (ambientSource != null)
        {
            ambientSource.volume = ambientVolume * proximityVolume;
        }

        if (contributesToBoatNoise && GameManager.Instance != null)
        {
            GameManager.Instance.AddBoatNoiseContribution(proximityVolume);
        }
    }

    IEnumerator RandomRigSoundLoop()
    {
        while (true)
        {
            float delay = Random.Range(minRandomDelay, maxRandomDelay);
            yield return new WaitForSeconds(delay);

            PlayRandomRigSound();
        }
    }

    void PlayRandomRigSound()
    {
        if (SoundFXManager.instance == null)
            return;

        if (randomClips == null || randomClips.Length == 0)
            return;

        float proximityVolume = GetProximityVolume();

        // Too far away, do not bother playing a random sound
        if (proximityVolume <= 0f)
            return;

        float randomClipVolume = Random.Range(randomMinVolume, randomMaxVolume);
        float finalVolume = randomClipVolume * proximityVolume;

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

    float GetProximityVolume()
    {
        if (playerWhale == null)
        {
            FindPlayerWhale();

            if (playerWhale == null)
                return 0f;
        }

        float distance = Vector3.Distance(transform.position, playerWhale.position);

        // Far = 0, close = 1
        float t = Mathf.InverseLerp(maxHearingDistance, minHearingDistance, distance);

        return Mathf.Clamp01(t) * maxOverallVolume;
    }

    IEnumerator DrillingPulseLoop()
    {
        while (true)
        {
            float delay = Random.Range(minDrillingPulseDelay, maxDrillingPulseDelay);
            yield return new WaitForSeconds(delay);

            TriggerDrillingPulse();
        }
    }

    void TriggerDrillingPulse()
    {
        float proximityVolume = GetProximityVolume();

        // Too far away, no pulse
        if (proximityVolume <= 0f)
            return;

        // Play optional drilling rumble sound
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

        // Shake camera based on proximity
        if (ScreenShakeProjection.Instance != null)
        {
            ScreenShakeProjection.Instance.Shake(
                maxShakeIntensity * proximityVolume,
                shakeDuration
            );
        }

        // Damage player
        if (PlayerIsInsideDamageZone())
        {
            WhaleHealth health = playerWhale.GetComponent<WhaleHealth>();

            if (health != null)
            {
                health.TakeDamage(oilRigDamage);

                ShowFirstOilRigHitNotification();

                if (screenFlash != null)
                {
                    screenFlash.Pulse(0.3f);
                }
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerInsideDamageZone = true;
        playerHealth = other.GetComponent<WhaleHealth>();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerInsideDamageZone = false;
        playerHealth = null;
    }

    private bool PlayerIsInsideDamageZone()
    {
        if (damageZoneCollider == null || playerWhale == null)
            return false;

        Vector3 closestPoint = damageZoneCollider.ClosestPoint(playerWhale.position);

        // If ClosestPoint is the same as the whale position, the whale is inside the collider
        return Vector3.Distance(closestPoint, playerWhale.position) < 0.01f;
    }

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