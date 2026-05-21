/* handles whale echolocation ping and whisper calls, npc whale discovery, and ripple visuals */
using System;
using UnityEngine;
using UnityEngine.Audio;

public class WhaleCall : MonoBehaviour
{
    [Header("Ping Settings")]
    public float pingRange = 80f;
    public float pingCooldown = 3f;
    // shorter range for the mother-calf whisper mechanic
    public float whisperRange = 15f;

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

    // grabs the current environment distortion level (0 = clean, 1 = heavy interference)
    private float DistortionLevel
    {
        get
        {
            if (GameManager.Instance == null || GameManager.Instance.environment == null)
                return 0f;

            return GameManager.Instance.environment.DistortionLevel;
        }
    }

    // true when cooldown has elapsed and we can ping again
    public bool IsCallReady => cooldownTimer <= 0f;

    // fired when the player sends a ping
    public event Action OnPingSent;
    // fired when any companion responds, passes the whale's name
    public event Action<string> OnResponseReceived;

    WhaleInput input;
    float cooldownTimer;
    WhaleSingRipple[] ripplePool;
    private bool trappedWhalePriorityActive;
    private TrappedWhaleEncounter activeTrappedWhale;


    void Start()
    {
        input = GetComponent<WhaleInput>();
        EnsureRipplePool();
        UpdateCallIndicator();
    }

    void Update()
    {
        // tick down the cooldown timer
        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;

        UpdateCallIndicator();

        // check if player pressed the call key
        if (input != null && input.callPressed)
            TryCall();

        // check if player pressed interact to whisper at the baby
        if (input != null && input.interactPressed && IsCallReady)
            SendWhisper();
    }

    void OnEnable()
    {
        // listen for trapped whale encounter toggling on/off
        EventBus.Subscribe<TrappedWhalePriorityEvent>(OnTrappedWhalePriorityChanged);
    }

    void OnDisable()
    {
        EventBus.Unsubscribe<TrappedWhalePriorityEvent>(OnTrappedWhalePriorityChanged);
    }
    

    // public entry point — same as pressing E, respects cooldown
    public void TryCall()
    {
        if (cooldownTimer <= 0f)
            SendPing();
    }

    // short-range whisper from the mother whale to the calf
    public void SendWhisper()
    {
        if (babyWhale == null)
        {
            Debug.LogWarning("Baby whale reference not assigned on WhaleCall.");
            return;
        }

        float delay = 0f;

        // if the baby is separated, do a full-range call instead of a quiet whisper
        if (babyWhale.IsSeparated)
        {
            if (singSounds != null && singSounds.Length > 0)
            {
                UpdateWhaleAudioEffects();

                // play the loud sing sound since baby is far away
                AudioClip playedClip = SoundFXManager.instance.PlayWhaleCall(singSounds, transform, 1f, 0.3f, 1f);

                if (playedClip != null)
                    delay = playedClip.length;
            }

            SpawnRipples();

            // wait for the call to finish then trigger baby's distant response
            StartCoroutine(DelayedSeparatedBabyResponse(delay));

            return;
        }

        // baby is nearby -> play the softer whisper sound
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

        // bail if baby is too far for a whisper response
        if (!babyWhale.CanWhisper())
        {
            Debug.Log("Baby whale is too far away to respond.");
            return;
        }

        StartCoroutine(DelayedNormalBabyWhisperResponse(delay));
    }

    // waits a bit after the mother's whisper then has the baby respond
    System.Collections.IEnumerator DelayedNormalBabyWhisperResponse(float delay)
    {
        // add a small random reaction time so it feels natural
        float reactionDelay = UnityEngine.Random.Range(0.4f, 0.8f);

        yield return new WaitForSeconds(delay + reactionDelay);

        babyWhale.Whisper();

        OnResponseReceived?.Invoke("Baby Whale");

        // let the rest of the game know the baby responded
        EventBus.Publish(new WhaleCallResponseEvent
        {
            origin = babyWhale.transform.position,
            whaleName = "Baby Whale",
            suppressCompassMarker = true
        });
    }

