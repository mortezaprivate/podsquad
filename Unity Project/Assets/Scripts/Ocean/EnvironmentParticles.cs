using UnityEngine;

// Creates small floating underwater debris particles around a target, usually the whale.
public class EnvironmentParticles : MonoBehaviour
{
    [Header("Follow Target")]
    [Tooltip("The transform the particle spawn zone will follow (assign the whale).")]
    public Transform followTarget;

    [Header("Particle Appearance")]
    [Tooltip("Radius of the sphere in which particles spawn (world units).")]
    public float spawnRadius = 18f;

    [Tooltip("Scale of each individual particle fleck.")]
    public float particleSize = 0.06f;

    [Header("Particle Motion")]
    [Tooltip("Base drift speed (very slow for suspended sediment feel).")]
    public float driftSpeed = 0.12f;

    [Tooltip("Amplitude of the sinusoidal Y oscillation.")]
    public float oscillationAmplitude = 0.08f;

    [Tooltip("Frequency of the Y oscillation.")]
    public float oscillationFrequency = 0.4f;

    [Header("Waterline")]
    [Tooltip("World-space Y value of the ocean surface. Particles are kept below this line.")]
    public float waterlineY = 0f;

    [Tooltip("Minimum distance below the waterline where particles may appear.")]
    public float minDepthBelowWaterline = 0.25f;

    // ── Private ────────────────────────────────────────────────────────────────

    ParticleSystem  ps;
    ParticleSystem.MainModule     main;
    ParticleSystem.EmissionModule emission;
    ParticleSystem.ShapeModule    shape;
    ParticleSystem.ColorOverLifetimeModule colorOverLifetime;
    ParticleSystem.VelocityOverLifetimeModule velocity;
    ParticleSystem.NoiseModule noise;

    float appliedSpawnRadius = -1f;
    float appliedParticleSize = -1f;
    float appliedDriftSpeed = -1f;
    float appliedOscillationAmplitude = -1f;
    float appliedOscillationFrequency = -1f;
    ParticleSystem.Particle[] particleBuffer;

    // ── Lifecycle ──────────────────────────────────────────────────────────────

    void Awake()
    {
        // Build the particle system in code so no prefab setup is required.
        BuildParticleSystem();
    }

    void Update()
    {
        // Keep the spawn sphere centred on the target.
        if (followTarget != null && ps != null)
        {
            // Moving the GameObject itself is simplest.
            transform.position = followTarget.position;
        }

        ApplySerializedSettings();
    }

    void LateUpdate()
    {
        // Run after Update so any moved particles are corrected before rendering.
        KeepParticlesBelowWaterline();
    }

    // ── Public API ─────────────────────────────────────────────────────────────

    // Called by EnvironmentVisuals to turn particles on/off and update colour/rate.
    public void SetState(bool enabled, Color color, float rate)
    {
        if (ps == null) return;

        var em = ps.emission;
        em.rateOverTime = Mathf.Max(0f, rate);

        var m = ps.main;
        m.startColor = color;

        // Play only when needed, otherwise stop emitting but let existing particles fade.
        if (enabled && !ps.isEmitting)
            ps.Play();
        else if (!enabled && rate <= 0f)
            ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    // ── Internal setup ─────────────────────────────────────────────────────────

    void BuildParticleSystem()
    {
        // Create the ParticleSystem component on this GameObject.
        ps = gameObject.GetComponent<ParticleSystem>();
        if (ps == null)
            ps = gameObject.AddComponent<ParticleSystem>();

        // Stop if playing to avoid Unity warnings while changing duration/settings.
        if (ps.isPlaying)
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        // ---- Main module ----
        main              = ps.main;
        main.loop         = true;
        main.playOnAwake  = false;
        main.duration     = 10f;
        main.maxParticles = 500;
        particleBuffer    = new ParticleSystem.Particle[main.maxParticles];

        // Lifetime: long enough to drift slowly through the volume.
        main.startLifetime    = new ParticleSystem.MinMaxCurve(8f, 14f);
        main.startSpeed       = new ParticleSystem.MinMaxCurve(0f, driftSpeed);
        main.startSize        = new ParticleSystem.MinMaxCurve(particleSize * 0.6f, particleSize * 1.4f);
        main.startColor       = new Color(0.60f, 0.55f, 0.30f, 0.40f);   // dirty yellow
        main.simulationSpace  = ParticleSystemSimulationSpace.World;       // stays in world as whale moves
        main.gravityModifier  = new ParticleSystem.MinMaxCurve(-0.004f, 0.004f);   // near-neutral buoyancy

        // ---- Emission module ----
        emission              = ps.emission;
        emission.rateOverTime = 0f;   // off by default; EnvironmentVisuals will drive this

        // ---- Shape module — sphere around the whale ----
        shape                 = ps.shape;
        shape.enabled         = true;
        shape.shapeType       = ParticleSystemShapeType.Sphere;
        shape.radius          = spawnRadius;
        shape.radiusThickness = 1f;   // spawn throughout volume, not just on surface

        // ---- Velocity over lifetime — gentle random drift + buoyancy ----
        velocity              = ps.velocityOverLifetime;
        velocity.enabled      = true;
        velocity.space        = ParticleSystemSimulationSpace.World;

        // ---- Noise — actual suspended-particle oscillation ----
        noise                 = ps.noise;
        noise.enabled         = true;
        noise.quality         = ParticleSystemNoiseQuality.Medium;
        noise.damping         = true;

        // ---- Color over lifetime — fade in then out for natural look ----
        colorOverLifetime         = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        var gradient              = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[] {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 1f)
            },
            new GradientAlphaKey[] {
                new GradientAlphaKey(0f,    0f),    // fade in
                new GradientAlphaKey(1f,    0.15f),
                new GradientAlphaKey(1f,    0.85f),
                new GradientAlphaKey(0f,    1f)     // fade out
            }
        );
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

