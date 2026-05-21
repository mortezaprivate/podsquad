using System.Collections;
using UnityEngine;

// Changes sun, sky, and ambient lighting as the player moves through migration regions.
public class RegionTimeOfDay : MonoBehaviour
{
    [Header("References")]
    [SerializeField] Light sun;
    [SerializeField] Material skyboxMaterial;

    [Header("Transition")]
    [SerializeField] float transitionDuration = 2.5f;
    [SerializeField] float sunYaw = 150f;

    [Header("Sun")]
    [SerializeField] AnimationCurve sunPitch = new AnimationCurve(
        new Keyframe(0f, 8f),
        new Keyframe(0.35f, 52f),
        new Keyframe(0.72f, 15f),
        new Keyframe(1f, -2f)
    );
    [SerializeField] AnimationCurve sunIntensity = new AnimationCurve(
        new Keyframe(0f, 0.95f),
        new Keyframe(0.35f, 1.15f),
        new Keyframe(0.72f, 0.55f),
        new Keyframe(1f, 0.3f)
    );
    [SerializeField] Color sunSunrise = new Color(1.0f, 0.58f, 0.30f);
    [SerializeField] Color sunDay = new Color(1.0f, 0.95f, 0.78f);
    [SerializeField] Color sunDusk = new Color(1.0f, 0.45f, 0.30f);
    [SerializeField] Color sunNight = new Color(0.85f, 0.25f, 0.15f);

    [Header("Sky and Ambient")]
    [SerializeField] Color skySunrise = new Color(0.92f, 0.56f, 0.34f);
    [SerializeField] Color skyDay = new Color(0.78f, 0.9f, 1.0f);
    [SerializeField] Color skyDusk = new Color(0.52f, 0.36f, 0.72f);
    [SerializeField] Color skyNight = new Color(0.18f, 0.25f, 0.42f);

    [SerializeField] Color ambientSunrise = new Color(0.46f, 0.36f, 0.34f);
    [SerializeField] Color ambientDay = new Color(0.62f, 0.72f, 0.82f);
    [SerializeField] Color ambientDusk = new Color(0.26f, 0.28f, 0.46f);
    [SerializeField] Color ambientNight = new Color(0.18f, 0.08f, 0.12f);
    [SerializeField] AnimationCurve skyExposure = new AnimationCurve(
        new Keyframe(0f, 0.95f),
        new Keyframe(0.35f, 1.08f),
        new Keyframe(0.72f, 0.62f),
        new Keyframe(1f, 0.48f)
    );
    [SerializeField] AnimationCurve ambientIntensity = new AnimationCurve(
        new Keyframe(0f, 0.9f),
        new Keyframe(0.35f, 1.0f),
        new Keyframe(0.72f, 0.52f),
        new Keyframe(1f, 0.4f)
    );
    [SerializeField] AnimationCurve reflectionIntensity = new AnimationCurve(
        new Keyframe(0f, 0.9f),
        new Keyframe(0.35f, 1.0f),
        new Keyframe(0.72f, 0.5f),
        new Keyframe(1f, 0.35f)
    );
    [SerializeField] float minimumSkyboxExposure = 0.42f;

    Coroutine transitionRoutine;
    TimeState currentState;
    int lastTargetRegionIndex = -1;

    static readonly int SkyTintId = Shader.PropertyToID("_Tint");
    static readonly int SkyExposureId = Shader.PropertyToID("_Exposure");
    static readonly int SkyRotationId = Shader.PropertyToID("_Rotation");

    void Awake()
    {
        AutoWire();
    }

    void OnEnable()
    {
        RegionManager.OnRegionChanged += HandleRegionChanged;
    }

    void OnDisable()
    {
        RegionManager.OnRegionChanged -= HandleRegionChanged;
    }

    void Start()
    {
        if (!Application.isPlaying)
            return;

        AutoWire();

        // Start from the current region so lighting does not pop on the first frame.
        var rm = RegionManager.Instance;
        int index = rm != null ? Mathf.Max(0, rm.CurrentIndex) : 0;
        int count = rm != null && rm.regions != null && rm.regions.Length > 0 ? rm.regions.Length : 5;
        currentState = Evaluate(index, count);
        lastTargetRegionIndex = index;
        Apply(currentState);
    }

    void Update()
    {
        if (!Application.isPlaying)
            return;

        var rm = RegionManager.Instance;
        if (rm == null || rm.CurrentIndex < 0)
            return;

        if (rm.CurrentIndex != lastTargetRegionIndex)
        {
            // Poll as a backup in case the region event was missed.
            BeginTransitionToIndex(rm.CurrentIndex);
        }
    }

    void HandleRegionChanged(RegionDefinition region)
    {
        if (region == null) return;

        int index = Mathf.Max(0, region.regionIndex - 1);
        BeginTransitionToIndex(index);
    }

