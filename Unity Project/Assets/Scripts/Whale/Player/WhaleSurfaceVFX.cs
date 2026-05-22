using UnityEngine;

// Creates splash, mist, and wake particles for the player whale as it reaches the ocean surface.
[RequireComponent(typeof(WhaleMovement))]
public class WhaleSurfaceVFX : MonoBehaviour
{
    [Header("Surface")]
    [SerializeField] float waterLevel = 0f;
    [SerializeField] float surfaceBand = 1.2f;
    [SerializeField] float minSplashUpwardSpeed = 0.7f;

    [Header("Splash")]
    [SerializeField] int splashParticleCount = 42;
    [SerializeField] int splashMistParticleCount = 26;
    [SerializeField] float splashCooldown = 0.6f;
    [SerializeField] Vector3 splashOffset = new Vector3(0f, 0f, -1.2f);

    [Header("Wake")]
    [SerializeField] float minWakeSpeed = 0.25f;
    [SerializeField] float wakeBehindDistance = 1.8f;
    [SerializeField] float wakeLifetime = 2.4f;
    [SerializeField] float wakeFoamRadius = 1.6f;
    [SerializeField] Vector2 wakeFoamSizeRange = new Vector2(0.08f, 0.24f);
    [SerializeField] float wakeFoamRate = 24f;
    [SerializeField] float wakeTrailRate = 18f;
    [SerializeField] Vector2 wakeTrailSizeRange = new Vector2(0.18f, 0.48f);

    WhaleMovement movement;
    ParticleSystem splashParticles;
    ParticleSystem splashMistParticles;
    ParticleSystem wakeFoamParticles;
    ParticleSystem wakeTrailParticles;
    Material splashMaterial;
    Material mistMaterial;
    Material wakeMaterial;
    Material wakeTrailMaterial;

    Vector3 lastPosition;
    float lastY;
    float nextSplashTime;

    void Awake()
    {
        // Keep a reference to movement so wake emission can follow the whale's speed.
        movement = GetComponent<WhaleMovement>();
        lastPosition = transform.position;
        lastY = transform.position.y;

        BuildSplashParticles();
        BuildWakeVFX();
    }

    void Update()
    {
        Vector3 position = transform.position;
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        float verticalVelocity = (position.y - lastY) / dt;
        // A splash should happen when the whale comes up through the surface, not while already above it.
        bool wasUnderSurface = lastY < waterLevel - 0.15f;
        bool crossedSurface = wasUnderSurface && position.y >= waterLevel - surfaceBand;

        if (crossedSurface && verticalVelocity >= minSplashUpwardSpeed && Time.time >= nextSplashTime)
        {
            EmitSplash(position);
            nextSplashTime = Time.time + splashCooldown;
        }

        UpdateWake(position);

        lastPosition = position;
        lastY = position.y;
    }

    void OnDestroy()
    {
        // These materials are created at runtime, so we clean them up ourselves.
        if (splashMaterial != null)
            Destroy(splashMaterial);

        if (wakeMaterial != null)
            Destroy(wakeMaterial);

        if (mistMaterial != null)
            Destroy(mistMaterial);

        if (wakeTrailMaterial != null)
            Destroy(wakeTrailMaterial);
    }

    void BuildSplashParticles()
    {
        // Build the main water droplets as a child object so the scene does not need a prefab.
        var go = new GameObject("SurfaceSplashVFX");
        go.transform.SetParent(transform, false);

        splashParticles = go.AddComponent<ParticleSystem>();
        splashParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = splashParticles.main;
        main.playOnAwake = false;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.15f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.4f, 6.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.22f);
        main.gravityModifier = 0.85f;
        main.maxParticles = 180;

        var emission = splashParticles.emission;
        emission.enabled = false;

        var shape = splashParticles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 24f;
        shape.radius = 0.9f;
        shape.radiusThickness = 0.45f;
        shape.rotation = Vector3.zero;

