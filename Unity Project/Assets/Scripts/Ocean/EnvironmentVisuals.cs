using UnityEngine;

/// <summary>
/// Serializable preset that holds all environment-specific visual parameters.
/// Assign one per EnvironmentQuality value in the Inspector.
/// </summary>
[System.Serializable]
public struct EnvironmentPreset
{
    [Header("Ocean Surface (material properties)")]
    public Color oceanShallowColor;
    public Color oceanDeepColor;
    public Color foamColor;

    [Header("Underwater Fog (UnderwaterDepth)")]
    public Color fogShallow;
    public Color fogDeep;
    public Color fogSurface;

    [Header("Underwater Tint (UnderwaterEffect)")]
    public Color tintShallow;
    public Color tintDeep;

    [Header("Underwater Volume Shader")]
    public Color volumeShallow;
    public Color volumeDeep;
    [Range(0f, 1f)] public float causticStrength;
    [Range(0f, 1f)] public float shaftStrength;

    [Header("Above-Water Atmosphere")]
    public float fogDensity;

    [Header("Particles")]
    public bool  enableParticles;
    public Color particleColor;
    public float particleRate;
}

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

    // ── Presets ───────────────────────────────────────────────────────────────

    [Header("Environment Presets")]
    [Tooltip("Visual settings for EnvironmentQuality.ProtectedWaters.")]
    public EnvironmentPreset protectedWaters = new EnvironmentPreset
    {
        oceanShallowColor = new Color(0.40f, 0.70f, 0.85f, 0.50f),
        oceanDeepColor    = new Color(0.10f, 0.30f, 0.60f, 0.70f),
        foamColor         = new Color(1.00f, 1.00f, 1.00f, 1.00f),

        fogShallow  = new Color(0.22f, 0.42f, 0.56f, 1f),
        fogDeep     = new Color(0.01f, 0.02f, 0.04f, 1f),
        fogSurface  = new Color(0.70f, 0.70f, 0.72f, 1f),

        tintShallow = new Color(0.04f, 0.22f, 0.32f, 0.18f),
        tintDeep    = new Color(0.00f, 0.04f, 0.10f, 0.80f),

        volumeShallow   = new Color(0.05f, 0.40f, 0.50f, 0.25f),
        volumeDeep      = new Color(0.00f, 0.06f, 0.18f, 0.90f),
        causticStrength = 0.20f,
        shaftStrength   = 0.10f,

        fogDensity = 0.025f,

        enableParticles = false,
        particleColor   = new Color(0.60f, 0.55f, 0.30f, 0.40f),
        particleRate    = 0f
    };

    [Tooltip("Visual settings for EnvironmentQuality.WarmingWaters.")]
    public EnvironmentPreset warmingWaters = new EnvironmentPreset
    {
        oceanShallowColor = new Color(0.35f, 0.50f, 0.30f, 0.60f),
        oceanDeepColor    = new Color(0.08f, 0.18f, 0.12f, 0.80f),
        foamColor         = new Color(0.70f, 0.65f, 0.50f, 0.80f),

        fogShallow  = new Color(0.28f, 0.38f, 0.22f, 1f),
        fogDeep     = new Color(0.04f, 0.06f, 0.02f, 1f),
        fogSurface  = new Color(0.55f, 0.55f, 0.45f, 1f),

        tintShallow = new Color(0.15f, 0.22f, 0.10f, 0.30f),
        tintDeep    = new Color(0.06f, 0.10f, 0.04f, 0.85f),

        volumeShallow   = new Color(0.15f, 0.25f, 0.12f, 0.35f),
        volumeDeep      = new Color(0.04f, 0.08f, 0.03f, 0.95f),
        causticStrength = 0.04f,
        shaftStrength   = 0.02f,

        fogDensity = 0.07f,

        enableParticles = true,
        particleColor   = new Color(0.60f, 0.55f, 0.30f, 0.40f),
        particleRate    = 30f
    };

    // ── Transition ────────────────────────────────────────────────────────────

    [Header("Transition")]
    [Tooltip("Seconds for a full quality-to-quality visual crossfade.")]
    public float transitionDuration = 3f;

    // ── Private state ─────────────────────────────────────────────────────────

    Material oceanMat;      // instance material on the ocean mesh renderer
    Material volumeMat;     // instance material on the underwater volume cube

    EnvironmentPreset currentPreset;
    EnvironmentPreset targetPreset;
    float             transitionT = 1f;  // 1 = fully arrived at target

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
        // Snapshot the current quality without firing a transition.
        EnvironmentQuality startQuality = EnvironmentState.Instance != null
            ? EnvironmentState.Instance.quality
            : EnvironmentQuality.ProtectedWaters;

        currentPreset = GetPreset(startQuality);
        targetPreset  = currentPreset;
        transitionT   = 1f;

        // Switch to Exponential fog so fogDensity actually has a visible effect.
        // Unity's default Linear mode uses start/end distances and ignores density.
        RenderSettings.fog     = true;
        RenderSettings.fogMode = FogMode.Exponential;

        ApplyImmediate(currentPreset);

        // Try to grab the volume material now that UnderwaterEffect.Start() has run.
        TryGrabVolumeMaterial();

        // Subscribe to future quality changes.
        if (EnvironmentState.Instance != null)
            EnvironmentState.Instance.OnQualityChanged += OnQualityChanged;
    }

    void OnDestroy()
    {
        if (EnvironmentState.Instance != null)
            EnvironmentState.Instance.OnQualityChanged -= OnQualityChanged;

        // Destroy instance materials we created.
        if (oceanMat  != null) Destroy(oceanMat);
    }

    // ── Event handler ──────────────────────────────────────────────────────────

    void OnQualityChanged(EnvironmentQuality newQuality)
    {
        // If we're mid-transition, start from wherever we currently are.
        currentPreset = LerpPreset(currentPreset, targetPreset, transitionT);
        targetPreset  = GetPreset(newQuality);
        transitionT   = 0f;
    }

    // ── Update ─────────────────────────────────────────────────────────────────

    void Update()
    {
        if (transitionT >= 1f) return;

        transitionT = Mathf.Clamp01(transitionT + Time.deltaTime / Mathf.Max(0.001f, transitionDuration));
        EnvironmentPreset lerped = LerpPreset(currentPreset, targetPreset, transitionT);
        ApplyPreset(lerped);

        if (transitionT >= 1f)
            currentPreset = targetPreset;   // snap cleanly at the end
    }

    // ── Helpers ────────────────────────────────────────────────────────────────

    EnvironmentPreset GetPreset(EnvironmentQuality quality) => quality switch
    {
        EnvironmentQuality.WarmingWaters => warmingWaters,
        _                                => protectedWaters
    };

    static EnvironmentPreset LerpPreset(EnvironmentPreset a, EnvironmentPreset b, float t)
    {
        return new EnvironmentPreset
        {
            oceanShallowColor = Color.Lerp(a.oceanShallowColor, b.oceanShallowColor, t),
            oceanDeepColor    = Color.Lerp(a.oceanDeepColor,    b.oceanDeepColor,    t),
            foamColor         = Color.Lerp(a.foamColor,         b.foamColor,         t),

            fogShallow  = Color.Lerp(a.fogShallow,  b.fogShallow,  t),
            fogDeep     = Color.Lerp(a.fogDeep,     b.fogDeep,     t),
            fogSurface  = Color.Lerp(a.fogSurface,  b.fogSurface,  t),

            tintShallow = Color.Lerp(a.tintShallow, b.tintShallow, t),
            tintDeep    = Color.Lerp(a.tintDeep,    b.tintDeep,    t),

            volumeShallow   = Color.Lerp(a.volumeShallow,   b.volumeShallow,   t),
            volumeDeep      = Color.Lerp(a.volumeDeep,      b.volumeDeep,      t),
            causticStrength = Mathf.Lerp(a.causticStrength, b.causticStrength, t),
            shaftStrength   = Mathf.Lerp(a.shaftStrength,   b.shaftStrength,   t),

            fogDensity = Mathf.Lerp(a.fogDensity, b.fogDensity, t),

            // Discrete fields: switch at midpoint so particles don't pop on/off
            enableParticles = t >= 0.5f ? b.enableParticles : a.enableParticles,
            particleColor   = Color.Lerp(a.particleColor, b.particleColor, t),
            particleRate    = Mathf.Lerp(a.particleRate,  b.particleRate,  t)
        };
    }

    /// <summary>Apply a preset immediately with no lerp (used on startup).</summary>
    void ApplyImmediate(EnvironmentPreset p)
    {
        transitionT = 1f;
        ApplyPreset(p);
    }

    void ApplyPreset(EnvironmentPreset p)
    {
        // -- Ocean surface material --
        if (oceanMat != null)
        {
            oceanMat.SetColor(ShallowColorId, p.oceanShallowColor);
            oceanMat.SetColor(DeepColorId,    p.oceanDeepColor);
            oceanMat.SetColor(FoamColorId,    p.foamColor);
        }

        // -- UnderwaterDepth fog colours (accessed via reflected fields) --
        if (underwaterDepth != null)
        {
            SetUnderwaterDepthColors(p.fogShallow, p.fogDeep, p.fogSurface);
        }

        // -- UnderwaterEffect tint colours --
        if (underwaterEffect != null)
        {
            underwaterEffect.shallowTint = p.tintShallow;
            underwaterEffect.deepTint    = p.tintDeep;
        }

        // -- UnderwaterVolume shader (grab lazily) --
        TryGrabVolumeMaterial();
        if (volumeMat != null)
        {
            volumeMat.SetColor(ShallowColorId,    p.volumeShallow);
            volumeMat.SetColor(DeepColorId,       p.volumeDeep);
            volumeMat.SetFloat(CausticStrengthId, p.causticStrength);
            volumeMat.SetFloat(ShaftStrengthId,   p.shaftStrength);
        }

        // -- Above-water fog density & colour --
        // Density drives the thickness; colour tints the horizon haze.
        RenderSettings.fogDensity = p.fogDensity;
        RenderSettings.fogColor   = p.fogSurface;

        // -- Particles --
        if (environmentParticles != null)
            environmentParticles.SetState(p.enableParticles, p.particleColor, p.particleRate);
    }

    // ── UnderwaterDepth colour bridge ──────────────────────────────────────────

    // UnderwaterDepth keeps its colours as serialized private fields.
    // We expose a clean bridge via a small reflection-free approach:
    // we rely on the public-field version we established when we read the
    // existing script. If the fields were private we would need reflection;
    // since they're [SerializeField] private, we use a property bridge below.
    // The simplest zero-coupling approach: just set RenderSettings.fogColor
    // directly as UnderwaterDepth already reads from it, and push the
    // target colours into the component via the accessor methods below.

    void SetUnderwaterDepthColors(Color shallow, Color deep, Color surface)
    {
        // UnderwaterDepth reads shallowFogColor / deepFogColor from its own
        // serialized fields every Update(). We hook into that by updating the
        // public-accessor wrapper on the component.
        //
        // Because the fields in UnderwaterDepth.cs are [SerializeField] private,
        // we expose them through a lightweight bridge: add a SetColors() method
        // to UnderwaterDepth (see the modification note in the plan), OR we
        // use a companion approach: we push the values via the UnderwaterDepth
        // public-bridge defined there. We call the method we add:
        underwaterDepth.SetFogColors(shallow, deep, surface);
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
