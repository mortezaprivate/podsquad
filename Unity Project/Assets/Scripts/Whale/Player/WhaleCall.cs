using System;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Echolocation / sonar ping mechanic. Player presses E (or clicks the HUD Call button) to ping.
/// Companions in range respond. Encounters modify distortionLevel to suppress responses.
///
/// The "baby whale whispering" mechanic uses a shorter-range call
/// triggered by clicking/interacting near the calf.
/// </summary>
public class WhaleCall : MonoBehaviour
{
    [Header("Ping Settings")]
    public float pingRange = 80f;
    public float pingCooldown = 3f;
    public float whisperRange = 15f;      // mother-calf short-range call

    [Header("Audio")]
    [SerializeField] private AudioClip[] singSounds;
    [SerializeField] private AudioClip[] whisperSounds;
    [SerializeField] private AudioMixer whaleAudioMixer;

    [Header("Whisper")]
    public BabyWhaleFollower babyWhale;
    public WhisperVisual whisperVisualPrefab;
    public Transform whisperOrigin;

    [Header("Separated Baby Response")]
    public float separatedBabyMaxAudibleDistance = 120f;

    [Header("NPC Whale Discovery")]
    public LayerMask npcWhaleLayer;
    public PodManager podManager;
    public bool allowDistortionToSuppressNPCResponses = true;
    public float minNPCResponseDelayAfterCall = 0.5f;
    public float maxNPCResponseDelayAfterCall = 1.2f;

    [Header("NPC Response Distance Effects")]
    [Tooltip("Extra response delay added when the whale is at max ping range.")]
    public float maxExtraDelayAtPingRange = 4f;

    [Tooltip("Closest possible distant response volume multiplier.")]
    [Range(0f, 1f)]
    public float minDistantResponseVolumeMultiplier = 0.5f;

    [Tooltip("Furthest possible distant response volume multiplier.")]
    [Range(0f, 1f)]
    public float maxDistantResponseVolumeMultiplier = 1f;

    [Header("UI")]
    [SerializeField] private WhaleCallIndicatorUI whaleCallIndicatorUI;

    [Header("Ripple Effect")]
    [Tooltip("Prefab with a WhaleSingRipple component. See WhaleSingRipple.cs for prefab setup steps.")]
    public WhaleSingRipple ripplePrefab;

    [Tooltip("Number of concentric rings spawned per call.")]
    public int rippleRingCount = 3;

    [Tooltip("Seconds of stagger delay between concentric rings (outermost spawns last).")]
    public float rippleStagger = 0.28f;

    private float DistortionLevel
    {
        get
        {
            if (GameManager.Instance == null || GameManager.Instance.environment == null)
                return 0f;

            return GameManager.Instance.environment.DistortionLevel;
        }
    }

    public bool IsCallReady => cooldownTimer <= 0f;

    // C# events
    public event Action OnPingSent;
    public event Action<string> OnResponseReceived;  // companion name

    // ── Internal ──────────────────────────────────────────────────────────
    WhaleInput input;
    float cooldownTimer;
    WhaleSingRipple[] ripplePool;
    private bool trappedWhalePriorityActive;
    private TrappedWhaleEncounter activeTrappedWhale;


    // ── Lifecycle ──────────────────────────────────────────────────────────

    void Start()
    {
        input = GetComponent<WhaleInput>();
        EnsureRipplePool();
        UpdateCallIndicator();
    }

    void Update()
    {
        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;

        UpdateCallIndicator();

        if (input != null && input.callPressed)
            TryCall();

        if (input != null && input.interactPressed && IsCallReady)
            SendWhisper();
    }

    void OnEnable()
    {
        EventBus.Subscribe<TrappedWhalePriorityEvent>(OnTrappedWhalePriorityChanged);
    }

    void OnDisable()
    {
        EventBus.Unsubscribe<TrappedWhalePriorityEvent>(OnTrappedWhalePriorityChanged);
    }
    

    // ── Public API ────────────────────────────────────────────────────────

    /// <summary>
    /// Public entry point for the Call button and any other external trigger.
    /// Respects the current cooldown — identical to pressing E.
    /// </summary>
    public void TryCall()
    {
        if (cooldownTimer <= 0f)
            SendPing();
    }

