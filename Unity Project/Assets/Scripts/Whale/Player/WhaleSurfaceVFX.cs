using UnityEngine;

[RequireComponent(typeof(WhaleMovement))]
public class WhaleSurfaceVFX : MonoBehaviour
{
    [Header("Surface")]
    [SerializeField] float waterLevel = 0f;
    [SerializeField] float surfaceBand = 1.2f;
    [SerializeField] float minSplashUpwardSpeed = 0.7f;

    [Header("Splash")]
    [SerializeField] int splashParticleCount = 18;
    [SerializeField] float splashCooldown = 0.6f;
    [SerializeField] Vector3 splashOffset = new Vector3(0f, 0f, -1.2f);

    [Header("Wake")]
    [SerializeField] float minWakeSpeed = 0.25f;
    [SerializeField] float wakeBehindDistance = 1.8f;
    [SerializeField] float wakeLifetime = 1.8f;
    [SerializeField] float wakeFoamRadius = 1.15f;
    [SerializeField] Vector2 wakeFoamSizeRange = new Vector2(0.05f, 0.16f);
    [SerializeField] float wakeFoamRate = 10f;

    WhaleMovement movement;
    ParticleSystem splashParticles;
    ParticleSystem wakeFoamParticles;
    Material splashMaterial;
    Material wakeMaterial;

    Vector3 lastPosition;
    float lastY;
    float nextSplashTime;

    void Awake()
    {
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
        if (splashMaterial != null)
            Destroy(splashMaterial);

        if (wakeMaterial != null)
            Destroy(wakeMaterial);
    }

    void BuildSplashParticles()
    {
        var go = new GameObject("SurfaceSplashVFX");
        go.transform.SetParent(transform, false);

        splashParticles = go.AddComponent<ParticleSystem>();
        splashParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = splashParticles.main;
        main.playOnAwake = false;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 1.0f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.24f);
        main.gravityModifier = 0.35f;
        main.maxParticles = 96;

        var emission = splashParticles.emission;
        emission.enabled = false;

        var shape = splashParticles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 38f;
        shape.radius = 0.65f;
        shape.rotation = new Vector3(-90f, 0f, 0f);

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
                new GradientAlphaKey(0.75f, 0f),
                new GradientAlphaKey(0.35f, 0.45f),
                new GradientAlphaKey(0f, 1f)
            });
        color.color = gradient;

        splashMaterial = CreateTransparentMaterial("_WhaleSplashMaterial", new Color(0.85f, 0.95f, 1f, 0.7f));
        var renderer = splashParticles.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.material = splashMaterial;
    }

    void BuildWakeVFX()
    {
        wakeMaterial = CreateTransparentMaterial("_WhaleWakeMaterial", new Color(0.75f, 0.95f, 1f, 0.22f));
        BuildWakeFoamParticles();
    }

    void BuildWakeFoamParticles()
    {
        var go = new GameObject("WakeFoamVFX");
        go.transform.SetParent(transform, false);

        wakeFoamParticles = go.AddComponent<ParticleSystem>();
        wakeFoamParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = wakeFoamParticles.main;
        main.playOnAwake = false;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(wakeLifetime * 0.4f, wakeLifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.35f);
        main.startSize = new ParticleSystem.MinMaxCurve(wakeFoamSizeRange.x, wakeFoamSizeRange.y);
        main.gravityModifier = 0f;
        main.maxParticles = 80;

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
        velocity.x = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
        velocity.z = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);

        var color = wakeFoamParticles.colorOverLifetime;
        color.enabled = true;
        Gradient foamGradient = new Gradient();
        foamGradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.78f, 0.94f, 1f), 0f),
                new GradientColorKey(Color.white, 1f)
            },
            new[]
            {
                new GradientAlphaKey(0.16f, 0f),
                new GradientAlphaKey(0.08f, 0.5f),
                new GradientAlphaKey(0f, 1f)
            });
        color.color = foamGradient;

        var renderer = wakeFoamParticles.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.material = wakeMaterial;
    }

    void EmitSplash(Vector3 whalePosition)
    {
        if (splashParticles == null)
            return;

        Vector3 surfacePosition = GetSurfaceVFXPosition(whalePosition, 0.05f);
        splashParticles.transform.position = surfacePosition + transform.TransformDirection(splashOffset);
        splashParticles.transform.rotation = Quaternion.LookRotation(Vector3.up, -transform.forward);
        splashParticles.Emit(splashParticleCount);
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

        bool emitWake = nearSurface && moving;
        Vector3 surfacePosition = GetSurfaceVFXPosition(whalePosition, 0.035f);
        Vector3 basePosition = surfacePosition - transform.forward * wakeBehindDistance;
        UpdateWakeFoam(emitWake, basePosition);
    }

    void UpdateWakeFoam(bool emitWake, Vector3 basePosition)
    {
        if (wakeFoamParticles == null)
            return;

        wakeFoamParticles.transform.position = basePosition - transform.forward * 0.6f;

        var emission = wakeFoamParticles.emission;
        emission.rateOverTime = emitWake ? wakeFoamRate : 0f;

        if (emitWake && !wakeFoamParticles.isPlaying)
            wakeFoamParticles.Play();
        else if (!emitWake && wakeFoamParticles.isPlaying)
            wakeFoamParticles.Stop(false, ParticleSystemStopBehavior.StopEmitting);
    }

    Vector3 GetSurfaceVFXPosition(Vector3 whalePosition, float yOffset)
    {
        return new Vector3(whalePosition.x, waterLevel + yOffset, whalePosition.z);
    }

    Material CreateTransparentMaterial(string materialName, Color color)
    {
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
