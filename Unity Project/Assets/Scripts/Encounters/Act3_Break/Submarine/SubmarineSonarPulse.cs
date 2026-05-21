using System.Collections;
using UnityEngine;

public class SubmarineSonarPulse : MonoBehaviour
{
    [Header("Pulse Timing")]
    public float pingInterval = 6f;
    public float pulseSpeed = 60f;
    public float maxRadius = 160f;

    [Header("Damage")]
    public Transform whale;
    public float lethalRadius = 8f;
    public float minDamage = 5f;
    public float maxDamage = 100f;

    [Tooltip("Higher = damage ramps up more aggressively when close")]
    public float damageCurvePower = 3f;

    [Header("Visual")]
    public LineRenderer pulseCircle;
    public int circleSegments = 128;
    public float circleHeightOffset = 0.2f;
    public float lineWidth = 1.2f;

    [Header("Audio")]
    public AudioSource sonarAudioSource;
    public AudioClip sonarPingClip;
    public float maxVolume = 1f;
    public float minVolume = 0.3f;

    [Header("Submarine Noise Contribution")]
    public bool affectsBoatNoise = true;

    [Tooltip("Noise level at the very edge of sonar range.")]
    [Range(0f, 1f)]
    public float edgeBoatNoiseLevel = 0.2f;

    [Tooltip("Noise level at or inside lethal radius.")]
    [Range(0f, 1f)]
    public float closeBoatNoiseLevel = 1f;

    [Header("Pod Disturbance")]
    public bool affectsPodDisturbance = true;

    [Tooltip("Fixed disturbance level while player whale is within submarine sonar range.")]
    [Range(0f, 1f)]
    public float podDisturbanceLevel = 0.9f;

    private bool podDisturbanceActive = false;

    [Header("Info Popup")]
    public bool showInfoPopup = true;
    public string infoEncounterID = "submarine_event";
    public string infoDisplayName = "Submarine Sonar";
    [TextArea(2, 4)]
    public string infoDescription = "A submarine is sweeping the area with active sonar.";
    [TextArea(3, 8)]
    public string infoEducationalFact = "Active sonar sends sound pulses through water; depending on level and distance, human-made sound can damage hearing and disrupt communication.";
    [TextArea(2, 5)]
    public string infoDataSource = "NOAA Ocean Service: What Is Sonar; NOAA Fisheries: Marine Mammal Acoustics";

    [Tooltip("Popup-only range. Does not change sonar damage, sound, or pod disturbance ranges.")]
    public float infoPopupRange = 220f;

    private bool infoPopupActive = false;

    [Header("Debug")]
    public bool showDebugLogs = true;

    [Header("Region Limit")]
    public bool onlyActiveInRegion = true;

    [Tooltip("Set this to the RegionManager index this submarine belongs to. Region 1 = 0, Region 2 = 1, etc.")]
    public int activeRegionIndex = 3;

    private bool whaleHitThisPulse = false;
    private WhaleSonarHitReceiver whaleReceiver;

    private void Start()
    {
        FindWhaleAndReceiver();

        SetupPulseCircle();

        StartCoroutine(PingLoop());
    }