    /// <summary>
    /// Short-range whisper from the mother whale to the baby whale.
    /// Triggered by interact input (F key) near calf.
    /// </summary>
    public void SendWhisper()
    {
        if (babyWhale == null)
        {
            Debug.LogWarning("Baby whale reference not assigned on WhaleCall.");
            return;
        }

        float delay = 0f;

        if (babyWhale.IsSeparated)
        {
            if (singSounds != null && singSounds.Length > 0)
            {
                UpdateWhaleAudioEffects();

                // Play whale sound
                AudioClip playedClip = SoundFXManager.instance.PlayWhaleCall(singSounds, transform, 1f, 0.3f, 1f);

                if (playedClip != null)
                    delay = playedClip.length;
            }

            SpawnRipples();

            StartCoroutine(DelayedSeparatedBabyResponse(delay));

            return;
        }

        if (whisperSounds != null && whisperSounds.Length > 0)
        {
            UpdateWhaleAudioEffects();

            SpawnWhisperVisual(whisperOrigin);

            AudioClip playedClip = SoundFXManager.instance.PlayWhaleCall(
                whisperSounds,
                transform,
                0.6f,
                0.3f,
                1f
            );

            if (playedClip != null)
                delay = playedClip.length;
        }

        if (!babyWhale.CanWhisper())
        {
            Debug.Log("Baby whale is too far away to respond.");
            return;
        }

        StartCoroutine(DelayedNormalBabyWhisperResponse(delay));
    }

    System.Collections.IEnumerator DelayedNormalBabyWhisperResponse(float delay)
    {
        float reactionDelay = UnityEngine.Random.Range(0.4f, 0.8f);

        yield return new WaitForSeconds(delay + reactionDelay);

        babyWhale.Whisper();

        OnResponseReceived?.Invoke("Baby Whale");

        EventBus.Publish(new WhaleCallResponseEvent
        {
            origin = babyWhale.transform.position,
            whaleName = "Baby Whale",
            suppressCompassMarker = true
        });
    }

    System.Collections.IEnumerator DelayedSeparatedBabyResponse(float delay)
    {
        float reactionDelay = UnityEngine.Random.Range(0.7f, 1.4f);

        yield return new WaitForSeconds(delay + reactionDelay);

        float distanceToBaby = Vector3.Distance(transform.position, babyWhale.transform.position);

        float responseVolume = Mathf.Lerp(
            maxDistantResponseVolumeMultiplier,
            minDistantResponseVolumeMultiplier,
            distanceToBaby / separatedBabyMaxAudibleDistance
        );

        responseVolume = Mathf.Clamp01(responseVolume);

        babyWhale.Call(responseVolume);

        OnResponseReceived?.Invoke("Baby Whale");

        EventBus.Publish(new WhaleCallResponseEvent
        {
            origin = babyWhale.transform.position,
            whaleName = "Baby Whale",
            suppressCompassMarker = false
        });

        Debug.Log("Separated baby whale responded and appeared on compass.");
    }


    // ── Core ping logic ───────────────────────────────────────────────────

    void SendPing()
    {
        cooldownTimer = pingCooldown;
        UpdateCallIndicator();

        OnPingSent?.Invoke();
        float npcResponseDelay = 0f;

        // ── Audio ─────────────────────────────────────────────────────────
        if (singSounds != null && singSounds.Length > 0)
        {
            UpdateWhaleAudioEffects();

            // Play whale sound
            AudioClip playedClip = SoundFXManager.instance.PlayWhaleCall(singSounds, transform, 1f, 0.3f, 1f);

            if (playedClip != null)
                npcResponseDelay = playedClip.length;
        }

        // ── Ripple visual ──────────────────────────────────────────────────
        SpawnRipples();

        // Read current environment for the event payload and companion logic
        RegionDefinition currentRegion = GameManager.Instance != null
            ? GameManager.Instance.environment.CurrentRegionDefinition
            : null;

        EventBus.Publish(new WhaleCallSentEvent
        {
            origin = transform.position,
            range = pingRange,
            region = currentRegion
        });

        // Find companions in range
        if (trappedWhalePriorityActive && activeTrappedWhale != null)
        {
            Debug.Log("Trapped whale encounter active. Suppressing normal NPC whale responses.");
            return;
        }

        NPCWhale targetWhale = FindNearestCallableNPCWhale();

        if (targetWhale == null)
        {
            Debug.Log("No wild NPC whale in ping range.");
            return;
        }

        if (targetWhale.IsCloseEnoughToJoin(transform))
        {
            HandleNPCWhaleDiscovery(targetWhale);
        }
        else
        {
            StartCoroutine(DelayedNPCWhaleDiscovery(npcResponseDelay, targetWhale));
        }
    }

