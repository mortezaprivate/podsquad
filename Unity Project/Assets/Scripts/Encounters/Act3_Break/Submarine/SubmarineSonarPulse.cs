using System.Collections;
using UnityEngine;

/* Controls submarine sonar pulses, whale damage, disturbance, and sonar visuals. */
public class SubmarineSonarPulse : MonoBehaviour
{
    [Header("Pulse Timing")]

    // Time between sonar pings.
    public float pingInterval = 6f;

    // Speed the sonar pulse expands outward.
    public float pulseSpeed = 60f;

    // Maximum sonar pulse radius.
    public float maxRadius = 160f;

    [Header("Damage")]

    // Reference to the player whale transform.
    public Transform whale;

    // Radius where sonar deals maximum damage.
    public float lethalRadius = 8f;

    // Minimum sonar damage at long range.
    public float minDamage = 5f;

    // Maximum sonar damage at close range.
    public float maxDamage = 100f;

    [Tooltip("Higher = damage ramps up more aggressively when close")]

    // Controls how aggressively damage increases at close range.
    public float damageCurvePower = 3f;

    [Header("Visual")]

    // LineRenderer used for the sonar ring visual.
    public LineRenderer pulseCircle;

    // Number of segments used to draw the sonar circle.
    public int circleSegments = 128;

    // Vertical offset for the sonar visual.
    public float circleHeightOffset = 0.2f;

    // Width of the sonar ring line.
    public float lineWidth = 1.2f;

    [Header("Audio")]

    // AudioSource used for sonar ping playback.
    public AudioSource sonarAudioSource;

    // Sonar ping audio clip.
    public AudioClip sonarPingClip;

    // Maximum sonar audio volume.
    public float maxVolume = 1f;

    // Minimum sonar audio volume.
    public float minVolume = 0.3f;

    [Header("Submarine Noise Contribution")]

    // Whether the submarine contributes to environmental boat noise.
    public bool affectsBoatNoise = true;

    [Tooltip("Noise level at the very edge of sonar range.")]

    // Boat noise level at the edge of sonar range.
    [Range(0f, 1f)]
    public float edgeBoatNoiseLevel = 0.2f;

    [Tooltip("Noise level at or inside lethal radius.")]

    // Boat noise level near the submarine.
    [Range(0f, 1f)]
    public float closeBoatNoiseLevel = 1f;

    [Header("Pod Disturbance")]

    // Whether the submarine affects pod disturbance behaviour.
    public bool affectsPodDisturbance = true;

    [Tooltip("Fixed disturbance level while player whale is within submarine sonar range.")]

    // Disturbance contribution while within sonar range.
    [Range(0f, 1f)]
    public float podDisturbanceLevel = 0.9f;

    // Tracks whether pod disturbance is currently active.
    private bool podDisturbanceActive = false;

    [Header("Info Popup")]

    // Whether educational encounter popups are enabled.
    public bool showInfoPopup = true;

    // Encounter identifier used for popup tracking.
    public string infoEncounterID = "submarine_event";

    // Popup display title.
    public string infoDisplayName = "Submarine Sonar";

    [TextArea(2, 4)]

    // Popup description text.
    public string infoDescription = "A submarine is sweeping the area with active sonar.";

    [TextArea(3, 8)]

    // Educational information displayed in the popup.
    public string infoEducationalFact = "Active sonar sends sound pulses through water; depending on level and distance, human-made sound can damage hearing and disrupt communication.";

    [TextArea(2, 5)]

    // Educational source text.
    public string infoDataSource = "NOAA Ocean Service: What Is Sonar; NOAA Fisheries: Marine Mammal Acoustics";

    [Tooltip("Popup-only range. Does not change sonar damage, sound, or pod disturbance ranges.")]

    // Range used for popup visibility.
    public float infoPopupRange = 220f;

    // Tracks whether the popup is currently active.
    private bool infoPopupActive = false;

    [Header("Debug")]

    // Whether debug logs are enabled.
    public bool showDebugLogs = true;

    [Header("Region Limit")]