    // handles the baby responding from far away when it's been separated
    System.Collections.IEnumerator DelayedSeparatedBabyResponse(float delay)
    {
        // longer reaction time since the baby is further out
        float reactionDelay = UnityEngine.Random.Range(0.7f, 1.4f);

        yield return new WaitForSeconds(delay + reactionDelay);

        float distanceToBaby = Vector3.Distance(transform.position, babyWhale.transform.position);

        // volume drops off the further away the baby is
        float responseVolume = Mathf.Lerp(
            maxDistantResponseVolumeMultiplier,
            minDistantResponseVolumeMultiplier,
            distanceToBaby / separatedBabyMaxAudibleDistance
        );

        responseVolume = Mathf.Clamp01(responseVolume);

        babyWhale.Call(responseVolume);

        OnResponseReceived?.Invoke("Baby Whale");

        // compass marker shows up when baby is separated so player can find it
        EventBus.Publish(new WhaleCallResponseEvent
        {
            origin = babyWhale.transform.position,
            whaleName = "Baby Whale",
            suppressCompassMarker = false
        });

        Debug.Log("Separated baby whale responded and appeared on compass.");
    }


    // main ping: plays audio, spawns ripples, and looks for npc whales
    void SendPing()
    {
        // start the cooldown
        cooldownTimer = pingCooldown;
        UpdateCallIndicator();

        OnPingSent?.Invoke();
        float npcResponseDelay = 0f;

        // play the whale song audio
        if (singSounds != null && singSounds.Length > 0)
        {
            UpdateWhaleAudioEffects();

            AudioClip playedClip = SoundFXManager.instance.PlayWhaleCall(singSounds, transform, 1f, 0.3f, 1f);

            if (playedClip != null)
                npcResponseDelay = playedClip.length;
        }

        // start off ripple ring visuals
        SpawnRipples();

        // get current region for event payload
        RegionDefinition currentRegion = GameManager.Instance != null
            ? GameManager.Instance.environment.CurrentRegionDefinition
            : null;

        EventBus.Publish(new WhaleCallSentEvent
        {
            origin = transform.position,
            range = pingRange,
            region = currentRegion
        });

        // if in a trapped whale encounter, skip npc responses
        if (trappedWhalePriorityActive && activeTrappedWhale != null)
        {
            Debug.Log("Trapped whale encounter active. Suppressing normal NPC whale responses.");
            return;
        }

        // find the closest npc whale that can respond
        NPCWhale targetWhale = FindNearestCallableNPCWhale();

        if (targetWhale == null)
        {
            Debug.Log("No wild NPC whale in ping range.");
            return;
        }

        // if it's close enough, join immediately. otherwise schedule delayed response
        if (targetWhale.IsCloseEnoughToJoin(transform))
        {
            HandleNPCWhaleDiscovery(targetWhale);
        }
        else
        {
            StartCoroutine(DelayedNPCWhaleDiscovery(npcResponseDelay, targetWhale));
        }
    }

    // syncs the call ready indicator on HUD
    private void UpdateCallIndicator()
    {
        if (whaleCallIndicatorUI != null)
        {
            whaleCallIndicatorUI.SetReady(IsCallReady);
        }
    }

