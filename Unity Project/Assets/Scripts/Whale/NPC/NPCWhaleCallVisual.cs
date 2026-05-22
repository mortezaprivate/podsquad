using UnityEngine;

/* Spawns and manages ripple visual effects for NPC whale calls. */
public class NPCWhaleCallVisual : MonoBehaviour
{
    [Header("Ripple Effect")]

    // Ripple prefab used for NPC whale call visuals.
    public WhaleSingRipple ripplePrefab;

    // Number of ripple rings spawned per call.
    public int rippleRingCount = 2;

    // Delay between each ripple ring.
    public float rippleStagger = 0.22f;

    [Header("NPC Ripple Tuning")]

    // Scale multiplier for NPC ripple radius.
    public float rippleRadiusMultiplier = 0.6f;

    // Scale multiplier for NPC ripple duration.
    public float rippleDurationMultiplier = 0.8f;

    // Vertical offset for ripple spawn position.
    public float verticalOffset = -0.5f;

    // Reusable pool of ripple instances.
    private WhaleSingRipple[] ripplePool;

    /* Ensures ripple instances are available when the scene starts. */
    void Start()
    {
        EnsureRipplePool();
    }

    /* Activates ripple visuals for an NPC whale call. */
    public void SpawnCallRipples()
    {
        if (ripplePrefab == null)
            return;

        EnsureRipplePool();

        var ripple = WhaleRippleController.Instance;

        // Read current ripple settings from the global ripple controller.
        float maxR = ripple != null ? ripple.RippleMaxRadius : 20f;
        float distort = ripple != null ? ripple.DistortionStrength : 0f;
        float frag = ripple != null ? ripple.Fragmentation : 0f;
        float dur = ripple != null ? ripple.RippleDuration : 2.5f;

        maxR *= rippleRadiusMultiplier;
        dur *= rippleDurationMultiplier;

        // Activate each ripple ring with staggered timing.
        for (int i = 0; i < rippleRingCount; i++)
        {
            float delay = i * rippleStagger;
            float ringRadius = maxR * (0.65f + i * 0.18f);
            float ringDur = dur + delay * 0.25f;

            Vector3 rippleOrigin = transform.position + Vector3.up * verticalOffset;

            ripplePool[i].Activate(
                rippleOrigin,
                ringRadius,
                distort,
                frag,
                ringDur,
                delay
            );
        }
    }

    /* Creates or rebuilds the ripple pool when needed. */
    void EnsureRipplePool()
    {
        if (ripplePrefab == null)
            return;

        bool needsRebuild = ripplePool == null || ripplePool.Length != rippleRingCount;

        // Check whether any pooled ripple reference has been destroyed.
        if (!needsRebuild)
        {
            foreach (var ripple in ripplePool)
            {
                if (ripple == null)
                {
                    needsRebuild = true;
                    break;
                }
            }
        }

        if (!needsRebuild)
            return;

        // Destroy existing pooled ripples before rebuilding.
        if (ripplePool != null)
        {
            foreach (var ripple in ripplePool)
            {
                if (ripple != null)
                    Destroy(ripple.gameObject);
            }
        }

        ripplePool = new WhaleSingRipple[rippleRingCount];

        // Instantiate reusable ripple instances.
        for (int i = 0; i < rippleRingCount; i++)
        {
            WhaleSingRipple instance = Instantiate(ripplePrefab);
            instance.name = $"{name}_NPCRipple_{i}";
            ripplePool[i] = instance;
        }
    }
}