    // Whether the submarine only functions in one region.
    public bool onlyActiveInRegion = true;

    [Tooltip("Set this to the RegionManager index this submarine belongs to. Region 1 = 0, Region 2 = 1, etc.")]

    // Region index where this submarine becomes active.
    public int activeRegionIndex = 3;

    // Prevents multiple whale hits during a single pulse.
    private bool whaleHitThisPulse = false;

    // Cached sonar hit receiver reference.
    private WhaleSonarHitReceiver whaleReceiver;

    /* Initializes whale references, visuals, and sonar loop. */
    private void Start()
    {
        FindWhaleAndReceiver();

        SetupPulseCircle();

        StartCoroutine(PingLoop());
    }

    /* Updates submarine behaviour while active. */
    private void Update()
    {
        // Disable submarine systems outside the active region.
        if (!IsInActiveRegion())
        {
            if (sonarAudioSource != null)
                sonarAudioSource.Stop();

            ClearPodDisturbance();
            ClearInfoPopup();

            return;
        }

        UpdateSubmarineBoatNoise();
        UpdatePodDisturbance();
    }

    /* Clears disturbance and popup state when disabled. */
    private void OnDisable()
    {
        ClearPodDisturbance();
        ClearInfoPopup();
    }

    /* Clears disturbance and popup state when destroyed. */
    private void OnDestroy()
    {
        ClearPodDisturbance();
        ClearInfoPopup();
    }

    /* Removes this submarine as a disturbance source. */
    private void ClearPodDisturbance()
    {
        if (podDisturbanceActive && PodManager.Instance != null)
        {
            PodManager.Instance.RemoveDisturbanceSource(this);
        }

        podDisturbanceActive = false;
    }

    /* Attempts to locate the whale and sonar hit receiver. */
    private void FindWhaleAndReceiver()
    {
        whaleReceiver = null;

        // First search directly for WhaleSonarHitReceiver components.
        WhaleSonarHitReceiver[] receivers = FindObjectsOfType<WhaleSonarHitReceiver>(true);

        if (receivers.Length > 0)
        {
            whaleReceiver = receivers[0];
            whale = whaleReceiver.transform;

            if (showDebugLogs)
            {
                Debug.Log("Found WhaleSonarHitReceiver directly on: " + whaleReceiver.gameObject.name);
                Debug.Log("Using whale transform: " + whale.name);
            }

            return;
        }

        // Fallback search using the Player tag.
        GameObject whaleObject = GameObject.FindGameObjectWithTag("Player");

        if (whaleObject == null)
        {
            Debug.LogWarning("Could not find Player-tagged whale or any WhaleSonarHitReceiver in the scene.");
            return;
        }

        whale = whaleObject.transform;

        if (showDebugLogs)
        {
            Debug.Log("Found Player-tagged object: " + whaleObject.name);
        }

        whaleReceiver = whaleObject.GetComponent<WhaleSonarHitReceiver>();

        if (whaleReceiver == null)
        {
            whaleReceiver = whaleObject.GetComponentInParent<WhaleSonarHitReceiver>();
        }

        if (whaleReceiver == null)
        {
            whaleReceiver = whaleObject.GetComponentInChildren<WhaleSonarHitReceiver>(true);
        }

        if (whaleReceiver == null)
        {
            Debug.LogWarning("Found Player-tagged object, but still could not find WhaleSonarHitReceiver.");
        }
        else if (showDebugLogs)
        {
            Debug.Log("Found WhaleSonarHitReceiver through Player tag on: " + whaleReceiver.gameObject.name);
        }
    }

    /* Configures the sonar pulse LineRenderer. */
    private void SetupPulseCircle()
    {
        if (pulseCircle == null)
        {
            Debug.LogWarning("No LineRenderer assigned to pulseCircle on SubmarineSonarPulse.");
            return;
        }

        pulseCircle.positionCount = circleSegments + 1;
        pulseCircle.startWidth = lineWidth;
        pulseCircle.endWidth = lineWidth;
        pulseCircle.enabled = false;
    }

