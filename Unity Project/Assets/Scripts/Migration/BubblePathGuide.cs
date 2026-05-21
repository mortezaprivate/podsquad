using System.Collections.Generic;
using UnityEngine;

// Builds a reusable rectangular stream of low-poly bubbles that points the player along the route.
[ExecuteAlways]
public class BubblePathGuide : MonoBehaviour
{
    [Header("Volume")]
    public Vector3 volumeSize = new Vector3(12f, 180f, 28f);
    public Vector3 localDirection = Vector3.back;

    [Header("Bubbles")]
    public Material bubbleMaterial;
    public Material trailMaterial;
    public float bubbleRate = 34f;
    public Vector2 bubbleSpeedRange = new Vector2(18f, 22f);
    public Vector2 bubbleSizeRange = new Vector2(0.18f, 0.52f);
    public Vector2 bubbleLifetimeRange = new Vector2(4.5f, 7f);
    public Color bubbleColor = new Color(1f, 1f, 1f, 0.5f);

    [Header("Motion")]
    public float sidewaysDrift = 0.55f;
    public float verticalDrift = 0.28f;
    public float turbulenceStrength = 0.38f;
    public float turbulenceFrequency = 0.42f;

    [Header("Look")]
    public bool enableTrails = true;
    public float trailLifetime = 0.42f;
    public float trailWidth = 0.045f;
    public Color trailColor = new Color(1f, 1f, 1f, 0.14f);

    [Header("Visibility")]
    public bool fadeWithCameraDistance = true;
    public float fadeStartDistance = 75f;
    public float fadeEndDistance = 155f;
    [Range(0f, 1f)] public float minimumFadeAlpha = 0.18f;

    [Header("Editor")]
    public bool previewInEditMode = true;
    public Color gizmoColor = new Color(0.46f, 0.9f, 1f, 0.28f);

    const string ParticleChildName = "_BubbleStream";

    ParticleSystem bubbleSystem;
    ParticleSystemRenderer bubbleRenderer;
    Mesh bubbleMesh;
    Material runtimeBubbleMaterial;
    Material runtimeTrailMaterial;
    Material instanceBubbleMaterial;
    Material instanceTrailMaterial;

    void OnEnable()
    {
        EnsureSystem();
        ConfigureSystem();
        SetPreviewState();
    }

    void Start()
    {
        EnsureSystem();
        ConfigureSystem();
        SetPreviewState();
    }

    void OnValidate()
    {
        // Clamp inspector values so a typo cannot create a broken particle system.
        volumeSize = new Vector3(
            Mathf.Max(0.1f, volumeSize.x),
            Mathf.Max(0.1f, volumeSize.y),
            Mathf.Max(0.1f, volumeSize.z)
        );

        bubbleRate = Mathf.Max(0f, bubbleRate);
        bubbleSpeedRange = SanitizeRange(bubbleSpeedRange, 0.01f);
        bubbleSizeRange = SanitizeRange(bubbleSizeRange, 0.01f);
        bubbleLifetimeRange = SanitizeRange(bubbleLifetimeRange, 0.05f);
        trailLifetime = Mathf.Max(0.01f, trailLifetime);
        trailWidth = Mathf.Max(0.001f, trailWidth);
        fadeStartDistance = Mathf.Max(0f, fadeStartDistance);
        fadeEndDistance = Mathf.Max(fadeStartDistance + 0.01f, fadeEndDistance);

        EnsureSystem();
        ConfigureSystem();
        SetPreviewState();
    }

