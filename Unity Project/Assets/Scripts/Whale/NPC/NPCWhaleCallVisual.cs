using UnityEngine;

public class NPCWhaleCallVisual : MonoBehaviour
{
    [Header("Ripple Effect")]
    public WhaleSingRipple ripplePrefab;
    public int rippleRingCount = 2;
    public float rippleStagger = 0.22f;

    [Header("NPC Ripple Tuning")]
    public float rippleRadiusMultiplier = 0.6f;
    public float rippleDurationMultiplier = 0.8f;
    public float verticalOffset = -0.5f;

    private WhaleSingRipple[] ripplePool;

    void Start()
    {
        EnsureRipplePool();
    }

    public void SpawnCallRipples()
    {
        if (ripplePrefab == null)
            return;

        EnsureRipplePool();

        var ripple = WhaleRippleController.Instance;

        float maxR = ripple != null ? ripple.RippleMaxRadius : 20f;
        float distort = ripple != null ? ripple.DistortionStrength : 0f;
        float frag = ripple != null ? ripple.Fragmentation : 0f;
        float dur = ripple != null ? ripple.RippleDuration : 2.5f;

        maxR *= rippleRadiusMultiplier;
        dur *= rippleDurationMultiplier;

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

    void EnsureRipplePool()
    {
        if (ripplePrefab == null)
            return;

        bool needsRebuild = ripplePool == null || ripplePool.Length != rippleRingCount;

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

        if (ripplePool != null)
        {
            foreach (var ripple in ripplePool)
            {
                if (ripple != null)
                    Destroy(ripple.gameObject);
            }
        }

        ripplePool = new WhaleSingRipple[rippleRingCount];

        for (int i = 0; i < rippleRingCount; i++)
        {
            WhaleSingRipple instance = Instantiate(ripplePrefab);
            instance.name = $"{name}_NPCRipple_{i}";
            ripplePool[i] = instance;
        }
    }
}