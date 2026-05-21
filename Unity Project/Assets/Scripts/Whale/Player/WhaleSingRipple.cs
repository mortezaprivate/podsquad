/* one expanding ripple ring for the whale's song*/
using System.Collections.Generic;
using UnityEngine;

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

    // set by WhaleCall when it calls Activate()
    float   maxRadius;
    float   distortionStrength;
    float   fragmentation;
    float   duration;
    float   startDelay;
    Vector3 origin;
    float   noiseSeed;

    float elapsed;
    bool  isRunning;

    // each visible arc segment a line renderer
    const int MaxArcs = 8;
    LineRenderer[] arcRenderers;

    struct ArcSpan { public int start; public int count; }
    readonly List<ArcSpan> activeArcs = new();

    // perlin noise settings
    const float NoiseFrequency = 2.8f;
    const float NoiseSpeed     = 2.2f;

    void Awake()
    {
        // pre build a pool of arc child objects with line renderers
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

    // tries to find a transparent shader, falls back if not available
    Material BuildMaterial()
    {
        if (ringMaterial != null) return ringMaterial;

        Shader sh = Shader.Find("Universal Render Pipeline/Unlit")
                 ?? Shader.Find("Sprites/Default")
                 ?? Shader.Find("Unlit/Transparent");

        var mat = new Material(sh) { color = Color.white };

        // flip URP to transparent mode if available
        if (mat.HasProperty("_Surface"))
        {
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend",   0f);
            mat.renderQueue = 3000;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        }

        return mat;
    }

    // called by WhaleCall to start ring's expansion
    public void Activate(Vector3 worldOrigin, float maxR, float distortion,
                         float frag, float ringDuration, float delay)
    {
        origin            = worldOrigin;
        maxRadius         = maxR;
        distortionStrength = distortion;
        fragmentation     = frag;
        duration          = ringDuration;
        startDelay        = delay;
        elapsed           = -delay;
        noiseSeed         = Random.Range(0f, 100f);
        isRunning         = true;

        BakeArcs();
    }

    // builds a visibility mask, carves random gaps, then assigns arcs to line renderers
    void BakeArcs()
    {
        // turn everything off
        foreach (var lr in arcRenderers)
            lr.gameObject.SetActive(false);
        activeArcs.Clear();

        // start with all segments visible
        bool[] visible = new bool[segmentsPerCircle];
        for (int i = 0; i < segmentsPerCircle; i++) visible[i] = true;

        // carve random gap chunks if fragmentation on
        if (fragmentation > 0f)
        {
            int numGaps  = Mathf.Max(1, Mathf.RoundToInt(fragmentation * 4f));
            int minGapSz = Mathf.Max(2, segmentsPerCircle / 16);
            int maxGapSz = Mathf.Max(minGapSz + 1, segmentsPerCircle / 7);

            for (int g = 0; g < numGaps; g++)
            {
                int gStart = Random.Range(0, segmentsPerCircle);
                int gLen   = Random.Range(minGapSz, maxGapSz + 1);
                for (int k = 0; k < gLen; k++)
                    visible[(gStart + k) % segmentsPerCircle] = false;
            }
        }

        // walk through mask and find contiguous visible runs
        int arcIdx = 0;
        int idx    = 0;

        while (idx < segmentsPerCircle && arcIdx < MaxArcs)
        {
            if (!visible[idx]) { idx++; continue; }

            int runStart = idx;
            while (idx < segmentsPerCircle && visible[idx]) idx++;
            int runLen = idx - runStart;

            // skip tiny slivers
            if (runLen < 2) continue;

            activeArcs.Add(new ArcSpan { start = runStart, count = runLen });

            var lr = arcRenderers[arcIdx];
            // +1 to close the arc endpoint
            lr.positionCount = runLen + 1;
            lr.gameObject.SetActive(true);
            arcIdx++;
        }
    }

    void Update()
    {
        if (!isRunning) return;

        elapsed += Time.deltaTime;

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

        // fade out as ring expands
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
                // wrap around the circle to close each arc
                int   segIdx = (arc.start + v) % segmentsPerCircle;
                float angle  = (segIdx / (float)segmentsPerCircle) * Mathf.PI * 2f;
                // add perlin noise offset
                float r      = radius + NoiseOffset(angle);
                lr.SetPosition(v, origin + new Vector3(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r));
            }
        }

        // ring finished expanding -> hide everything
        if (t >= 1f)
        {
            isRunning = false;
            foreach (var lr in arcRenderers)
                lr.gameObject.SetActive(false);
        }
    }

    // calculates noise offset that makes the ring look wobbly
    float NoiseOffset(float angle)
    {
        if (distortionStrength <= 0f) return 0f;

        float noise = Mathf.PerlinNoise(
            angle * NoiseFrequency + noiseSeed,
            Mathf.Max(0f, elapsed) * NoiseSpeed + noiseSeed * 0.37f);

        // remap 0..1 to -1..1 and scale by strength and ring size
        return (noise - 0.5f) * 2f * distortionStrength * maxRadius * 0.22f;
    }
}