    void OnDisable()
    {
        if (!Application.isPlaying && bubbleSystem != null)
            bubbleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    void OnDestroy()
    {
        // Runtime/editor helper assets are created by this script, so this script destroys them too.
        if (runtimeBubbleMaterial != null)
            DestroyImmediate(runtimeBubbleMaterial);
        if (runtimeTrailMaterial != null)
            DestroyImmediate(runtimeTrailMaterial);
        if (instanceBubbleMaterial != null)
            DestroyImmediate(instanceBubbleMaterial);
        if (instanceTrailMaterial != null)
            DestroyImmediate(instanceTrailMaterial);
        if (bubbleMesh != null)
            DestroyImmediate(bubbleMesh);
    }

    void Update()
    {
        ApplyDistanceFade();
    }

    void EnsureSystem()
    {
        if (bubbleSystem != null && bubbleRenderer != null)
            return;

        // Reuse the child if it already exists, otherwise create it for this guide.
        Transform child = transform.Find(ParticleChildName);
        if (child == null)
        {
            var go = new GameObject(ParticleChildName);
            go.transform.SetParent(transform, false);
            child = go.transform;
        }

        bubbleSystem = child.GetComponent<ParticleSystem>();
        if (bubbleSystem == null)
            bubbleSystem = child.gameObject.AddComponent<ParticleSystem>();

        bubbleRenderer = child.GetComponent<ParticleSystemRenderer>();
        if (bubbleRenderer == null)
            bubbleRenderer = child.gameObject.AddComponent<ParticleSystemRenderer>();

        if (bubbleMesh == null)
            bubbleMesh = CreateLowPolyBubbleMesh();
    }

    void ConfigureSystem()
    {
        if (bubbleSystem == null || bubbleRenderer == null)
            return;

        // If the inspector direction is zero, use forward so particles still move.
        Vector3 direction = localDirection.sqrMagnitude > 0.0001f
            ? localDirection.normalized
            : Vector3.forward;

        var main = bubbleSystem.main;
        main.playOnAwake = true;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.startLifetime = new ParticleSystem.MinMaxCurve(bubbleLifetimeRange.x, bubbleLifetimeRange.y);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(bubbleSizeRange.x, bubbleSizeRange.y);
        main.startRotation3D = true;
        main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = bubbleColor;
        main.maxParticles = Mathf.Max(128, Mathf.CeilToInt(bubbleRate * bubbleLifetimeRange.y * 1.4f));
        main.gravityModifier = 0f;

        var emission = bubbleSystem.emission;
        emission.enabled = true;
        emission.rateOverTime = bubbleRate;

        var shape = bubbleSystem.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = volumeSize;
        // Start particles at one end of the box so they flow across the whole volume.
        shape.position = -direction * ProjectedHalfExtent(direction);
        shape.randomDirectionAmount = 0.06f;

        var velocity = bubbleSystem.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.x = DirectionCurve(direction.x, bubbleSpeedRange, -sidewaysDrift, sidewaysDrift);
        velocity.y = DirectionCurve(direction.y, bubbleSpeedRange, -verticalDrift, verticalDrift);
        velocity.z = DirectionCurve(direction.z, bubbleSpeedRange, -sidewaysDrift, sidewaysDrift);

        var noise = bubbleSystem.noise;
        noise.enabled = turbulenceStrength > 0f;
        noise.strength = turbulenceStrength;
        noise.frequency = turbulenceFrequency;
        noise.scrollSpeed = 0.22f;
        noise.damping = true;

        var size = bubbleSystem.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(
            1f,
            new AnimationCurve(
                new Keyframe(0f, 0.35f),
                new Keyframe(0.18f, 1f),
                new Keyframe(0.78f, 0.9f),
                new Keyframe(1f, 0.12f)
            )
        );

        var color = bubbleSystem.colorOverLifetime;
        color.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.92f, 0.98f, 1f), 0f),
                new GradientColorKey(Color.white, 0.55f),
                new GradientColorKey(new Color(0.94f, 0.99f, 1f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(bubbleColor.a, 0.18f),
                new GradientAlphaKey(bubbleColor.a * 0.75f, 0.72f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        color.color = gradient;

        var rotation = bubbleSystem.rotationOverLifetime;
        rotation.enabled = true;
        rotation.separateAxes = true;
        rotation.x = new ParticleSystem.MinMaxCurve(0.55f);
        rotation.y = new ParticleSystem.MinMaxCurve(0.38f);
        rotation.z = new ParticleSystem.MinMaxCurve(0.25f);

        var trails = bubbleSystem.trails;
        trails.enabled = enableTrails;
        trails.mode = ParticleSystemTrailMode.PerParticle;
        trails.lifetime = trailLifetime;
        trails.ratio = 0.55f;
        trails.widthOverTrail = new ParticleSystem.MinMaxCurve(
            trailWidth,
            new AnimationCurve(
                new Keyframe(0f, 0.15f),
                new Keyframe(0.22f, 1f),
                new Keyframe(1f, 0f)
            )
        );
        trails.colorOverTrail = BuildTrailGradient();

        bubbleRenderer.renderMode = ParticleSystemRenderMode.Mesh;
        bubbleRenderer.mesh = bubbleMesh;
        bubbleRenderer.material = GetBubbleRenderMaterial();
        bubbleRenderer.trailMaterial = GetTrailRenderMaterial();
        bubbleRenderer.normalDirection = 0f;
        bubbleRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        bubbleRenderer.receiveShadows = false;
        bubbleRenderer.minParticleSize = 0.01f;
        bubbleRenderer.maxParticleSize = 1.2f;
        bubbleRenderer.sortMode = ParticleSystemSortMode.Distance;
        ApplyDistanceFade();
    }

    void SetPreviewState()
    {
        if (bubbleSystem == null)
            return;

        // In the editor we can preview the stream without pressing Play, if that toggle is on.
        bool shouldPlay = Application.isPlaying || previewInEditMode;
        if (shouldPlay && !bubbleSystem.isPlaying)
            bubbleSystem.Play();
        else if (!shouldPlay && bubbleSystem.isPlaying)
            bubbleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    float ProjectedHalfExtent(Vector3 direction)
    {
        // Work out how far the box reaches in the chosen movement direction.
        direction = new Vector3(Mathf.Abs(direction.x), Mathf.Abs(direction.y), Mathf.Abs(direction.z));
        return Vector3.Dot(volumeSize * 0.5f, direction);
    }

    static ParticleSystem.MinMaxCurve DirectionCurve(
        float directionComponent,
        Vector2 speedRange,
        float driftMin,
        float driftMax
    )
    {
        return new ParticleSystem.MinMaxCurve(
            directionComponent * speedRange.x + driftMin,
            directionComponent * speedRange.y + driftMax
        );
    }

    Gradient BuildTrailGradient()
    {
        // Trails fade in and out so they read as soft motion streaks, not solid lines.
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(trailColor, 0f),
                new GradientColorKey(new Color(0.86f, 1f, 1f), 0.55f),
                new GradientColorKey(trailColor, 1f)
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(trailColor.a, 0.22f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        return gradient;
    }

    Material GetRuntimeBubbleMaterial()
    {
        if (runtimeBubbleMaterial == null)
            runtimeBubbleMaterial = CreateTransparentMaterial("Runtime_BubblePath_Bubble", bubbleColor);

        return runtimeBubbleMaterial;
    }

    Material GetRuntimeTrailMaterial()
    {
        if (runtimeTrailMaterial == null)
            runtimeTrailMaterial = CreateTransparentMaterial("Runtime_BubblePath_Trail", trailColor);

        return runtimeTrailMaterial;
    }

    Material GetBubbleRenderMaterial()
    {
        Material source = bubbleMaterial != null ? bubbleMaterial : GetRuntimeBubbleMaterial();
        if (!Application.isPlaying)
        {
            ConfigureTransparentMaterial(source);
            return source;
        }

        // In play mode each guide gets its own material instance so fading one path does not fade all paths.
        if (instanceBubbleMaterial == null || instanceBubbleMaterial.shader != source.shader)
        {
            if (instanceBubbleMaterial != null)
                Destroy(instanceBubbleMaterial);

            instanceBubbleMaterial = new Material(source)
            {
                name = source.name + "_Instance"
            };
        }

        ConfigureTransparentMaterial(instanceBubbleMaterial);
        return instanceBubbleMaterial;
    }

    Material GetTrailRenderMaterial()
    {
        Material source = trailMaterial != null ? trailMaterial : GetRuntimeTrailMaterial();
        if (!Application.isPlaying)
        {
            ConfigureTransparentMaterial(source);
            return source;
        }

        // Trails also need their own instance, otherwise distance fading would affect every guide.
        if (instanceTrailMaterial == null || instanceTrailMaterial.shader != source.shader)
        {
            if (instanceTrailMaterial != null)
                Destroy(instanceTrailMaterial);

            instanceTrailMaterial = new Material(source)
            {
                name = source.name + "_Instance"
            };
        }

        ConfigureTransparentMaterial(instanceTrailMaterial);
        return instanceTrailMaterial;
    }

    void ApplyDistanceFade()
    {
        if (bubbleSystem == null || bubbleRenderer == null)
            return;

        float alphaMultiplier = 1f;
        if (Application.isPlaying && fadeWithCameraDistance)
        {
            Camera cam = Camera.main;
            if (cam != null)
            {
                // Fade from the nearest point of the box, not just from the object's centre.
                float distance = DistanceFromCameraToVolume(cam.transform.position);
                float t = Mathf.InverseLerp(fadeStartDistance, fadeEndDistance, distance);
                alphaMultiplier = Mathf.Lerp(1f, minimumFadeAlpha, Mathf.SmoothStep(0f, 1f, t));
            }
        }

        ApplyMaterialColor(GetBubbleRenderMaterial(), bubbleColor, alphaMultiplier);
        ApplyMaterialColor(GetTrailRenderMaterial(), trailColor, alphaMultiplier);

        if (Application.isPlaying)
        {
            var emission = bubbleSystem.emission;
            emission.enabled = alphaMultiplier > 0.01f;
        }
    }

    float DistanceFromCameraToVolume(Vector3 cameraPosition)
    {
        // Convert the camera into local space, clamp it to the box, then measure back in world space.
        Vector3 local = transform.InverseTransformPoint(cameraPosition);
        Vector3 half = volumeSize * 0.5f;
        Vector3 closest = new Vector3(
            Mathf.Clamp(local.x, -half.x, half.x),
            Mathf.Clamp(local.y, -half.y, half.y),
            Mathf.Clamp(local.z, -half.z, half.z)
        );

        return Vector3.Distance(cameraPosition, transform.TransformPoint(closest));
    }

    static void ApplyMaterialColor(Material material, Color baseColor, float alphaMultiplier)
    {
        if (material == null)
            return;

        Color faded = baseColor;
        faded.a *= alphaMultiplier;

        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", faded);
        if (material.HasProperty("_Color"))
            material.SetColor("_Color", faded);

        material.color = faded;
    }

    static Material CreateTransparentMaterial(string materialName, Color color)
    {
        // Use transparent render settings so bubble alpha actually works in URP.
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null)
            shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");

        Material material = new Material(shader) { name = materialName };
        material.color = color;
        ConfigureTransparentMaterial(material);
        return material;
    }

    static void ConfigureTransparentMaterial(Material material)
    {
        if (material == null)
            return;

        // These property names cover the common URP transparent shader settings.
        if (material.HasProperty("_Surface"))
            material.SetFloat("_Surface", 1f);
        if (material.HasProperty("_Blend"))
            material.SetFloat("_Blend", 0f);
        if (material.HasProperty("_AlphaClip"))
            material.SetFloat("_AlphaClip", 0f);
        if (material.HasProperty("_SrcBlend"))
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (material.HasProperty("_DstBlend"))
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (material.HasProperty("_SrcBlendAlpha"))
            material.SetInt("_SrcBlendAlpha", (int)UnityEngine.Rendering.BlendMode.One);
        if (material.HasProperty("_DstBlendAlpha"))
            material.SetInt("_DstBlendAlpha", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (material.HasProperty("_ZWrite"))
            material.SetInt("_ZWrite", 0);

        material.SetOverrideTag("RenderType", "Transparent");
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.DisableKeyword("_ALPHATEST_ON");
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
    }

    static Vector2 SanitizeRange(Vector2 range, float minimum)
    {
        range.x = Mathf.Max(minimum, range.x);
        range.y = Mathf.Max(range.x, range.y);
        return range;
    }

    static Mesh CreateLowPolyBubbleMesh()
    {
        // A bubble is a double-sided octagonal ring, cheap to render but still round enough.
        Mesh mesh = new Mesh { name = "LowPolyBubbleParticle" };

        var vertices = new List<Vector3>();
        var triangles = new List<int>();

        AddOctagonalRing(vertices, triangles, Quaternion.identity, 1f, 0.84f);

        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static void AddOctagonalRing(List<Vector3> vertices, List<int> triangles, Quaternion rotation, float outerRadius, float innerRadius)
    {
        int start = vertices.Count;
        const int sides = 8;

        // Add pairs of outer/inner vertices around a circle to make a simple ring.
        for (int i = 0; i < sides; i++)
        {
            float angle = i * Mathf.PI * 2f / sides;
            Vector3 radial = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
            vertices.Add(rotation * (radial * outerRadius));
            vertices.Add(rotation * (radial * innerRadius));
        }

        for (int i = 0; i < sides; i++)
        {
            // Connect each side of the ring to the next side.
            int outerA = start + i * 2;
            int innerA = outerA + 1;
            int outerB = start + ((i + 1) % sides) * 2;
            int innerB = outerB + 1;

            AddDoubleSidedQuad(triangles, outerA, outerB, innerB, innerA);
        }
    }

    static void AddDoubleSidedQuad(List<int> triangles, int a, int b, int c, int d)
    {
        // Add both triangle directions so the ring is visible from either side.
        triangles.Add(a);
        triangles.Add(b);
        triangles.Add(c);
        triangles.Add(a);
        triangles.Add(c);
        triangles.Add(d);

        triangles.Add(c);
        triangles.Add(b);
        triangles.Add(a);
        triangles.Add(d);
        triangles.Add(c);
        triangles.Add(a);
    }


    void OnDrawGizmos()
    {
        // Draw the box and arrow in the Scene view so the path is easy to place by hand.
        Vector3 direction = localDirection.sqrMagnitude > 0.0001f
            ? localDirection.normalized
            : Vector3.forward;

        Matrix4x4 previous = Gizmos.matrix;
        Gizmos.matrix = transform.localToWorldMatrix;

        Gizmos.color = gizmoColor;
        Gizmos.DrawWireCube(Vector3.zero, volumeSize);

        float length = ProjectedHalfExtent(direction);
        Vector3 start = -direction * length;
        Vector3 end = direction * length;
        Gizmos.DrawLine(start, end);

        Vector3 right = Vector3.Cross(direction, Vector3.up);
        if (right.sqrMagnitude < 0.001f)
            right = Vector3.Cross(direction, Vector3.forward);
        right.Normalize();

        Vector3 wing = right * Mathf.Min(volumeSize.x, volumeSize.z) * 0.12f;
        Vector3 back = -direction * Mathf.Min(volumeSize.x, volumeSize.z) * 0.18f;
        Gizmos.DrawLine(end, end + back + wing);
        Gizmos.DrawLine(end, end + back - wing);

        Gizmos.matrix = previous;
    }
}
