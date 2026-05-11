using UnityEngine;

/// <summary>
/// Creates a procedural low-poly particle system at runtime that spawns floating
/// murk/debris flecks around a target transform (typically the whale).
///
/// No prefab, texture, or additional setup required.
/// Call SetState() from EnvironmentVisuals to enable/disable and tune the effect.
/// </summary>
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

    // ── Private ────────────────────────────────────────────────────────────────

    ParticleSystem  ps;
    ParticleSystem.MainModule     main;
    ParticleSystem.EmissionModule emission;
    ParticleSystem.ShapeModule    shape;
    ParticleSystem.ColorOverLifetimeModule colorOverLifetime;
    ParticleSystem.VelocityOverLifetimeModule velocity;

    // ── Lifecycle ──────────────────────────────────────────────────────────────

    void Awake()
    {
        BuildParticleSystem();
    }

    void Update()
    {
        // Keep the spawn sphere centred on the target.
        if (followTarget != null && ps != null)
        {
            var s = ps.shape;
            // Moving the GameObject itself is simplest.
            transform.position = followTarget.position;
        }
    }

    // ── Public API ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Called by EnvironmentVisuals every frame/transition to update particle state.
    /// </summary>
    public void SetState(bool enabled, Color color, float rate)
    {
        if (ps == null) return;

        var em = ps.emission;
        em.rateOverTime = Mathf.Max(0f, rate);

        var m = ps.main;
        m.startColor = color;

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

        // Stop if playing to avoid duration warning
        if (ps.isPlaying)
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        // ---- Main module ----
        main              = ps.main;
        main.loop         = true;
        main.playOnAwake  = false;
        main.duration     = 10f;
        main.maxParticles = 500;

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

        // ---- Velocity over lifetime — gentle random drift + Y oscillation ----
        velocity              = ps.velocityOverLifetime;
        velocity.enabled      = true;
        velocity.space        = ParticleSystemSimulationSpace.World;

        // Random sideways drift
        velocity.x = new ParticleSystem.MinMaxCurve(-driftSpeed * 0.5f, driftSpeed * 0.5f);
        velocity.z = new ParticleSystem.MinMaxCurve(-driftSpeed * 0.5f, driftSpeed * 0.5f);

        // Y oscillation via a sine curve on the curve module (approximated with random)
        velocity.y = new ParticleSystem.MinMaxCurve(-oscillationAmplitude, oscillationAmplitude);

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
    }
}
