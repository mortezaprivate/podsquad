using UnityEngine;

// Blends ocean colours, fog, tint, volume shader, and particles between migration regions.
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
    [Tooltip("Seconds for a full quality-to-quality visual crossfade (used after crossing; " +
             "lookahead blending is position-driven and ignores this during approach).")]
    public float transitionDuration = 3f;

    [Tooltip("Start blending the next region's visuals this many world units before the boundary. " +
             "Set 0 to disable and use trigger-only blending.")]
    public float blendStartDistance = 120f;

    [Tooltip("Player/whale transform for look-ahead blending. Auto-found via 'Player' tag if left empty.")]
    [SerializeField] Transform playerTransform;

    // ── Private state ─────────────────────────────────────────────────────────

    private Material oceanMat;      // instance material on the ocean mesh renderer
    private Material volumeMat;     // instance material on the underwater volume cube

    private RegionDefinition currentRegion;
    private RegionDefinition targetRegion;

    private RegionVisualSnapshot currentVisuals;
    private RegionVisualSnapshot targetVisuals;

    private float transitionT = 1f;  // 1 = fully arrived at target

    [Header("Locked Fog Baseline")]
    [SerializeField] private Color baselineFogShallow = new Color(0.22f, 0.42f, 0.56f, 0.34117648f);
    [SerializeField] private Color baselineFogDeep = new Color(0.01f, 0.02f, 0.04f, 1f);
    [SerializeField] private Color baselineFogSurface = new Color(0.70f, 0.70f, 0.72f, 1f);
    [SerializeField] private float baselineSurfaceFogDensity = 0.0073f;
    [SerializeField] private float baselineUnderwaterShallowFogDensity = 0.012f;
    [SerializeField] private float baselineUnderwaterDeepFogDensity = 0.022f;
    [SerializeField] private float baselineUnderwaterFarClip = 420f;

    [Header("Late-Region Underwater Fog")]
    [Tooltip("1-based region index where underwater fog begins reducing.")]
    [SerializeField] private float reducedUnderwaterFogStartRegion = 4f;
    [SerializeField] private float reducedUnderwaterShallowFogDensity = 0.003f;
    [SerializeField] private float reducedUnderwaterDeepFogDensity = 0.007f;

    [Header("Region 5 Underwater Visibility")]
    [SerializeField] private float regionFiveUnderwaterFarClip = 900f;
    [SerializeField] private float regionFiveShallowFogDensity = 0.0008f;
    [SerializeField] private float regionFiveDeepFogDensity = 0.0025f;

    [Header("Underwater Visibility")]
    [Range(0.25f, 1f)] [SerializeField] private float underwaterFogDensityMultiplier = 0.75f;
    [Range(0.25f, 1f)] [SerializeField] private float underwaterTintAlphaMultiplier = 0.55f;
    [Range(0.25f, 1f)] [SerializeField] private float underwaterVolumeAlphaMultiplier = 0.55f;

    [Header("Above-Water Ocean Haze")]
    [Tooltip("Base opacity of the ocean surface before depth-based haze is added.")]
    [Range(0f, 1f)] [SerializeField] private float oceanSurfaceOpacity = 0.78f;
    [Tooltip("Distance through the water surface before the above-water view becomes mostly obscured.")]
    [SerializeField] private float waterColumnObscureDistance = 65f;
    [Tooltip("How strongly looking through the water surface is blended toward underwater fog.")]
    [Range(0f, 1f)] [SerializeField] private float waterColumnObscureStrength = 0.85f;
    [Tooltip("How opaque the water surface becomes where the water column is deep.")]
    [Range(0f, 1f)] [SerializeField] private float waterColumnObscureAlpha = 0.85f;

    // Tracks which next-region index we've started a lookahead blend for (-1 = none).
    private int m_lookaheadRegionIndex = -1;

    // Cached shader property IDs
    static readonly int ShallowColorId     = Shader.PropertyToID("_ShallowColor");
    static readonly int DeepColorId        = Shader.PropertyToID("_DeepColor");
    static readonly int FoamColorId        = Shader.PropertyToID("_FoamColor");
    static readonly int CausticStrengthId  = Shader.PropertyToID("_CausticStrength");
    static readonly int ShaftStrengthId    = Shader.PropertyToID("_ShaftStrength");
    static readonly int SurfaceOpacityId = Shader.PropertyToID("_SurfaceOpacity");
    static readonly int UnderwaterObscureColorId = Shader.PropertyToID("_UnderwaterObscureColor");
    static readonly int UnderwaterObscureDistanceId = Shader.PropertyToID("_UnderwaterObscureDistance");
    static readonly int UnderwaterObscureStrengthId = Shader.PropertyToID("_UnderwaterObscureStrength");
    static readonly int UnderwaterObscureAlphaId = Shader.PropertyToID("_UnderwaterObscureAlpha");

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
        InitializeFogBaseline();

        // Try to grab the volume material now that UnderwaterEffect.Start() has run.
        TryGrabVolumeMaterial();

        if (playerTransform == null)
        {
            // Auto-find the whale if the reference was not wired in the Inspector.
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTransform = p.transform;
        }

        RegionManager.OnRegionChanged += OnRegionChanged;

        if (RegionManager.Instance != null && RegionManager.Instance.CurrentRegion != null)
        {
            currentRegion = RegionManager.Instance.CurrentRegion;
            targetRegion = currentRegion;

            currentVisuals = new RegionVisualSnapshot(currentRegion);
            targetVisuals = currentVisuals;

            // Apply immediately so visuals match the starting region on frame one.
            ApplyVisuals(currentVisuals);
        }
    }

    private void Update()
    {
        float posT = GetLookaheadT();

        if (posT >= 0f)
        {
            // Position-driven: advance t only forward (player can't un-approach the boundary).
            transitionT = Mathf.Max(transitionT, posT);
        }
        else if (transitionT < 1f)
        {
            // Time-driven: used after crossing the boundary or when lookahead is disabled.
            transitionT = Mathf.Clamp01(
                transitionT + Time.deltaTime / Mathf.Max(0.001f, transitionDuration)
            );
        }

        if (transitionT >= 1f)
        {
            currentRegion  = targetRegion;
            currentVisuals = targetVisuals;
            return;
        }

        float eased = Mathf.SmoothStep(0f, 1f, transitionT);
        ApplyVisuals(RegionVisualSnapshot.Lerp(currentVisuals, targetVisuals, eased));
    }

    // Returns position-based t [0, 1] when the player is inside the blend zone
    // approaching the next region boundary; returns -1 when not applicable.
    private float GetLookaheadT()
    {
        if (blendStartDistance <= 0f || playerTransform == null) return -1f;

        var rm = RegionManager.Instance;
        if (rm == null) return -1f;

        int nextIdx = rm.CurrentIndex + 1;
        if (nextIdx >= rm.regions.Length || rm.regions[nextIdx] == null)
        {
            m_lookaheadRegionIndex = -1;
            return -1f;
        }

        float boundaryZ = (rm.CurrentIndex + 1) * rm.regionLength;
        float dist      = boundaryZ - playerTransform.position.z;

        // Outside the blend zone or already past the boundary.
        if (dist <= 0f || dist > blendStartDistance)
        {
            if (m_lookaheadRegionIndex == nextIdx)
                m_lookaheadRegionIndex = -1;
            return -1f;
        }

        // Entering the blend zone for this next region for the first time.
        var nextRegion = rm.regions[nextIdx];
        if (m_lookaheadRegionIndex != nextIdx)
        {
            // Capture the current blend result before aiming at the next region.
            currentVisuals         = RegionVisualSnapshot.Lerp(currentVisuals, targetVisuals, transitionT);
            targetRegion           = nextRegion;
            targetVisuals          = new RegionVisualSnapshot(nextRegion);
            transitionT            = 0f;
            m_lookaheadRegionIndex = nextIdx;
        }

        return 1f - Mathf.Clamp01(dist / blendStartDistance);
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

        m_lookaheadRegionIndex = -1;

        // Lookahead already set this region as the target and is mid-blend —
        // let it continue rather than restarting from zero.
        if (targetRegion == newRegion && transitionT < 1f)
            return;

        // Snapshot wherever we currently are and start a fresh blend toward the new region.
        currentVisuals = RegionVisualSnapshot.Lerp(currentVisuals, targetVisuals, transitionT);
        targetRegion   = newRegion;
        targetVisuals  = new RegionVisualSnapshot(newRegion);
        transitionT    = 0f;
    }


    // ── Helpers ─────────────────────────────────────────────────────────────

    private void ApplyVisuals(RegionVisualSnapshot v)
    {
        if (oceanMat != null)
        {
            // These shader IDs control the visible ocean surface material.
            oceanMat.SetColor(ShallowColorId, v.shallowColor);
            oceanMat.SetColor(DeepColorId, v.deepColor);
            oceanMat.SetColor(FoamColorId, v.foamColor);
            oceanMat.SetFloat(SurfaceOpacityId, oceanSurfaceOpacity);
            oceanMat.SetColor(UnderwaterObscureColorId, baselineFogShallow);
            oceanMat.SetFloat(UnderwaterObscureDistanceId, waterColumnObscureDistance);
            oceanMat.SetFloat(UnderwaterObscureStrengthId, waterColumnObscureStrength);
            oceanMat.SetFloat(UnderwaterObscureAlphaId, waterColumnObscureAlpha);
        }

        if (underwaterDepth != null)
        {
            // Later regions deliberately reduce underwater fog so the player can see farther.
            float reducedFogT = Mathf.Clamp01(
                Mathf.InverseLerp(
                    reducedUnderwaterFogStartRegion - 1f,
                    reducedUnderwaterFogStartRegion,
                    v.regionIndex
                )
            );

            float shallowFogDensity = Mathf.Lerp(
                baselineUnderwaterShallowFogDensity,
                reducedUnderwaterShallowFogDensity,
                reducedFogT
            );

            float deepFogDensity = Mathf.Lerp(
                baselineUnderwaterDeepFogDensity,
                reducedUnderwaterDeepFogDensity,
                reducedFogT
            );

            float regionFiveT = Mathf.Clamp01(Mathf.InverseLerp(4f, 5f, v.regionIndex));
            // Region 5 gets its own visibility target because it is the final deep area.
            shallowFogDensity = Mathf.Lerp(
                shallowFogDensity,
                regionFiveShallowFogDensity,
                regionFiveT
            );
            deepFogDensity = Mathf.Lerp(
                deepFogDensity,
                regionFiveDeepFogDensity,
                regionFiveT
            );

            shallowFogDensity *= underwaterFogDensityMultiplier;
            deepFogDensity *= underwaterFogDensityMultiplier;

            underwaterDepth.SetFogSettings(
                baselineFogShallow,
                baselineFogDeep,
                baselineFogSurface,
                baselineSurfaceFogDensity,
                shallowFogDensity,
                deepFogDensity
            );

            underwaterDepth.SetUnderwaterViewDistance(
                Mathf.Lerp(
                    baselineUnderwaterFarClip,
                    regionFiveUnderwaterFarClip,
                    regionFiveT
                )
            );
        }

        if (underwaterEffect != null)
        {
            // Scale alpha, not colour, so the region tint stays the same hue but feels less heavy.
            underwaterEffect.shallowTint = ScaleAlpha(v.tintShallow, underwaterTintAlphaMultiplier);
            underwaterEffect.deepTint = ScaleAlpha(v.tintDeep, underwaterTintAlphaMultiplier);
        }

        TryGrabVolumeMaterial();

        if (volumeMat != null)
        {
            volumeMat.SetColor(ShallowColorId, ScaleAlpha(v.volumeShallow, underwaterVolumeAlphaMultiplier));
            volumeMat.SetColor(DeepColorId, ScaleAlpha(v.volumeDeep, underwaterVolumeAlphaMultiplier));
            volumeMat.SetFloat(CausticStrengthId, v.causticStrength);
            volumeMat.SetFloat(ShaftStrengthId, v.shaftStrength);
        }

        // Keep surface fog locked to the Region 1 baseline; underwater density
        // can still ease down for the final regions.
        RenderSettings.fogDensity = baselineSurfaceFogDensity;
        RenderSettings.fogColor = baselineFogSurface;

        if (environmentParticles != null)
        {
            environmentParticles.SetState(
                v.enableParticles,
                v.particleColor,
                v.particleRate
            );
        }
    }

    private void InitializeFogBaseline()
    {
        var rm = RegionManager.Instance;
        if (rm == null || rm.regions == null || rm.regions.Length == 0 || rm.regions[0] == null)
            return;

        // Region 1 acts as the locked above-water fog baseline.
        var regionOne = rm.regions[0];
        baselineFogShallow = regionOne.fogShallow;
        baselineFogDeep = regionOne.fogDeep;
        baselineFogSurface = regionOne.fogSurface;
        baselineSurfaceFogDensity = regionOne.fogDensity;
    }

    private static Color ScaleAlpha(Color color, float multiplier)
    {
        color.a = Mathf.Clamp01(color.a * multiplier);
        return color;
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
    // Snapshot keeps all visual values together so we can lerp from one region to another.
    public Color shallowColor;
    public Color deepColor;
    public Color foamColor;
    public float regionIndex;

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

    public bool enableParticles;
    public Color particleColor;
    public float particleRate;

    public RegionVisualSnapshot(RegionDefinition r)
    {
        // Copy values now instead of reading the region object during the whole transition.
        shallowColor = r.shallowColor;
        deepColor = r.deepColor;
        foamColor = r.foamColor;
        regionIndex = r.regionIndex;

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
        // Interpolate every colour/number, but switch booleans halfway through.
        return new RegionVisualSnapshot
        {
            shallowColor = Color.Lerp(a.shallowColor, b.shallowColor, t),
            deepColor = Color.Lerp(a.deepColor, b.deepColor, t),
            foamColor = Color.Lerp(a.foamColor, b.foamColor, t),
            regionIndex = Mathf.Lerp(a.regionIndex, b.regionIndex, t),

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

            enableParticles = t >= 0.5f ? b.enableParticles : a.enableParticles,
            particleColor = Color.Lerp(a.particleColor, b.particleColor, t),
            particleRate = Mathf.Lerp(a.particleRate, b.particleRate, t)
        };
    }
}