    // delays npc whale response based on distance and a random reaction time
    System.Collections.IEnumerator DelayedNPCWhaleDiscovery(float callLength, NPCWhale targetWhale)
    {
        if (targetWhale == null)
            yield break;

        // figure out how far away the whale is
        float distance = Vector3.Distance(transform.position, targetWhale.transform.position);
        float distance01 = Mathf.Clamp01(distance / Mathf.Max(pingRange, 0.01f));
        // square it so distant whales feel proportionally slower to respond
        distance01 = distance01 * distance01;

        // base reaction delay plus extra based on distance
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

    // makes sure we have enough ripple instances pooled
    void EnsureRipplePool()
    {
        if (ripplePrefab == null) return;

        // check if any pooled ripple got destroyed or count changed
        bool needsRebuild = ripplePool == null || ripplePool.Length != rippleRingCount;
        if (!needsRebuild)
            foreach (var r in ripplePool)
                if (r == null) { needsRebuild = true; break; }

        if (!needsRebuild) return;

        // clean up old instances before rebuilding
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

    // spawns concentric ripple rings staggered outward from the whale
    void SpawnRipples()
    {
        if (ripplePrefab == null) return;
        EnsureRipplePool();

        var ripple = WhaleRippleController.Instance;

        // pull settings from the global ripple controller, or use defaults
        float maxR = ripple != null ? ripple.RippleMaxRadius : 20f;
        float distort = ripple != null ? ripple.DistortionStrength : 0f;
        float frag = ripple != null ? ripple.Fragmentation : 0f;
        float dur = ripple != null ? ripple.RippleDuration : 2.5f;

        for (int i = 0; i < rippleRingCount; i++)
        {
            // each ring is slightly delayed and slightly larger than last
            float delay = i * rippleStagger;
            float ringRadius = maxR * (0.65f + i * 0.18f);
            float ringDur = dur + delay * 0.25f;

            // offset slightly downward
            Vector3 rippleOrigin = transform.position + Vector3.down * 0.5f;

            ripplePool[i].Activate(rippleOrigin, ringRadius, distort, frag, ringDur, delay);
        }
    }


    // creates the visual bubble effect for close range whispers
    void SpawnWhisperVisual(Transform origin)
    {
        if (whisperVisualPrefab == null || origin == null) return;

        WhisperVisual visual = Instantiate(
            whisperVisualPrefab,
            origin.position,
            origin.rotation
        );

        // parent it to the origin so it follows the whale
        visual.transform.SetParent(origin);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;
        visual.transform.localScale = Vector3.one * 2f;
    }


    // applies audio distortion effects to the whale call based on environment
    private void UpdateWhaleAudioEffects()
    {
        if (whaleAudioMixer == null) return;

        float d = Mathf.Clamp01(DistortionLevel);

        // square it
        float shaped = d * d;

        // low-pass on a log scale
        float lowPassCutoff = Mathf.Lerp(
            Mathf.Log10(22000f),
            Mathf.Log10(1100f),
            shaped
        );

        lowPassCutoff = Mathf.Pow(10f, lowPassCutoff);

        float highPassCutoff = Mathf.Lerp(10f, 80f, shaped);

        float audioDistortion = Mathf.Lerp(0f, 0.25f, shaped);

        float volume = Mathf.Lerp(0.8f, 0.3f, shaped);

        whaleAudioMixer.SetFloat("whaleLowPassCutoff", lowPassCutoff);
        whaleAudioMixer.SetFloat("whaleHighPassCutoff", highPassCutoff);
        whaleAudioMixer.SetFloat("whaleDistortionLevel", audioDistortion);
        whaleAudioMixer.SetFloat(
            "whaleCallVolume",
            Mathf.Log10(Mathf.Max(volume, 0.0001f)) * 20f
        );
    }

    // handles if npc whale joins pod or respond from distance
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

        // close -> join the pod right away and skip distortion
        if (targetWhale.IsCloseEnoughToJoin(transform))
        {
            PodManager manager = podManager != null ? podManager : PodManager.Instance;

            targetWhale.JoinPod(transform, manager);

            OnResponseReceived?.Invoke(targetWhale.whaleName);

            Debug.Log($"{targetWhale.whaleName} joined the pod.");
            return;
        }

        // distant -> distortion can randomly suppress response
        if (allowDistortionToSuppressNPCResponses && UnityEngine.Random.value < DistortionLevel)
        {
            Debug.Log("NPC whale response was suppressed by distortion.");
            return;
        }

        // play the npc whale's response call at distance-based volume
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

    // sphere overlap to find the nearest npc whale that can respond to a call
    NPCWhale FindNearestCallableNPCWhale()
    {
        Collider[] hits;

        // if no layer mask set, check everything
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

    // same as above but only returns whales close enough to physically join the pod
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

            // extra filter: must be within join distance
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

    // maps distance to a volume multiplier
    float GetNPCResponseVolumeMultiplier(float distance)
    {
        float distance01 = Mathf.Clamp01(distance / Mathf.Max(pingRange, 0.01f));

        return Mathf.Lerp(
            maxDistantResponseVolumeMultiplier,
            minDistantResponseVolumeMultiplier,
            distance01
        );
    }

    // toggle npc responses on/off when a trapped whale encounter starts or ends
    void OnTrappedWhalePriorityChanged(TrappedWhalePriorityEvent priorityEvent)
    {
        trappedWhalePriorityActive = priorityEvent.active;
        activeTrappedWhale = priorityEvent.active ? priorityEvent.trappedWhale : null;

        Debug.Log($"Trapped whale priority active: {trappedWhalePriorityActive}");
    }
}