        var velocity = splashParticles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.9f, 0.9f);
        velocity.y = new ParticleSystem.MinMaxCurve(0.8f, 2.4f);
        velocity.z = new ParticleSystem.MinMaxCurve(-0.7f, 0.9f);

        var size = splashParticles.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(
            1f,
            new AnimationCurve(
                new Keyframe(0f, 0.45f),
                new Keyframe(0.18f, 1.05f),
                new Keyframe(1f, 0.12f)
            )
        );

        var color = splashParticles.colorOverLifetime;
        color.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.8f, 0.95f, 1f), 0f),
                new GradientColorKey(new Color(1f, 1f, 1f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0.9f, 0f),
                new GradientAlphaKey(0.45f, 0.38f),
                new GradientAlphaKey(0f, 1f)
            });
        color.color = gradient;

        splashMaterial = CreateTransparentMaterial("_WhaleSplashMaterial", new Color(0.85f, 0.95f, 1f, 0.78f));
        var renderer = splashParticles.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.material = splashMaterial;

        BuildSplashMistParticles();
    }

    void BuildSplashMistParticles()
    {
        // Mist is softer and slower than droplets, so it gets its own particle system.
        var go = new GameObject("SurfaceMistVFX");
        go.transform.SetParent(transform, false);

        splashMistParticles = go.AddComponent<ParticleSystem>();
        splashMistParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = splashMistParticles.main;
        main.playOnAwake = false;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.45f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.9f, 2.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.72f);
        main.gravityModifier = 0.15f;
        main.maxParticles = 96;

        var emission = splashMistParticles.emission;
        emission.enabled = false;

        var shape = splashMistParticles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 42f;
        shape.radius = 1.1f;
        shape.radiusThickness = 0.7f;

        var velocity = splashMistParticles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.45f, 0.45f);
        velocity.y = new ParticleSystem.MinMaxCurve(0.45f, 1.15f);
        velocity.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);

        var color = splashMistParticles.colorOverLifetime;
        color.enabled = true;
        Gradient mistGradient = new Gradient();
        mistGradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.72f, 0.92f, 1f), 0f),
                new GradientColorKey(Color.white, 1f)
            },
            new[]
            {
                new GradientAlphaKey(0.38f, 0f),
                new GradientAlphaKey(0.18f, 0.5f),
                new GradientAlphaKey(0f, 1f)
            });
        color.color = mistGradient;

        mistMaterial = CreateTransparentMaterial("_WhaleMistMaterial", new Color(0.82f, 0.95f, 1f, 0.34f));
        var renderer = splashMistParticles.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.material = mistMaterial;
    }

    void BuildWakeVFX()
    {
        // The wake has two layers: small foam circles and longer stretched streaks.
        wakeMaterial = CreateTransparentMaterial("_WhaleWakeMaterial", new Color(0.76f, 0.95f, 1f, 0.34f));
        wakeTrailMaterial = CreateTransparentMaterial("_WhaleWakeTrailMaterial", new Color(0.68f, 0.9f, 1f, 0.26f));
        BuildWakeFoamParticles();
        BuildWakeTrailParticles();
    }

    void BuildWakeFoamParticles()
    {
        // Foam is the small round bubbles/patches that sit on the water behind the whale.
        var go = new GameObject("WakeFoamVFX");
        go.transform.SetParent(transform, false);

        wakeFoamParticles = go.AddComponent<ParticleSystem>();
        wakeFoamParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = wakeFoamParticles.main;
        main.playOnAwake = false;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(wakeLifetime * 0.4f, wakeLifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.55f);
        main.startSize = new ParticleSystem.MinMaxCurve(wakeFoamSizeRange.x, wakeFoamSizeRange.y);
        main.gravityModifier = 0f;
        main.maxParticles = 180;

        var emission = wakeFoamParticles.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;

        var shape = wakeFoamParticles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = wakeFoamRadius;
        shape.radiusThickness = 1f;

        var velocity = wakeFoamParticles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.32f, 0.32f);
        velocity.y = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.z = new ParticleSystem.MinMaxCurve(-0.24f, 0.24f);

        var size = wakeFoamParticles.sizeOverLifetime;
        size.enabled = true;
        // Grow quickly, then shrink away so each foam particle feels like a dissipating bubble.
        size.size = new ParticleSystem.MinMaxCurve(
            1f,
            new AnimationCurve(
                new Keyframe(0f, 0.7f),
                new Keyframe(0.35f, 1.15f),
                new Keyframe(1f, 0.2f)
            )
        );

        var color = wakeFoamParticles.colorOverLifetime;
        color.enabled = true;
        // Fade alpha over lifetime so the wake does not pop out suddenly.
        Gradient foamGradient = new Gradient();
        foamGradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.78f, 0.94f, 1f), 0f),
                new GradientColorKey(Color.white, 1f)
            },
            new[]
            {
                new GradientAlphaKey(0.24f, 0f),
                new GradientAlphaKey(0.14f, 0.48f),
                new GradientAlphaKey(0f, 1f)
            });
        color.color = foamGradient;

        var renderer = wakeFoamParticles.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.material = wakeMaterial;
    }

    void BuildWakeTrailParticles()
    {
        // Trail particles are longer streaks that sell the forward motion of the whale.
        var go = new GameObject("WakeTrailVFX");
        go.transform.SetParent(transform, false);

        wakeTrailParticles = go.AddComponent<ParticleSystem>();
        wakeTrailParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = wakeTrailParticles.main;
        main.playOnAwake = false;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(wakeLifetime * 0.6f, wakeLifetime * 1.25f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.9f);
        main.startSize = new ParticleSystem.MinMaxCurve(wakeTrailSizeRange.x, wakeTrailSizeRange.y);
        main.gravityModifier = 0f;
        main.maxParticles = 160;

        var emission = wakeTrailParticles.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;

        var shape = wakeTrailParticles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        // Spawn the trail in a thin box so it looks like a flat streak on the water.
        shape.scale = new Vector3(wakeFoamRadius * 1.35f, 0.03f, 0.35f);

        var velocity = wakeTrailParticles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
        velocity.y = new ParticleSystem.MinMaxCurve(0f, 0.03f);
        velocity.z = new ParticleSystem.MinMaxCurve(-0.9f, -0.25f);

        var color = wakeTrailParticles.colorOverLifetime;
        color.enabled = true;
        Gradient trailGradient = new Gradient();
        trailGradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.58f, 0.86f, 1f), 0f),
                new GradientColorKey(Color.white, 0.45f),
                new GradientColorKey(new Color(0.72f, 0.94f, 1f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.22f, 0.18f),
                new GradientAlphaKey(0.09f, 0.58f),
                new GradientAlphaKey(0f, 1f)
            });
        color.color = trailGradient;

        var renderer = wakeTrailParticles.GetComponent<ParticleSystemRenderer>();
        // Stretch mode elongates particles in their travel direction.
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.lengthScale = 2.5f;
        renderer.velocityScale = 0.35f;
        renderer.material = wakeTrailMaterial;
    }

    void EmitSplash(Vector3 whalePosition)
    {
        if (splashParticles == null)
            return;

        // Clamp the VFX to water level so the splash starts on the surface, not inside the whale.
        Vector3 surfacePosition = GetSurfaceVFXPosition(whalePosition, 0.05f);
        splashParticles.transform.position = surfacePosition + transform.TransformDirection(splashOffset);
        splashParticles.transform.rotation = Quaternion.LookRotation(Vector3.up, -transform.forward);
        splashParticles.Emit(splashParticleCount);

        if (splashMistParticles != null)
        {
            // Mist starts closer to the whale and uses fewer particles than the main splash.
            splashMistParticles.transform.position = surfacePosition + transform.TransformDirection(splashOffset * 0.55f);
            splashMistParticles.transform.rotation = Quaternion.LookRotation(Vector3.up, -transform.forward);
            splashMistParticles.Emit(splashMistParticleCount);
        }
    }

    void UpdateWake(Vector3 whalePosition)
    {
        if (wakeFoamParticles == null)
            return;

        Vector3 horizontalDelta = whalePosition - lastPosition;
        horizontalDelta.y = 0f;

        bool nearSurface = Mathf.Abs(whalePosition.y - waterLevel) <= surfaceBand;
        bool moving = movement != null
            ? movement.currentSpeed > minWakeSpeed
            : horizontalDelta.sqrMagnitude > minWakeSpeed * minWakeSpeed * Time.deltaTime * Time.deltaTime;

        // Wake only makes sense when the whale is both moving and near the surface.
        bool emitWake = nearSurface && moving;
        Vector3 surfacePosition = GetSurfaceVFXPosition(whalePosition, 0.035f);
        Vector3 basePosition = surfacePosition - transform.forward * wakeBehindDistance;
        UpdateWakeFoam(emitWake, basePosition);
        UpdateWakeTrail(emitWake, basePosition);
    }

    void UpdateWakeFoam(bool emitWake, Vector3 basePosition)
    {
        if (wakeFoamParticles == null)
            return;

        // Keep foam a little behind the whale so it feels like a wake.
        wakeFoamParticles.transform.position = basePosition - transform.forward * 0.6f;

        var emission = wakeFoamParticles.emission;
        // Turning rate to zero is how we pause new particles without deleting old ones instantly.
        emission.rateOverTime = emitWake ? wakeFoamRate : 0f;

        if (emitWake && !wakeFoamParticles.isPlaying)
            wakeFoamParticles.Play();
        else if (!emitWake && wakeFoamParticles.isPlaying)
            wakeFoamParticles.Stop(false, ParticleSystemStopBehavior.StopEmitting);
    }

    void UpdateWakeTrail(bool emitWake, Vector3 basePosition)
    {
        if (wakeTrailParticles == null)
            return;

        // Trail sits further back than foam and faces the whale's forward direction.
        wakeTrailParticles.transform.position = basePosition - transform.forward * 1.35f;
        wakeTrailParticles.transform.rotation = Quaternion.LookRotation(transform.forward, Vector3.up);

        var emission = wakeTrailParticles.emission;
        emission.rateOverTime = emitWake ? wakeTrailRate : 0f;

        if (emitWake && !wakeTrailParticles.isPlaying)
            wakeTrailParticles.Play();
        else if (!emitWake && wakeTrailParticles.isPlaying)
            wakeTrailParticles.Stop(false, ParticleSystemStopBehavior.StopEmitting);
    }

    Vector3 GetSurfaceVFXPosition(Vector3 whalePosition, float yOffset)
    {
        // Use whale X/Z but force Y to water level, so VFX stays glued to the surface.
        return new Vector3(whalePosition.x, waterLevel + yOffset, whalePosition.z);
    }

    Material CreateTransparentMaterial(string materialName, Color color)
    {
        // Try URP particle shaders first, then fall back so the effect still renders in simpler projects.
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null)
            shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");

        Material mat = new Material(shader) { name = materialName, color = color };
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = 3000;
        return mat;
    }
}
