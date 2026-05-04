using UnityEngine;

/// <summary>
/// Subscribes to EnvironmentState.OnQualityChanged and smoothly transitions
/// all ocean visual properties (ocean material, underwater fog, tints, volume
/// shader, particles, and above-water fog) between EnvironmentPresets.
///
/// Scene Setup:
///   Attach this component to any persistent GameObject (e.g. GameManager).
///   Wire up the required references in the Inspector. Everything else is
///   discovered automatically at runtime — no additional manual setup needed.
/// </summary>
public class EnvironmentVisuals : MonoBehaviour
{
    // ── References ────────────────────────────────────────────────────────────

    [Header("References")]
    [Tooltip("The OceanWavesStylised component that drives the ocean mesh.")]
    public OceanWavesStylised ocean;

    [Tooltip("The UnderwaterDepth script (handles fog & post-processing swap).")]
    public UnderwaterDepth underwaterDepth;

    [Tooltip("The UnderwaterEffect script (screen-space tint overlay + volume box).")]
    public UnderwaterEffect underwaterEffect;

    [Tooltip("The EnvironmentParticles script for murky-water debris.")]
    public EnvironmentParticles environmentParticles;

    // ── Transition ────────────────────────────────────────────────────────────

    [Header("Transition")]
    [Tooltip("Seconds for a full quality-to-quality visual crossfade.")]
    public float transitionDuration = 3f;

    // ── Private state ─────────────────────────────────────────────────────────

    private Material oceanMat;      // instance material on the ocean mesh renderer
    private Material volumeMat;     // instance material on the underwater volume cube

    private RegionDefinition currentRegion;
    private RegionDefinition targetRegion;

    private RegionVisualSnapshot currentVisuals;
    private RegionVisualSnapshot targetVisuals;

    private float transitionT = 1f;  // 1 = fully arrived at target

    // Cached shader property IDs
    static readonly int ShallowColorId     = Shader.PropertyToID("_ShallowColor");
    static readonly int DeepColorId        = Shader.PropertyToID("_DeepColor");
    static readonly int FoamColorId        = Shader.PropertyToID("_FoamColor");
    static readonly int CausticStrengthId  = Shader.PropertyToID("_CausticStrength");
    static readonly int ShaftStrengthId    = Shader.PropertyToID("_ShaftStrength");

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    void Awake()
    {
        // Grab instance materials so we don't mutate shared assets.
        if (ocean != null)
        {
            var mr = ocean.GetComponent<MeshRenderer>();
            if (mr != null)
                oceanMat = mr.material;          // .material creates an instance automatically
        }
        // The underwater volume material is created at runtime by UnderwaterEffect.
        // We'll grab it in Start once UnderwaterEffect.Start() has run.
    }

    void Start()
    {
        // Switch to Exponential fog so fogDensity actually has a visible effect.
        // Unity's default Linear mode uses start/end distances and ignores density.
        RenderSettings.fog     = true;
        RenderSettings.fogMode = FogMode.Exponential;

        // Try to grab the volume material now that UnderwaterEffect.Start() has run.
        TryGrabVolumeMaterial();

        RegionManager.OnRegionChanged += OnRegionChanged;

        if (RegionManager.Instance != null && RegionManager.Instance.CurrentRegion != null)
        {
            currentRegion = RegionManager.Instance.CurrentRegion;
            targetRegion = currentRegion;

            currentVisuals = new RegionVisualSnapshot(currentRegion);
            targetVisuals = currentVisuals;

            ApplyVisuals(currentVisuals);
        }
    }

    private void Update()
    {
        if (transitionT >= 1f) return;

        transitionT = Mathf.Clamp01(
            transitionT + Time.deltaTime / Mathf.Max(0.001f, transitionDuration)
        );

        RegionVisualSnapshot lerped = RegionVisualSnapshot.Lerp(
            currentVisuals,
            targetVisuals,
            transitionT
        );

        ApplyVisuals(lerped);

        if (transitionT >= 1f)
        {
            currentRegion = targetRegion;
            currentVisuals = targetVisuals;
        }
    }

    private void OnDestroy()
    {
        RegionManager.OnRegionChanged -= OnRegionChanged;

        if (oceanMat != null)
            Destroy(oceanMat);
    }

    private void OnRegionChanged(RegionDefinition newRegion)
    {
        if (newRegion == null) return;

        currentVisuals = RegionVisualSnapshot.Lerp(
            currentVisuals,
            targetVisuals,
            transitionT
        );

        targetRegion = newRegion;
        targetVisuals = new RegionVisualSnapshot(newRegion);
        transitionT = 0f;
    }


    // ── Helpers ─────────────────────────────────────────────────────────────

