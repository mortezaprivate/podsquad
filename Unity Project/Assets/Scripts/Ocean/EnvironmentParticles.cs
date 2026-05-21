/* spawns floaty debris/murk particles around the whale — built entirely at runtime, no prefab needed */
using UnityEngine;

public class EnvironmentParticles : MonoBehaviour
{
    [Header("Follow Target")]
    public Transform followTarget;

    [Header("Particle Appearance")]
    public float spawnRadius = 18f;
    public float particleSize = 0.06f;

    [Header("Particle Motion")]
    public float driftSpeed = 0.12f;
    public float oscillationAmplitude = 0.08f;
    public float oscillationFrequency = 0.4f;

    [Header("Waterline")]
    public float waterlineY = 0f;
    public float minDepthBelowWaterline = 0.25f;

    ParticleSystem  ps;
    ParticleSystem.MainModule     main;
    ParticleSystem.EmissionModule emission;
    ParticleSystem.ShapeModule    shape;
    ParticleSystem.ColorOverLifetimeModule colorOverLifetime;
    ParticleSystem.VelocityOverLifetimeModule velocity;
    ParticleSystem.NoiseModule noise;

    // keep track of what was last applied
    float appliedSpawnRadius = -1f;
    float appliedParticleSize = -1f;
    float appliedDriftSpeed = -1f;
    float appliedOscillationAmplitude = -1f;
    float appliedOscillationFrequency = -1f;
    ParticleSystem.Particle[] particleBuffer;

    void Awake()
    {
        BuildParticleSystem();
    }

    void Update()
    {
        // stick particle cloud to where whale is
        if (followTarget != null && ps != null)
        {
            transform.position = followTarget.position;
        }

        ApplySerializedSettings();
    }

    void LateUpdate()
    {
        // make sure no particles float above the water surface
        KeepParticlesBelowWaterline();
    }

    // called to turn particles on/off and set look
    public void SetState(bool enabled, Color color, float rate)
    {
        if (ps == null) return;

        // set emission rate and color
        var em = ps.emission;
        em.rateOverTime = Mathf.Max(0f, rate);

        var m = ps.main;
        m.startColor = color;

        // start or stop emitting based on state
        if (enabled && !ps.isEmitting)
            ps.Play();
        else if (!enabled && rate <= 0f)
            ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    void BuildParticleSystem()
    {
        // get or make the particle system component on object
        ps = gameObject.GetComponent<ParticleSystem>();
        if (ps == null)
            ps = gameObject.AddComponent<ParticleSystem>();

        if (ps.isPlaying)
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        // general particle behaviour
        main              = ps.main;
        main.loop         = true;
        main.playOnAwake  = false;
        main.duration     = 10f;
        main.maxParticles = 500;
        particleBuffer    = new ParticleSystem.Particle[main.maxParticles];

        // long lifetime
        main.startLifetime    = new ParticleSystem.MinMaxCurve(8f, 14f);
        main.startSpeed       = new ParticleSystem.MinMaxCurve(0f, driftSpeed);
        main.startSize        = new ParticleSystem.MinMaxCurve(particleSize * 0.6f, particleSize * 1.4f);
        main.startColor       = new Color(0.60f, 0.55f, 0.30f, 0.40f);   // dirty yellow-ish
        main.simulationSpace  = ParticleSystemSimulationSpace.World;       // stay put in the world as the whale moves
        main.gravityModifier  = new ParticleSystem.MinMaxCurve(-0.004f, 0.004f);   // almost neutrally buoyant

        // emission
        emission              = ps.emission;
        emission.rateOverTime = 0f;

        // shape
        shape                 = ps.shape;
        shape.enabled         = true;
        shape.shapeType       = ParticleSystemShapeType.Sphere;
        shape.radius          = spawnRadius;
        shape.radiusThickness = 1f;   // fill the whole volume

        // velocity
        velocity              = ps.velocityOverLifetime;
        velocity.enabled      = true;
        velocity.space        = ParticleSystemSimulationSpace.World;

        // noise
        noise                 = ps.noise;
        noise.enabled         = true;
        noise.quality         = ParticleSystemNoiseQuality.Medium;
        noise.damping         = true;

        // color over lifetime
        colorOverLifetime         = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        var gradient              = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[] {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 1f)
            },
            new GradientAlphaKey[] {
                new GradientAlphaKey(0f,    0f),    
                new GradientAlphaKey(1f,    0.15f),  
                new GradientAlphaKey(1f,    0.85f), 
                new GradientAlphaKey(0f,    1f)     
            }
        );
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

        // renderer
        var renderer         = GetComponent<ParticleSystemRenderer>();
        renderer.renderMode  = ParticleSystemRenderMode.Billboard;

        // shaders
        Shader particleShader = Shader.Find("Particles/Standard Unlit");
        if (particleShader == null)
            particleShader = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
        if (particleShader == null)
            particleShader = Shader.Find("Sprites/Default");

        var mat = new Material(particleShader != null ? particleShader : renderer.material.shader);
        mat.name = "_EnvironmentParticlesMat";

        // set up semi transparent blending
        if (mat.HasProperty("_Mode"))
        {
            mat.SetFloat("_Mode", 2f);   // fade mode
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.renderQueue = 3000;
        }

        renderer.material = mat;
        renderer.sortingOrder = 1;

        // push initial inspector values into particle system
        ApplySerializedSettings(true);
    }
    void ApplySerializedSettings(bool force = false)
    {
        if (ps == null) return;

        // make sure everything is at safe minimums
        float safeSpawnRadius = Mathf.Max(0.1f, spawnRadius);
        float safeParticleSize = Mathf.Max(0.001f, particleSize);
        float safeDriftSpeed = Mathf.Max(0f, driftSpeed);
        float safeOscillationAmplitude = Mathf.Max(0f, oscillationAmplitude);
        float safeOscillationFrequency = Mathf.Max(0.01f, oscillationFrequency);

        // bail if nothing actually changed
        if (!force
            && Mathf.Approximately(appliedSpawnRadius, safeSpawnRadius)
            && Mathf.Approximately(appliedParticleSize, safeParticleSize)
            && Mathf.Approximately(appliedDriftSpeed, safeDriftSpeed)
            && Mathf.Approximately(appliedOscillationAmplitude, safeOscillationAmplitude)
            && Mathf.Approximately(appliedOscillationFrequency, safeOscillationFrequency))
        {
            return;
        }

        // push new values into particle modules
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

    // any particle that drifts above the waterline gets mirrored back below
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

            // reflect it back down by however far it overshot
            float distanceAboveLimit = position.y - maxY;
            position.y = maxY - distanceAboveLimit;
            particleBuffer[i].position = position;
            changed = true;
        }

        if (changed)
            ps.SetParticles(particleBuffer, count);
    }
}
