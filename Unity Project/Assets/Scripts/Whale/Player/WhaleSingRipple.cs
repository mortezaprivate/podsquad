using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One expanding ripple ring of the whale's song call.
/// Multiple instances are spawned by WhaleCall (one per concentric ring) staggered in time.
///
/// Visual behaviour is driven by EnvironmentState at the moment TryCall() fires:
///   HelpWhale          -> smooth white ring, expands to ~32 world units
///   CommercialShipping -> squiggly (Perlin noise) + broken arcs, expands to ~11 world units
///
/// The ring propagates on the XZ plane from the whale's world position.
///
/// Prefab Setup:
///   1. Create empty GameObject
///   2. Add this WhaleSingRipple component
///   3. Assign a RingMaterial
///   4. Drag the GameObject into Prefabs/VFX/ to create the prefab
///   5. Delete it from the Hierarchy
///   6. Assign the prefab to WhaleCall -> Ripple Prefab in the Inspector
/// </summary>
public class WhaleSingRipple : MonoBehaviour
{
    [Header("Ring Shape")]
    [Tooltip("Vertices per full circle. Higher = smoother.")]
    public int segmentsPerCircle = 64;

    [Tooltip("Line thickness in world units.")]
    public float lineWidth = 0.18f;

    [Header("Material (optional)")]
    [Tooltip("Assign a transparent, vertex-colour-supporting material (e.g. Sprites/Default). " +
             "Leave null to auto-create one at runtime.")]
    public Material ringMaterial;

    // ── Set by WhaleCall via Activate() ───────────────────────────────────
    float   maxRadius;
    float   distortionStrength;
    float   fragmentation;
    float   duration;
    float   startDelay;
    Vector3 origin;
    float   noiseSeed;

    // ── Internal ──────────────────────────────────────────────────────────
    float elapsed;
    bool  isRunning;

    // Each visible arc of the ring gets its own LineRenderer child.
    const int MaxArcs = 8;
    LineRenderer[] arcRenderers;

    struct ArcSpan { public int start; public int count; }
    readonly List<ArcSpan> activeArcs = new();

    // Distortion tuning
    const float NoiseFrequency = 2.8f;  // squiggles around the ring circumference
    const float NoiseSpeed     = 2.2f;  // how fast the squiggle animates over time

    // ── Lifecycle ──────────────────────────────────────────────────────────

    void Awake()
    {
        // Build the pool of arc child GameObjects.
        arcRenderers = new LineRenderer[MaxArcs];
        Material mat = BuildMaterial();

        for (int i = 0; i < MaxArcs; i++)
        {
            var go = new GameObject($"Arc_{i}");
            go.transform.SetParent(transform, false);

            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace              = true;
            lr.loop                       = false;
            lr.widthMultiplier            = lineWidth;
            lr.shadowCastingMode          = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows             = false;
            lr.sharedMaterial             = mat;
            lr.startColor                 = Color.white;
            lr.endColor                   = Color.white;
            lr.numCapVertices             = 0;

            go.SetActive(false);
            arcRenderers[i] = lr;
        }
    }

    Material BuildMaterial()
    {
        if (ringMaterial != null) return ringMaterial;

        // Try URP Unlit (transparent), fall back to Sprites/Default which supports vertex alpha.
        Shader sh = Shader.Find("Universal Render Pipeline/Unlit")
                 ?? Shader.Find("Sprites/Default")
                 ?? Shader.Find("Unlit/Transparent");

        var mat = new Material(sh) { color = Color.white };

        // URP: enable transparency surface type
        if (mat.HasProperty("_Surface"))
        {
            mat.SetFloat("_Surface", 1f);   // 0 = Opaque, 1 = Transparent
            mat.SetFloat("_Blend",   0f);   // Alpha blend
            mat.renderQueue = 3000;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        }

        return mat;
    }

    // ── Public API ────────────────────────────────────────────────────────

    /// <summary>
    /// Activate this ring instance. Called by WhaleCall for each concentric ring.
    /// </summary>
    /// <param name="worldOrigin">World position of the whale at call time.</param>
    /// <param name="maxR">Maximum radius this ring expands to.</param>
    /// <param name="distortion">Perlin noise offset strength (0 = clean, 1 = maximum squiggle).</param>
    /// <param name="frag">Fragmentation level (0 = full circle, 1 = mostly broken arcs).</param>
    /// <param name="ringDuration">Seconds for this ring to expand from 0 → maxR.</param>
    /// <param name="delay">Stagger delay before this ring starts (seconds).</param>
    public void Activate(Vector3 worldOrigin, float maxR, float distortion,
                         float frag, float ringDuration, float delay)
    {
        origin            = worldOrigin;
        maxRadius         = maxR;
        distortionStrength = distortion;
        fragmentation     = frag;
        duration          = ringDuration;
        startDelay        = delay;
        elapsed           = -delay;    // negative: counts up through delay then into expansion
        noiseSeed         = Random.Range(0f, 100f);
        isRunning         = true;

        BakeArcs();
    }