    /* Continuously performs sonar ping cycles. */
    private IEnumerator PingLoop()
    {
        while (true)
        {
            yield return StartCoroutine(DoSonarPing());

            yield return new WaitForSeconds(pingInterval);
        }
    }

    /* Handles a full sonar ping expansion cycle. */
    private IEnumerator DoSonarPing()
    {
        whaleHitThisPulse = false;

        // Disable sonar visuals outside the active region.
        if (!IsInActiveRegion())
        {
            if (pulseCircle != null)
                pulseCircle.enabled = false;

            yield break;
        }

        // Retry whale lookup in case it was unavailable during Start.
        if (whale == null || whaleReceiver == null)
        {
            FindWhaleAndReceiver();
        }

        PlaySonarSound();

        if (pulseCircle != null)
        {
            pulseCircle.enabled = true;
        }

        float radius = 0f;

        // Expand sonar pulse outward over time.
        while (radius < maxRadius)
        {
            if (!IsInActiveRegion())
            {
                if (sonarAudioSource != null)
                    sonarAudioSource.Stop();

                yield break;
            }

            radius += pulseSpeed * Time.deltaTime;

            DrawCircle(radius);
            CheckWhaleHit(radius);

            yield return null;
        }

        // Hide sonar ring after the pulse completes.
        if (pulseCircle != null)
        {
            pulseCircle.enabled = false;
        }
    }

    /* Plays the sonar ping sound effect. */
    private void PlaySonarSound()
    {
        if (sonarAudioSource == null || sonarPingClip == null)
        {
            return;
        }

        float volume = maxVolume;

        // Scale volume based on whale distance.
        if (whale != null)
        {
            float distance = GetXZDistance(transform.position, whale.position);
            float distance01 = Mathf.Clamp01(distance / maxRadius);

            volume = Mathf.Lerp(maxVolume, minVolume, distance01);
        }

        sonarAudioSource.PlayOneShot(sonarPingClip, volume);
    }

    /* Checks whether the sonar pulse has reached the whale. */
    private void CheckWhaleHit(float currentRadius)
    {
        if (whale == null)
        {
            return;
        }

        if (whaleHitThisPulse)
        {
            return;
        }

        float distanceToWhale = GetXZDistance(transform.position, whale.position);

        if (showDebugLogs)
        {
            Debug.Log($"Sonar radius: {currentRadius:F1}, Whale XZ distance: {distanceToWhale:F1}");
        }

        // Trigger hit once the sonar ring reaches the whale.
        if (currentRadius >= distanceToWhale && distanceToWhale <= maxRadius)
        {
            whaleHitThisPulse = true;

            float damage = CalculateDamage(distanceToWhale);

            Debug.Log($"SONAR HIT WHALE. Damage = {damage:F1}");

            // Retry receiver lookup if needed.
            if (whaleReceiver == null)
            {
                FindWhaleAndReceiver();
            }

            if (whaleReceiver != null)
            {
                Debug.Log("WhaleSonarHitReceiver found. Sending sonar damage.");

                whaleReceiver.TakeSonarHit(damage, transform.position, distanceToWhale, maxRadius);
            }
            else
            {
                Debug.LogWarning(
                    "Sonar hit whale, but whaleReceiver is null. " +
                    "Check that WhaleSonarHitReceiver is on the Player-tagged whale object or one of its children."
                );
            }
        }
    }

    /* Calculates sonar damage based on whale distance. */
    private float CalculateDamage(float distance)
    {
        // Apply maximum damage inside lethal radius.
        if (distance <= lethalRadius)
        {
            return maxDamage;
        }

        float distance01 = Mathf.Clamp01(distance / maxRadius);

        // Convert distance into a closeness value.
        float closeness = 1f - distance01;

        // Apply non-linear damage scaling.
        float curvedCloseness = Mathf.Pow(closeness, damageCurvePower);

        return Mathf.Lerp(minDamage, maxDamage, curvedCloseness);
    }