    private void ApplyVisuals(RegionVisualSnapshot v)
    {
        if (oceanMat != null)
        {
            oceanMat.SetColor(ShallowColorId, v.shallowColor);
            oceanMat.SetColor(DeepColorId, v.deepColor);
            oceanMat.SetColor(FoamColorId, v.foamColor);
        }

        if (underwaterDepth != null)
        {
            underwaterDepth.SetFogColors(v.fogShallow, v.fogDeep, v.fogSurface);
            underwaterDepth.SetWaterQuality(
                v.visibilityDepth,
                v.underwaterFogStart,
                v.underwaterFogEnd,
                v.underwaterFogDensity
            );
        }

        if (underwaterEffect != null)
        {
            underwaterEffect.shallowTint = v.tintShallow;
            underwaterEffect.deepTint = v.tintDeep;
            underwaterEffect.maxTintDepth = v.maxTintDepth;
            underwaterEffect.waterTintIntensity = v.waterTintIntensity;
        }

        TryGrabVolumeMaterial();

        if (volumeMat != null)
        {
            volumeMat.SetColor(ShallowColorId, v.volumeShallow);
            volumeMat.SetColor(DeepColorId, v.volumeDeep);
            volumeMat.SetFloat(CausticStrengthId, v.causticStrength);
            volumeMat.SetFloat(ShaftStrengthId, v.shaftStrength);
        }

        RenderSettings.fogDensity = v.fogDensity;
        RenderSettings.fogColor = v.fogSurface;

        if (environmentParticles != null)
        {
            environmentParticles.SetState(
                v.enableParticles,
                v.particleColor,
                v.particleRate
            );
        }
    }

    // ── Volume material lazy-grab ──────────────────────────────────────────────

    void TryGrabVolumeMaterial()
    {
        if (volumeMat != null) return;

        // UnderwaterEffect creates "_UnderwaterVolume" at runtime; find it.
        var go = GameObject.Find("_UnderwaterVolume");
        if (go != null)
        {
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
                volumeMat = mr.material;   // grab the instance material
        }
    }
}

public struct RegionVisualSnapshot
{
    public Color shallowColor;
    public Color deepColor;
    public Color foamColor;

    public Color fogShallow;
    public Color fogDeep;
    public Color fogSurface;

    public Color tintShallow;
    public Color tintDeep;

    public Color volumeShallow;
    public Color volumeDeep;
    public float causticStrength;
    public float shaftStrength;

    public float fogDensity;

    // Water quality
    public float visibilityDepth;
    public float underwaterFogStart;
    public float underwaterFogEnd;
    public float underwaterFogDensity;
    public float maxTintDepth;
    public float waterTintIntensity;

    public bool enableParticles;
    public Color particleColor;
    public float particleRate;

    public RegionVisualSnapshot(RegionDefinition r)
    {
        shallowColor = r.shallowColor;
        deepColor = r.deepColor;
        foamColor = r.foamColor;

        fogShallow = r.fogShallow;
        fogDeep = r.fogDeep;
        fogSurface = r.fogSurface;

        tintShallow = r.tintShallow;
        tintDeep = r.tintDeep;

        volumeShallow = r.volumeShallow;
        volumeDeep = r.volumeDeep;
        causticStrength = r.causticStrength;
        shaftStrength = r.shaftStrength;

        fogDensity = r.fogDensity;

        visibilityDepth = r.visibilityDepth;
        underwaterFogStart = r.underwaterFogStart;
        underwaterFogEnd = r.underwaterFogEnd;
        underwaterFogDensity = r.underwaterFogDensity;
        maxTintDepth = r.maxTintDepth;
        waterTintIntensity = r.waterTintIntensity;

        enableParticles = r.enableParticles;
        particleColor = r.particleColor;
        particleRate = r.particleRate;
    }

    public static RegionVisualSnapshot Lerp(
        RegionVisualSnapshot a,
        RegionVisualSnapshot b,
        float t
    )
    {
        return new RegionVisualSnapshot
        {
            shallowColor = Color.Lerp(a.shallowColor, b.shallowColor, t),
            deepColor = Color.Lerp(a.deepColor, b.deepColor, t),
            foamColor = Color.Lerp(a.foamColor, b.foamColor, t),

            fogShallow = Color.Lerp(a.fogShallow, b.fogShallow, t),
            fogDeep = Color.Lerp(a.fogDeep, b.fogDeep, t),
            fogSurface = Color.Lerp(a.fogSurface, b.fogSurface, t),

            tintShallow = Color.Lerp(a.tintShallow, b.tintShallow, t),
            tintDeep = Color.Lerp(a.tintDeep, b.tintDeep, t),

            volumeShallow = Color.Lerp(a.volumeShallow, b.volumeShallow, t),
            volumeDeep = Color.Lerp(a.volumeDeep, b.volumeDeep, t),
            causticStrength = Mathf.Lerp(a.causticStrength, b.causticStrength, t),
            shaftStrength = Mathf.Lerp(a.shaftStrength, b.shaftStrength, t),

            fogDensity = Mathf.Lerp(a.fogDensity, b.fogDensity, t),

            visibilityDepth = Mathf.Lerp(a.visibilityDepth, b.visibilityDepth, t),
            underwaterFogStart = Mathf.Lerp(a.underwaterFogStart, b.underwaterFogStart, t),
            underwaterFogEnd = Mathf.Lerp(a.underwaterFogEnd, b.underwaterFogEnd, t),
            underwaterFogDensity = Mathf.Lerp(a.underwaterFogDensity, b.underwaterFogDensity, t),
            maxTintDepth = Mathf.Lerp(a.maxTintDepth, b.maxTintDepth, t),
            waterTintIntensity = Mathf.Lerp(a.waterTintIntensity, b.waterTintIntensity, t),

            enableParticles = t >= 0.5f ? b.enableParticles : a.enableParticles,
            particleColor = Color.Lerp(a.particleColor, b.particleColor, t),
            particleRate = Mathf.Lerp(a.particleRate, b.particleRate, t)
        };
    }
}