    private void UpdateCallIndicator()
    {
        if (whaleCallIndicatorUI != null)
        {
            whaleCallIndicatorUI.SetReady(IsCallReady);
        }
    }

    System.Collections.IEnumerator DelayedNPCWhaleDiscovery(float callLength, NPCWhale targetWhale)
    {
        if (targetWhale == null)
            yield break;

        float distance = Vector3.Distance(transform.position, targetWhale.transform.position);
        float distance01 = Mathf.Clamp01(distance / Mathf.Max(pingRange, 0.01f));
        distance01 = distance01 * distance01;

        float reactionDelay = UnityEngine.Random.Range(
            minNPCResponseDelayAfterCall,
            maxNPCResponseDelayAfterCall
        );

        float distanceDelay = Mathf.Lerp(
            0f,
            maxExtraDelayAtPingRange,
            distance01
        );

        float totalDelay = callLength + reactionDelay + distanceDelay;

        Debug.Log(
            $"{targetWhale.whaleName} response delay: {totalDelay:F2}s " +
            $"(distance {distance:F1}, distance01 {distance01:F2})"
        );

        yield return new WaitForSeconds(totalDelay);

        HandleNPCWhaleDiscovery(targetWhale);
    }

    // ── Ripple pool ───────────────────────────────────────────────────────

    void EnsureRipplePool()
    {
        if (ripplePrefab == null) return;

        bool needsRebuild = ripplePool == null || ripplePool.Length != rippleRingCount;
        if (!needsRebuild)
            foreach (var r in ripplePool)
                if (r == null) { needsRebuild = true; break; }

        if (!needsRebuild) return;

        // Clean up any stale instances
        if (ripplePool != null)
            foreach (var r in ripplePool)
                if (r != null) Destroy(r.gameObject);

        ripplePool = new WhaleSingRipple[rippleRingCount];
        for (int i = 0; i < rippleRingCount; i++)
        {
            var inst = Instantiate(ripplePrefab);
            inst.name = $"SingRipple_{i}";
            ripplePool[i] = inst;
        }
    }

    void SpawnRipples()
    {
        if (ripplePrefab == null) return;
        EnsureRipplePool();

        var ripple = WhaleRippleController.Instance;

        float maxR = ripple != null ? ripple.RippleMaxRadius : 20f;
        float distort = ripple != null ? ripple.DistortionStrength : 0f;
        float frag = ripple != null ? ripple.Fragmentation : 0f;
        float dur = ripple != null ? ripple.RippleDuration : 2.5f;

        for (int i = 0; i < rippleRingCount; i++)
        {
            float delay = i * rippleStagger;
            float ringRadius = maxR * (0.65f + i * 0.18f);
            float ringDur = dur + delay * 0.25f;

            Vector3 rippleOrigin = transform.position + Vector3.down * 0.5f;

            ripplePool[i].Activate(rippleOrigin, ringRadius, distort, frag, ringDur, delay);
        }
    }


    void SpawnWhisperVisual(Transform origin)
    {
        if (whisperVisualPrefab == null || origin == null) return;

        WhisperVisual visual = Instantiate(
            whisperVisualPrefab,
            origin.position,
            origin.rotation
        );

        visual.transform.SetParent(origin);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;
        visual.transform.localScale = Vector3.one * 2f;
    }


    // ── Whale Call Distortion ───────────────────────────────────────────────────────

    // updates whale audio effects depending on distortion level
    private void UpdateWhaleAudioEffects()
    {
        if (whaleAudioMixer == null) return;

        float d = Mathf.Clamp01(DistortionLevel);

        // Make the effect come in gently at first, then stronger later
        float shaped = d * d;

        // Low-pass should feel logarithmic, not linear
        float lowPassCutoff = Mathf.Lerp(
            Mathf.Log10(22000f),
            Mathf.Log10(1100f),
            shaped
        );

        lowPassCutoff = Mathf.Pow(10f, lowPassCutoff);

        // High-pass can stay gentler
        float highPassCutoff = Mathf.Lerp(10f, 80f, shaped);

        // Distortion should stay subtle until higher distortion levels
        float audioDistortion = Mathf.Lerp(0f, 0.25f, shaped);

        // Volume drop should not be too dramatic too early
        float volume = Mathf.Lerp(0.8f, 0.3f, shaped);

        whaleAudioMixer.SetFloat("whaleLowPassCutoff", lowPassCutoff);
        whaleAudioMixer.SetFloat("whaleHighPassCutoff", highPassCutoff);
        whaleAudioMixer.SetFloat("whaleDistortionLevel", audioDistortion);
        whaleAudioMixer.SetFloat(
            "whaleCallVolume",
            Mathf.Log10(Mathf.Max(volume, 0.0001f)) * 20f
        );
    }