    /* Calculates horizontal XZ-plane distance between two positions. */
    private float GetXZDistance(Vector3 a, Vector3 b)
    {
        Vector2 aXZ = new Vector2(a.x, a.z);
        Vector2 bXZ = new Vector2(b.x, b.z);

        return Vector2.Distance(aXZ, bXZ);
    }

    /* Draws the sonar pulse circle. */
    private void DrawCircle(float radius)
    {
        if (pulseCircle == null)
        {
            return;
        }

        Vector3 centre = transform.position + Vector3.up * circleHeightOffset;

        for (int i = 0; i <= circleSegments; i++)
        {
            float angle = ((float)i / circleSegments) * Mathf.PI * 2f;

            float x = Mathf.Cos(angle) * radius;
            float z = Mathf.Sin(angle) * radius;

            Vector3 point = centre + new Vector3(x, 0f, z);

            pulseCircle.SetPosition(i, point);
        }
    }

    /* Updates environmental submarine noise contribution. */
    private void UpdateSubmarineBoatNoise()
    {
        if (!affectsBoatNoise)
            return;

        if (GameManager.Instance == null)
            return;

        if (whale == null)
        {
            FindWhaleAndReceiver();
            return;
        }

        float distance = GetXZDistance(transform.position, whale.position);

        // Skip contribution outside sonar range.
        if (distance > maxRadius)
            return;

        float noiseLevel;

        // Use close-range noise level inside lethal radius.
        if (distance <= lethalRadius)
        {
            noiseLevel = closeBoatNoiseLevel;
        }
        else
        {
            // Scale noise between edge and close-range levels.
            float t = Mathf.InverseLerp(maxRadius, lethalRadius, distance);

            noiseLevel = Mathf.Lerp(edgeBoatNoiseLevel, closeBoatNoiseLevel, t);
        }

        GameManager.Instance.AddBoatNoiseContribution(noiseLevel);
    }

    /* Updates pod disturbance and popup behaviour. */
    private void UpdatePodDisturbance()
    {
        if (whale == null)
        {
            FindWhaleAndReceiver();
            return;
        }

        float distance = GetXZDistance(transform.position, whale.position);

        bool playerInSubmarineRange = distance <= maxRadius;

        bool playerInPopupRange = distance <= Mathf.Max(maxRadius, infoPopupRange);

        UpdateInfoPopup(playerInPopupRange);

        if (!affectsPodDisturbance)
            return;

        if (PodManager.Instance == null)
            return;

        // Add disturbance while player remains within range.
        if (playerInSubmarineRange && !podDisturbanceActive)
        {
            PodManager.Instance.AddDisturbanceSource(this, podDisturbanceLevel);

            podDisturbanceActive = true;
        }
        // Remove disturbance once player leaves range.
        else if (!playerInSubmarineRange && podDisturbanceActive)
        {
            PodManager.Instance.RemoveDisturbanceSource(this);

            podDisturbanceActive = false;
        }
    }

    /* Updates informational popup visibility. */
    private void UpdateInfoPopup(bool playerInSubmarineRange)
    {
        if (!showInfoPopup)
            return;

        // Show popup when entering range.
        if (playerInSubmarineRange && !infoPopupActive)
        {
            EncounterInfoPopupEvents.Show(infoEncounterID, infoDisplayName, infoDescription, infoEducationalFact, infoDataSource, true);

            infoPopupActive = true;
        }
        // Hide popup when leaving range.
        else if (!playerInSubmarineRange && infoPopupActive)
        {
            ClearInfoPopup();
        }
    }

    /* Hides the informational popup. */
    private void ClearInfoPopup()
    {
        if (!infoPopupActive)
            return;

        EncounterInfoPopupEvents.Hide(infoEncounterID);

        infoPopupActive = false;
    }

    /* Checks whether the submarine should currently be active. */
    private bool IsInActiveRegion()
    {
        if (!onlyActiveInRegion)
            return true;

        if (RegionManager.Instance == null)
            return true;

        return RegionManager.Instance.CurrentIndex == activeRegionIndex;
    }
}