    // ── Fragment baking ────────────────────────────────────────────────────

    /// <summary>
    /// Builds a boolean visibility mask for all segments, carves random gap chunks into it,
    /// then finds contiguous visible runs (arcs) and assigns them to child LineRenderers.
    /// </summary>
    void BakeArcs()
    {
        // Disable all arc renderers first.
        foreach (var lr in arcRenderers)
            lr.gameObject.SetActive(false);
        activeArcs.Clear();

        // ── Build visibility mask ──────────────────────────────────────────
        bool[] visible = new bool[segmentsPerCircle];
        for (int i = 0; i < segmentsPerCircle; i++) visible[i] = true;

        if (fragmentation > 0f)
        {
            // Carve N gap chunks of random size into the ring.
            int numGaps  = Mathf.Max(1, Mathf.RoundToInt(fragmentation * 4f));  // 1–4 gaps
            int minGapSz = Mathf.Max(2, segmentsPerCircle / 16);               // ~4 segs
            int maxGapSz = Mathf.Max(minGapSz + 1, segmentsPerCircle / 7);     // ~9 segs

            for (int g = 0; g < numGaps; g++)
            {
                int gStart = Random.Range(0, segmentsPerCircle);
                int gLen   = Random.Range(minGapSz, maxGapSz + 1);
                for (int k = 0; k < gLen; k++)
                    visible[(gStart + k) % segmentsPerCircle] = false;
            }
        }

        // ── Find contiguous visible runs → arcs ───────────────────────────
        int arcIdx = 0;
        int idx    = 0;

        while (idx < segmentsPerCircle && arcIdx < MaxArcs)
        {
            if (!visible[idx]) { idx++; continue; }

            int runStart = idx;
            while (idx < segmentsPerCircle && visible[idx]) idx++;
            int runLen = idx - runStart;

            if (runLen < 2) continue; // skip single-segment slivers

            activeArcs.Add(new ArcSpan { start = runStart, count = runLen });

            var lr = arcRenderers[arcIdx];
            lr.positionCount = runLen + 1; // +1 closes the arc end
            lr.gameObject.SetActive(true);
            arcIdx++;
        }
    }

    // ── Update ────────────────────────────────────────────────────────────

    void Update()
    {
        if (!isRunning) return;

        elapsed += Time.deltaTime;

        // Still in stagger delay — hold arcs at origin (invisible)
        if (elapsed < 0f)
        {
            foreach (var lr in arcRenderers)
                if (lr.gameObject.activeSelf)
                    for (int v = 0; v < lr.positionCount; v++)
                        lr.SetPosition(v, origin);
            return;
        }

        float t      = Mathf.Clamp01(elapsed / duration);
        float radius = t * maxRadius;

        // Alpha: full opacity at centre, fades to zero at edge using power curve
        float alpha = Mathf.Pow(1f - t, 1.5f);
        Color col   = new Color(1f, 1f, 1f, alpha);

        for (int a = 0; a < activeArcs.Count; a++)
        {
            ArcSpan    arc = activeArcs[a];
            LineRenderer lr = arcRenderers[a];

            lr.startColor = col;
            lr.endColor   = col;

            for (int v = 0; v <= arc.count; v++)
            {
                // Wrap segment index around the circle to close the arc.
                int   segIdx = (arc.start + v) % segmentsPerCircle;
                float angle  = (segIdx / (float)segmentsPerCircle) * Mathf.PI * 2f;
                float r      = radius + NoiseOffset(angle);
                lr.SetPosition(v, origin + new Vector3(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r));
            }
        }

        if (t >= 1f)
        {
            isRunning = false;
            foreach (var lr in arcRenderers)
                lr.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Per-vertex radius noise offset that creates the squiggly distortion effect.
    /// </summary>
    float NoiseOffset(float angle)
    {
        if (distortionStrength <= 0f) return 0f;

        float noise = Mathf.PerlinNoise(
            angle * NoiseFrequency + noiseSeed,
            Mathf.Max(0f, elapsed) * NoiseSpeed + noiseSeed * 0.37f);

        // Remap 0..1 → -1..1, scale by environment strength and ring size
        return (noise - 0.5f) * 2f * distortionStrength * maxRadius * 0.22f;
    }
}