    void BeginTransitionToIndex(int index)
    {
        var rm = RegionManager.Instance;
        int count = rm != null && rm.regions != null && rm.regions.Length > 0 ? rm.regions.Length : 5;
        TimeState target = Evaluate(index, count);
        lastTargetRegionIndex = index;

        if (transitionRoutine != null)
            StopCoroutine(transitionRoutine);

        if (!Application.isPlaying || !isActiveAndEnabled || transitionDuration <= 0f)
        {
            // In edit mode or instant mode, apply the target directly.
            currentState = target;
            Apply(currentState);
            transitionRoutine = null;
            return;
        }

        transitionRoutine = StartCoroutine(TransitionTo(target));
    }

    IEnumerator TransitionTo(TimeState target)
    {
        TimeState start = currentState;
        float elapsed = 0f;

        // Smoothly blend every lighting value over time.
        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / Mathf.Max(0.001f, transitionDuration)));
            currentState = TimeState.Lerp(start, target, t);
            Apply(currentState);
            yield return null;
        }

        currentState = target;
        Apply(currentState);
        transitionRoutine = null;
    }

    TimeState Evaluate(int regionIndex, int regionCount)
    {
        // Convert region index into 0..1 journey progress.
        float journeyT = regionCount <= 1 ? 0f : Mathf.Clamp01((float)regionIndex / (regionCount - 1));
        return new TimeState
        {
            journeyT = journeyT,
            sunPitch = sunPitch.Evaluate(journeyT),
            sunIntensity = sunIntensity.Evaluate(journeyT),
            sunColor = EvaluatePalette(journeyT, sunSunrise, sunDay, sunDusk, sunNight),
            skyTint = EvaluatePalette(journeyT, skySunrise, skyDay, skyDusk, skyNight),
            skyExposure = Mathf.Max(minimumSkyboxExposure, skyExposure.Evaluate(journeyT)),
            ambientColor = EvaluatePalette(journeyT, ambientSunrise, ambientDay, ambientDusk, ambientNight),
            ambientIntensity = ambientIntensity.Evaluate(journeyT),
            reflectionIntensity = reflectionIntensity.Evaluate(journeyT),
        };
    }

    void Apply(TimeState state)
    {
        if (sun != null)
        {
            // Pitch changes time-of-day; yaw keeps the sun coming from a consistent direction.
            sun.transform.rotation = Quaternion.Euler(state.sunPitch, sunYaw, 0f);
            sun.color = state.sunColor;
            sun.intensity = state.sunIntensity;
        }

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = state.ambientColor * state.ambientIntensity;
        RenderSettings.reflectionIntensity = state.reflectionIntensity;

        Material sky = skyboxMaterial != null ? skyboxMaterial : RenderSettings.skybox;
        if (sky != null)
        {
            // Shader property checks let this work with slightly different skybox shaders.
            if (sky.HasProperty(SkyTintId))
                sky.SetColor(SkyTintId, state.skyTint);
            if (sky.HasProperty(SkyExposureId))
                sky.SetFloat(SkyExposureId, state.skyExposure);
            if (sky.HasProperty(SkyRotationId))
                sky.SetFloat(SkyRotationId, Mathf.Lerp(15f, 210f, state.journeyT));
        }
    }

    void AutoWire()
    {
        if (sun == null)
        {
            // Find the first directional light so the scene can work with minimal setup.
            var lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include);
            foreach (var candidate in lights)
            {
                if (candidate.type == LightType.Directional)
                {
                    sun = candidate;
                    break;
                }
            }
        }

        if (skyboxMaterial == null)
            skyboxMaterial = RenderSettings.skybox;
    }

    static Color EvaluatePalette(float t, Color sunrise, Color day, Color dusk, Color night)
    {
        // Split the journey into sunrise-to-day, day-to-dusk, then dusk-to-night.
        if (t < 0.35f)
            return Color.Lerp(sunrise, day, Mathf.InverseLerp(0f, 0.35f, t));
        if (t < 0.72f)
            return Color.Lerp(day, dusk, Mathf.InverseLerp(0.35f, 0.72f, t));
        return Color.Lerp(dusk, night, Mathf.InverseLerp(0.72f, 1f, t));
    }

    struct TimeState
    {
        public float journeyT;
        public float sunPitch;
        public float sunIntensity;
        public Color sunColor;
        public Color skyTint;
        public float skyExposure;
        public Color ambientColor;
        public float ambientIntensity;
        public float reflectionIntensity;

        public static TimeState Lerp(TimeState a, TimeState b, float t)
        {
            // Blend all lighting values together for the region transition.
            return new TimeState
            {
                journeyT = Mathf.Lerp(a.journeyT, b.journeyT, t),
                sunPitch = Mathf.Lerp(a.sunPitch, b.sunPitch, t),
                sunIntensity = Mathf.Lerp(a.sunIntensity, b.sunIntensity, t),
                sunColor = Color.Lerp(a.sunColor, b.sunColor, t),
                skyTint = Color.Lerp(a.skyTint, b.skyTint, t),
                skyExposure = Mathf.Lerp(a.skyExposure, b.skyExposure, t),
                ambientColor = Color.Lerp(a.ambientColor, b.ambientColor, t),
                ambientIntensity = Mathf.Lerp(a.ambientIntensity, b.ambientIntensity, t),
                reflectionIntensity = Mathf.Lerp(a.reflectionIntensity, b.reflectionIntensity, t),
            };
        }
    }
}
