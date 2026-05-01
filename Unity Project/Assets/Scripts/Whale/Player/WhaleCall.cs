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
    public float pingRange    = 80f;
    public float pingCooldown = 3f;
    public float whisperRange = 15f;      // mother-calf short-range call

    [Header("Audio")]
    [SerializeField] private AudioClip[] singSounds;
    [SerializeField] private AudioClip[] whisperSounds;
    [SerializeField] private AudioMixer whaleAudioMixer;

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

    // C# events
    public event Action         OnPingSent;
    public event Action<string> OnResponseReceived;  // companion name

    // ── Internal ──────────────────────────────────────────────────────────
    WhaleInput       input;
    float            cooldownTimer;
    WhaleSingRipple[] ripplePool;

    // ── Lifecycle ──────────────────────────────────────────────────────────

    void Start()
    {
        input = GetComponent<WhaleInput>();
        EnsureRipplePool();
    }

    void Update()
    {
        cooldownTimer -= Time.deltaTime;

        if (IsGameplayActive() && input != null && input.callPressed && cooldownTimer <= 0f)
            SendPing();
    }

    // ── Public API ────────────────────────────────────────────────────────

    /// <summary>
    /// Public entry point for the Call button and any other external trigger.
    /// Respects the current cooldown — identical to pressing E.
    /// </summary>
    public void TryCall()
    {
        if (IsGameplayActive() && cooldownTimer <= 0f)
            SendPing();
    }

    /// <summary>
    /// Short-range "whisper" to calf. Triggered by interact input (F key) near calf.
    /// </summary>
    public void SendWhisper()
    {
        var hits = Physics.OverlapSphere(transform.position, whisperRange);
        foreach (var hit in hits)
        {
            var npcAI = hit.GetComponent<NPCWhaleAI>();
            if (npcAI != null && npcAI.whaleType == "calf")
            {
                OnResponseReceived?.Invoke(npcAI.whaleName);
                EventBus.Publish(new WhaleCallResponseEvent
                {
                    origin    = hit.transform.position,
                    whaleName = npcAI.whaleName
                });
            }
        }
    }

    // ── Core ping logic ───────────────────────────────────────────────────

    void SendPing()
    {
        if (!IsGameplayActive())
            return;

        cooldownTimer = pingCooldown;
        OnPingSent?.Invoke();

        // ── Audio ─────────────────────────────────────────────────────────
        if (singSounds != null && singSounds.Length > 0)
        {
            UpdateWhaleAudioEffects();

            // Play whale sound
            SoundFXManager.instance.PlayWhaleCall(singSounds, transform, 1f, 0.3f, 1f);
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

        // Find companions in range — distortion suppresses responses randomly
        var hits = Physics.OverlapSphere(transform.position, pingRange);
        foreach (var hit in hits)
        {
            var npcAI = hit.GetComponent<NPCWhaleAI>();
            if (npcAI == null) continue;

            if (UnityEngine.Random.value < DistortionLevel)
                continue;

            string whaleName = npcAI.whaleName;
            OnResponseReceived?.Invoke(whaleName);

            EventBus.Publish(new WhaleCallResponseEvent
            {
                origin    = hit.transform.position,
                whaleName = whaleName
            });
        }
    }

    // This checks gameplay state in case game is already over
    bool IsGameplayActive()
    {
        return GameManager.Instance == null ||
               (GameManager.Instance.state != GameState.GameOver &&
                GameManager.Instance.state != GameState.Paused);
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
}