        // ---- Renderer: flat unlit quads for the low-poly look ----
        var renderer         = GetComponent<ParticleSystemRenderer>();
        renderer.renderMode  = ParticleSystemRenderMode.Billboard;

        // Use the built-in Particles/Standard Unlit shader (no lighting = flat colour).
        // Falls back to Default-Particle if the shader can't be found.
        Shader particleShader = Shader.Find("Particles/Standard Unlit");
        if (particleShader == null)
            particleShader = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
        if (particleShader == null)
            particleShader = Shader.Find("Sprites/Default");

        var mat = new Material(particleShader != null ? particleShader : renderer.material.shader);
        mat.name = "_EnvironmentParticlesMat";

        // Make it semi-transparent.
        if (mat.HasProperty("_Mode"))
        {
            mat.SetFloat("_Mode", 2f);   // Fade mode for Standard shader
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.renderQueue = 3000;
        }

        renderer.material = mat;
        renderer.sortingOrder = 1;

        ApplySerializedSettings(true);
    }

    void ApplySerializedSettings(bool force = false)
    {
        if (ps == null) return;

        // Sanitize Inspector values so negative sizes/speeds do not break particles.
        float safeSpawnRadius = Mathf.Max(0.1f, spawnRadius);
        float safeParticleSize = Mathf.Max(0.001f, particleSize);
        float safeDriftSpeed = Mathf.Max(0f, driftSpeed);
        float safeOscillationAmplitude = Mathf.Max(0f, oscillationAmplitude);
        float safeOscillationFrequency = Mathf.Max(0.01f, oscillationFrequency);

        if (!force
            && Mathf.Approximately(appliedSpawnRadius, safeSpawnRadius)
            && Mathf.Approximately(appliedParticleSize, safeParticleSize)
            && Mathf.Approximately(appliedDriftSpeed, safeDriftSpeed)
            && Mathf.Approximately(appliedOscillationAmplitude, safeOscillationAmplitude)
            && Mathf.Approximately(appliedOscillationFrequency, safeOscillationFrequency))
        {
            // Nothing changed, so avoid reapplying module settings every frame.
            return;
        }

        shape.radius = safeSpawnRadius;
        main.startSpeed = new ParticleSystem.MinMaxCurve(0f, safeDriftSpeed);
        main.startSize = new ParticleSystem.MinMaxCurve(safeParticleSize * 0.6f, safeParticleSize * 1.4f);

        velocity.x = new ParticleSystem.MinMaxCurve(-safeDriftSpeed * 0.5f, safeDriftSpeed * 0.5f);
        velocity.z = new ParticleSystem.MinMaxCurve(-safeDriftSpeed * 0.5f, safeDriftSpeed * 0.5f);
        velocity.y = new ParticleSystem.MinMaxCurve(-safeOscillationAmplitude * 0.35f, safeOscillationAmplitude * 0.35f);

        noise.strength = new ParticleSystem.MinMaxCurve(safeOscillationAmplitude);
        noise.frequency = safeOscillationFrequency;
        noise.scrollSpeed = new ParticleSystem.MinMaxCurve(safeDriftSpeed);

        appliedSpawnRadius = safeSpawnRadius;
        appliedParticleSize = safeParticleSize;
        appliedDriftSpeed = safeDriftSpeed;
        appliedOscillationAmplitude = safeOscillationAmplitude;
        appliedOscillationFrequency = safeOscillationFrequency;
    }

    void KeepParticlesBelowWaterline()
    {
        if (ps == null || particleBuffer == null) return;

        int count = ps.GetParticles(particleBuffer);
        if (count == 0) return;

        float maxY = waterlineY - Mathf.Max(0.01f, minDepthBelowWaterline);
        bool changed = false;

        for (int i = 0; i < count; i++)
        {
            Vector3 position = particleBuffer[i].position;
            if (position.y <= maxY) continue;

            // Mirror particles back under the limit instead of deleting them suddenly.
            float distanceAboveLimit = position.y - maxY;
            position.y = maxY - distanceAboveLimit;
            particleBuffer[i].position = position;
            changed = true;
        }

        if (changed)
            ps.SetParticles(particleBuffer, count);
    }
}
