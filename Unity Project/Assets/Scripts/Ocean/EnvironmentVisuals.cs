/* smoothly blends ocean visuals (water color, fog, tint, particles, etc.) between regions as whale migrates */
using UnityEngine;

public class EnvironmentVisuals : MonoBehaviour
{
    [Header("References")]
    public OceanWavesStylised ocean;
    public UnderwaterDepth underwaterDepth;
    public UnderwaterEffect underwaterEffect;
    public EnvironmentParticles environmentParticles;

    [Header("Transition")]
    public float transitionDuration = 3f;
    public float blendStartDistance = 120f;
    [SerializeField] Transform playerTransform;

    // instance materials
    private Material oceanMat;
    private Material volumeMat;

    private RegionDefinition currentRegion;
    private RegionDefinition targetRegion;

    private RegionVisualSnapshot currentVisuals;
    private RegionVisualSnapshot targetVisuals;

    // 0 = still at current, 1 = fully arrived at target
    private float transitionT = 1f;

    [Header("Locked Fog Baseline")]
    [SerializeField] private Color baselineFogShallow = new Color(0.22f, 0.42f, 0.56f, 0.34117648f);
    [SerializeField] private Color baselineFogDeep = new Color(0.01f, 0.02f, 0.04f, 1f);
    [SerializeField] private Color baselineFogSurface = new Color(0.70f, 0.70f, 0.72f, 1f);
    [SerializeField] private float baselineSurfaceFogDensity = 0.0073f;
    [SerializeField] private float baselineUnderwaterShallowFogDensity = 0.012f;
    [SerializeField] private float baselineUnderwaterDeepFogDensity = 0.022f;
    [SerializeField] private float baselineUnderwaterFarClip = 420f;

    [Header("Late-Region Underwater Fog")]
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
    [Range(0f, 1f)] [SerializeField] private float oceanSurfaceOpacity = 0.78f;
    [SerializeField] private float waterColumnObscureDistance = 65f;
    [Range(0f, 1f)] [SerializeField] private float waterColumnObscureStrength = 0.85f;
    [Range(0f, 1f)] [SerializeField] private float waterColumnObscureAlpha = 0.85f;

    // tracks which upcoming region a lookahead blend started for
    private int m_lookaheadRegionIndex = -1;

    // cached shader property IDs\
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

    void Awake()
    {
        // get ocean's instance material
        if (ocean != null)
        {
            var mr = ocean.GetComponent<MeshRenderer>();
            if (mr != null)
                oceanMat = mr.material;
        }
    }