    private void Update()
    {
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

    private void OnDisable()
    {
        ClearPodDisturbance();
        ClearInfoPopup();
    }

    private void OnDestroy()
    {
        ClearPodDisturbance();
        ClearInfoPopup();
    }

    private void ClearPodDisturbance()
    {
        if (podDisturbanceActive && PodManager.Instance != null)
        {
            PodManager.Instance.RemoveDisturbanceSource(this);
        }

        podDisturbanceActive = false;
    }

    private void FindWhaleAndReceiver()
    {
        whaleReceiver = null;

        // First try to find the actual receiver directly.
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

        // Fallback: try Player tag.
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

    private IEnumerator PingLoop()
    {
        while (true)
        {
            yield return StartCoroutine(DoSonarPing());
            yield return new WaitForSeconds(pingInterval);
        }
    }

    private IEnumerator DoSonarPing()
    {
        whaleHitThisPulse = false;

        if (!IsInActiveRegion())
        {
            if (pulseCircle != null)
                pulseCircle.enabled = false;

            yield break;
        }

        // Try again in case the whale was not ready/found when the submarine spawned.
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

        if (pulseCircle != null)
        {
            pulseCircle.enabled = false;
        }
    }

    private void PlaySonarSound()
    {
        if (sonarAudioSource == null || sonarPingClip == null)
        {
            return;
        }

        float volume = maxVolume;

        if (whale != null)
        {
            float distance = GetXZDistance(transform.position, whale.position);
            float distance01 = Mathf.Clamp01(distance / maxRadius);

            // Close = louder, far = quieter
            volume = Mathf.Lerp(maxVolume, minVolume, distance01);
        }

        sonarAudioSource.PlayOneShot(sonarPingClip, volume);
    }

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

        // The expanding ring has reached the whale's horizontal X/Z position.
        if (currentRadius >= distanceToWhale && distanceToWhale <= maxRadius)
        {
            whaleHitThisPulse = true;

            float damage = CalculateDamage(distanceToWhale);

            Debug.Log($"SONAR HIT WHALE. Damage = {damage:F1}");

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

    private float CalculateDamage(float distance)
    {
        // Very close = maximum damage.
        if (distance <= lethalRadius)
        {
            return maxDamage;
        }

        float distance01 = Mathf.Clamp01(distance / maxRadius);

        // 1 near submarine, 0 at max range.
        float closeness = 1f - distance01;

        // Non-linear damage ramp.
        // Far away = small damage.
        // Very close = very big damage.
        float curvedCloseness = Mathf.Pow(closeness, damageCurvePower);

        return Mathf.Lerp(minDamage, maxDamage, curvedCloseness);
    }

    private float GetXZDistance(Vector3 a, Vector3 b)
    {
        Vector2 aXZ = new Vector2(a.x, a.z);
        Vector2 bXZ = new Vector2(b.x, b.z);

        return Vector2.Distance(aXZ, bXZ);
    }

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

        // Outside sonar radius = no submarine noise contribution
        if (distance > maxRadius)
            return;

        float noiseLevel;

        if (distance <= lethalRadius)
        {
            noiseLevel = closeBoatNoiseLevel;
        }
        else
        {
            // 0 at edge, 1 near lethal radius
            float t = Mathf.InverseLerp(maxRadius, lethalRadius, distance);

            // At maxRadius -> edgeBoatNoiseLevel
            // At lethalRadius -> closeBoatNoiseLevel
            noiseLevel = Mathf.Lerp(edgeBoatNoiseLevel, closeBoatNoiseLevel, t);
        }

        GameManager.Instance.AddBoatNoiseContribution(noiseLevel);
    }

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

        if (playerInSubmarineRange && !podDisturbanceActive)
        {
            PodManager.Instance.AddDisturbanceSource(this, podDisturbanceLevel);
            podDisturbanceActive = true;
        }
        else if (!playerInSubmarineRange && podDisturbanceActive)
        {
            PodManager.Instance.RemoveDisturbanceSource(this);
            podDisturbanceActive = false;
        }
    }

    private void UpdateInfoPopup(bool playerInSubmarineRange)
    {
        if (!showInfoPopup)
            return;

        if (playerInSubmarineRange && !infoPopupActive)
        {
            EncounterInfoPopupEvents.Show(infoEncounterID, infoDisplayName, infoDescription, infoEducationalFact, infoDataSource, true);
            infoPopupActive = true;
        }
        else if (!playerInSubmarineRange && infoPopupActive)
        {
            ClearInfoPopup();
        }
    }

    private void ClearInfoPopup()
    {
        if (!infoPopupActive)
            return;

        EncounterInfoPopupEvents.Hide(infoEncounterID);
        infoPopupActive = false;
    }

    private bool IsInActiveRegion()
    {
        if (!onlyActiveInRegion)
            return true;

        if (RegionManager.Instance == null)
            return true;

        return RegionManager.Instance.CurrentIndex == activeRegionIndex;
    }
}