    void HandleNPCWhaleDiscovery(NPCWhale targetWhale)
    {
        if (targetWhale == null)
        {
            Debug.Log("No wild NPC whale responded.");
            return;
        }

        if (!targetWhale.CanRespondToPlayerCall())
        {
            Debug.Log($"{targetWhale.whaleName} can no longer respond.");
            return;
        }

        // If we are close enough to physically find/join the whale,
        // join immediately and ignore distortion.
        if (targetWhale.IsCloseEnoughToJoin(transform))
        {
            PodManager manager = podManager != null ? podManager : PodManager.Instance;

            targetWhale.JoinPod(transform, manager);

            OnResponseReceived?.Invoke(targetWhale.whaleName);

            Debug.Log($"{targetWhale.whaleName} joined the pod.");
            return;
        }

        // Only apply distortion to distant response calls.
        if (allowDistortionToSuppressNPCResponses && UnityEngine.Random.value < DistortionLevel)
        {
            Debug.Log("NPC whale response was suppressed by distortion.");
            return;
        }

        float distance = Vector3.Distance(transform.position, targetWhale.transform.position);
        float volumeMultiplier = GetNPCResponseVolumeMultiplier(distance);

        targetWhale.RespondToPlayerCall(volumeMultiplier);

        OnResponseReceived?.Invoke(targetWhale.whaleName);

        EventBus.Publish(new WhaleCallResponseEvent
        {
            origin = targetWhale.transform.position,
            whaleName = targetWhale.whaleName
        });

        Debug.Log(
            $"{targetWhale.whaleName} responded to the call. " +
            $"Distance: {distance:F1}, volume multiplier: {volumeMultiplier:F2}"
        );
    }

    NPCWhale FindNearestCallableNPCWhale()
    {
        Collider[] hits;

        if (npcWhaleLayer.value == 0)
        {
            hits = Physics.OverlapSphere(transform.position, pingRange);
        }
        else
        {
            hits = Physics.OverlapSphere(transform.position, pingRange, npcWhaleLayer);
        }

        NPCWhale nearestWhale = null;
        float nearestDistance = Mathf.Infinity;

        foreach (Collider hit in hits)
        {
            NPCWhale whale = hit.GetComponentInParent<NPCWhale>();

            if (whale == null)
                continue;

            if (!whale.CanRespondToPlayerCall())
                continue;

            float distance = Vector3.Distance(transform.position, whale.transform.position);

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestWhale = whale;
            }
        }

        return nearestWhale;
    }

    NPCWhale FindNearestJoinableNPCWhale()
    {
        Collider[] hits;

        if (npcWhaleLayer.value == 0)
        {
            hits = Physics.OverlapSphere(transform.position, pingRange);
        }
        else
        {
            hits = Physics.OverlapSphere(transform.position, pingRange, npcWhaleLayer);
        }

        NPCWhale nearestWhale = null;
        float nearestDistance = Mathf.Infinity;

        foreach (Collider hit in hits)
        {
            NPCWhale whale = hit.GetComponentInParent<NPCWhale>();

            if (whale == null)
                continue;

            if (!whale.CanRespondToPlayerCall())
                continue;

            if (!whale.IsCloseEnoughToJoin(transform))
                continue;

            float distance = Vector3.Distance(transform.position, whale.transform.position);

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestWhale = whale;
            }
        }

        return nearestWhale;
    }

    float GetNPCResponseVolumeMultiplier(float distance)
    {
        float distance01 = Mathf.Clamp01(distance / Mathf.Max(pingRange, 0.01f));

        // Close = max volume, far = min volume.
        return Mathf.Lerp(
            maxDistantResponseVolumeMultiplier,
            minDistantResponseVolumeMultiplier,
            distance01
        );
    }

    void OnTrappedWhalePriorityChanged(TrappedWhalePriorityEvent priorityEvent)
    {
        trappedWhalePriorityActive = priorityEvent.active;
        activeTrappedWhale = priorityEvent.active ? priorityEvent.trappedWhale : null;

        Debug.Log($"Trapped whale priority active: {trappedWhalePriorityActive}");
    }
}