    void Start()
    {
        // use exponential fog
        RenderSettings.fog     = true;
        RenderSettings.fogMode = FogMode.Exponential;
        InitializeFogBaseline();

        // the underwater volume object created at runtime, so get when Start() has run
        TryGrabVolumeMaterial();

        // auto-find the player if nobody wired it in the inspector
        if (playerTransform == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTransform = p.transform;
        }

        // listen for region changes
        RegionManager.OnRegionChanged += OnRegionChanged;

        // if region exists, snap to visuals immediately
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
        // check if the whale is approaching the next region boundary
        float posT = GetLookaheadT();

        if (posT >= 0f)
        {
            transitionT = Mathf.Max(transitionT, posT);
        }
        else if (transitionT < 1f)
        {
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

        // ease transition and apply in-between visuals
        float eased = Mathf.SmoothStep(0f, 1f, transitionT);
        ApplyVisuals(RegionVisualSnapshot.Lerp(currentVisuals, targetVisuals, eased));
    }

    // find out how close the player is to the next region boundary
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

        // how far the player is from the boundary
        float boundaryZ = (rm.CurrentIndex + 1) * rm.regionLength;
        float dist      = boundaryZ - playerTransform.position.z;

        // not in the blend zone yet or already past it
        if (dist <= 0f || dist > blendStartDistance)
        {
            if (m_lookaheadRegionIndex == nextIdx)
                m_lookaheadRegionIndex = -1;
            return -1f;
        }

        // first time entering this blend zone -> snapshot current state and set up the target
        var nextRegion = rm.regions[nextIdx];
        if (m_lookaheadRegionIndex != nextIdx)
        {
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

        // clean up instance material
        if (oceanMat != null)
            Destroy(oceanMat);
    }

    private void OnRegionChanged(RegionDefinition newRegion)
    {
        if (newRegion == null) return;

        m_lookaheadRegionIndex = -1;

        // if lookahead already started blending to this region, let it keep going
        if (targetRegion == newRegion && transitionT < 1f)
            return;

        // snapshot wherever player is and start new blend
        currentVisuals = RegionVisualSnapshot.Lerp(currentVisuals, targetVisuals, transitionT);
        targetRegion   = newRegion;
        targetVisuals  = new RegionVisualSnapshot(newRegion);
        transitionT    = 0f;
    }


    // pushes all interpolated visual values to their targets
    private void ApplyVisuals(RegionVisualSnapshot v)
    {
        // ocean surface material
        if (oceanMat != null)
        {
            oceanMat.SetColor(ShallowColorId, v.shallowColor);
            oceanMat.SetColor(DeepColorId, v.deepColor);
            oceanMat.SetColor(FoamColorId, v.foamColor);
            oceanMat.SetFloat(SurfaceOpacityId, oceanSurfaceOpacity);
            oceanMat.SetColor(UnderwaterObscureColorId, baselineFogShallow);
            oceanMat.SetFloat(UnderwaterObscureDistanceId, waterColumnObscureDistance);
            oceanMat.SetFloat(UnderwaterObscureStrengthId, waterColumnObscureStrength);
            oceanMat.SetFloat(UnderwaterObscureAlphaId, waterColumnObscureAlpha);
        }

        // underwater fog
        if (underwaterDepth != null)
        {
            // figure out how much to reduce fog based on region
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

            // region 5 has extra-clear water
            float regionFiveT = Mathf.Clamp01(Mathf.InverseLerp(4f, 5f, v.regionIndex));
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

            // apply global density multiplier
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

        // underwater tint overlay
        if (underwaterEffect != null)
        {
            underwaterEffect.shallowTint = ScaleAlpha(v.tintShallow, underwaterTintAlphaMultiplier);
            underwaterEffect.deepTint = ScaleAlpha(v.tintDeep, underwaterTintAlphaMultiplier);
        }

        TryGrabVolumeMaterial();

        // underwater volume cube shader
        if (volumeMat != null)
        {
            volumeMat.SetColor(ShallowColorId, ScaleAlpha(v.volumeShallow, underwaterVolumeAlphaMultiplier));
            volumeMat.SetColor(DeepColorId, ScaleAlpha(v.volumeDeep, underwaterVolumeAlphaMultiplier));
            volumeMat.SetFloat(CausticStrengthId, v.causticStrength);
            volumeMat.SetFloat(ShaftStrengthId, v.shaftStrength);
        }

        // surface fog stays pinned to region 1 baseline
        RenderSettings.fogDensity = baselineSurfaceFogDensity;
        RenderSettings.fogColor = baselineFogSurface;

        // update floating debris particles
        if (environmentParticles != null)
        {
            environmentParticles.SetState(
                v.enableParticles,
                v.particleColor,
                v.particleRate
            );
        }
    }

    // get region 1's fog values as baseline everything else blends from
    private void InitializeFogBaseline()
    {
        var rm = RegionManager.Instance;
        if (rm == null || rm.regions == null || rm.regions.Length == 0 || rm.regions[0] == null)
            return;

        var regionOne = rm.regions[0];
        baselineFogShallow = regionOne.fogShallow;
        baselineFogDeep = regionOne.fogDeep;
        baselineFogSurface = regionOne.fogSurface;
        baselineSurfaceFogDensity = regionOne.fogDensity;
    }

    // scale just the alpha channel of a color
    private static Color ScaleAlpha(Color color, float multiplier)
    {
        color.a = Mathf.Clamp01(color.a * multiplier);
        return color;
    }

    // get underwater volume material
    void TryGrabVolumeMaterial()
    {
        if (volumeMat != null) return;

        var go = GameObject.Find("_UnderwaterVolume");
        if (go != null)
        {
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
                volumeMat = mr.material;
        }
    }
}

// snapshot of all visual properties for a region
public struct RegionVisualSnapshot
{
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

    // pull all the values out of region definition
    public RegionVisualSnapshot(RegionDefinition r)
    {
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

    // blend between two snapshots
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
