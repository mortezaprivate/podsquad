using UnityEngine;

// Draws moving cartoon wind wisps above the ocean, based on the current wind direction and speed.
[ExecuteAlways]
public class WindLines : MonoBehaviour
{
    [Header("Source")]
    public WindPanelUI windSource;
    public Transform player;

    [Header("Layout")]
    public float spawnRadiusMin = 10f;
    public float spawnRadiusMax = 55f;
    [Range(30f, 180f)] public float spawnConeAngle = 130f;
    public float heightMin = 1.5f;
    public float heightMax = 7f;
    public float oceanSurfaceY = 0f;

    [Header("Count (scales with wind speed)")]
    [Range(0, 64)] public int baseWispCount = 4;
    public float wispsPerKmh = 0.35f;
    [Range(1, 128)] public int maxWispCount = 40;

    [Header("Shape (cartoon swoosh)")]
    [Range(4, 48)] public int segmentsPerWisp = 16;
    public float wispLengthMin = 18f;
    public float wispLengthMax = 32f;
    public float lineWidth = 0.35f;
    [Range(0.1f, 0.9f)] public float widthPeak = 0.35f;
    public float arcAmount = 0.6f;

    [Header("Motion")]
    public float baseSpeed = 2.5f;
    public float speedPerKmh = 0.08f;
    public float lifetime = 4f;

    [Header("Look")]
    public Color color = new Color(1f, 1f, 1f, 0.6f);

    class Wisp
    {
        public LineRenderer lr;
        public Vector3 origin;
        public float age;
        public float seed;
        public float height;
        public float length;
        public bool active;
    }

    Wisp[] pool;
    Material mat;

    void OnEnable() { Rebuild(); }

    void OnDisable()
    {
        if (pool == null) return;
        // Destroy generated line objects so edit-mode previews do not leave junk in the scene.
        foreach (var w in pool)
            if (w != null && w.lr != null)
                DestroyImmediate(w.lr.gameObject);
        pool = null;
    }

    void Rebuild()
    {
        OnDisable();
        if (mat == null)
        {
            // Sprites/Default gives a simple unlit transparent line material.
            var sh = Shader.Find("Sprites/Default");
            mat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
        }

        var widthCurve = new AnimationCurve(
            // Thin at the ends, wider near the front, like a drawn wind swoosh.
            new Keyframe(0f, 0f, 0f, 4f),
            new Keyframe(Mathf.Clamp(widthPeak, 0.05f, 0.95f), 1f, 0f, 0f),
            new Keyframe(1f, 0f, -1.5f, 0f)
        );

        pool = new Wisp[Mathf.Max(1, maxWispCount)];
        for (int i = 0; i < pool.Length; i++)
        {
            // Pool line renderers instead of creating/destroying them every frame.
            var go = new GameObject($"WindWisp_{i}");
            go.transform.SetParent(transform, false);
            go.hideFlags = HideFlags.DontSave;
            var lr = go.AddComponent<LineRenderer>();
            lr.material = mat;
            lr.useWorldSpace = true;
            lr.numCapVertices = 0;
            lr.numCornerVertices = 0;
            lr.alignment = LineAlignment.View;
            lr.textureMode = LineTextureMode.Stretch;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            lr.widthCurve = widthCurve;
            lr.widthMultiplier = lineWidth;
            pool[i] = new Wisp
            {
                lr = lr,
                age = Random.Range(0f, lifetime),
                seed = Random.value * 1000f,
            };
            ResetWisp(pool[i]);
        }
    }

    void Update()
    {
        if (pool == null || pool.Length != Mathf.Max(1, maxWispCount)) Rebuild();

        var cam = Camera.main;
        bool underwater = cam != null && cam.transform.position.y < oceanSurfaceY;
        if (underwater)
        {
            // Hide wind lines underwater because they are an above-surface visual.
            for (int i = 0; i < pool.Length; i++)
            {
                if (pool[i].active)
                {
                    pool[i].active = false;
                    pool[i].lr.enabled = false;
                }
            }
            return;
        }

        Vector3 flowDir = ResolveFlowDir();
        float windKmh = windSource != null ? windSource.windSpeed : 0f;
        float speed = baseSpeed + windKmh * speedPerKmh;

        // Stronger wind means more visible wisps, capped by the pool size.
        int desired = Mathf.Clamp(baseWispCount + Mathf.RoundToInt(windKmh * wispsPerKmh), 0, pool.Length);

        Vector3 right = Vector3.Cross(Vector3.up, flowDir).normalized;
        Vector3 playerPos = player != null ? player.position : transform.position;

        for (int i = 0; i < pool.Length; i++)
        {
            var w = pool[i];
            bool shouldBeActive = i < desired;
            if (w.active != shouldBeActive)
            {
                // Enable/disable line renderers instead of deleting them.
                w.active = shouldBeActive;
                w.lr.enabled = shouldBeActive;
                if (shouldBeActive) ResetWisp(w);
            }
            if (!shouldBeActive) continue;

            w.age += Time.deltaTime;
            if (w.age >= lifetime) ResetWisp(w);

            float t = w.age / lifetime;
            Vector3 head = w.origin + flowDir * (speed * w.age);

            var lr = w.lr;
            if (lr.positionCount != segmentsPerWisp) lr.positionCount = segmentsPerWisp;
            float arcSign = (w.seed % 2f < 1f) ? 1f : -1f;
            float arcScale = arcAmount * (0.6f + (w.seed * 0.13f) % 0.8f);
            for (int s = 0; s < segmentsPerWisp; s++)
            {
                // Build a curved line behind the moving head point.
                float u = s / (float)(segmentsPerWisp - 1);
                float along = -u * w.length;
                float arc = Mathf.Sin(u * Mathf.PI) * arcScale * arcSign;
                Vector3 p = head + flowDir * along + right * arc;
                p.y = w.height;
                lr.SetPosition(s, p);
            }

            float fade = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
            float dist = Vector2.Distance(new Vector2(head.x, head.z), new Vector2(playerPos.x, playerPos.z));
            float distFade = Mathf.Clamp01(1f - Mathf.InverseLerp(spawnRadiusMax * 0.8f, spawnRadiusMax * 1.5f, dist));
            // Fade in/out over lifetime and fade out if too far from the player.
            var c = color;
            c.a *= fade * distFade;
            lr.startColor = c;
            lr.endColor = new Color(c.r, c.g, c.b, 0f);
            lr.widthMultiplier = lineWidth;
        }
    }

    void ResetWisp(Wisp w)
    {
        Vector3 playerPos = player != null ? player.position : transform.position;
        Vector3 dir = ResolveFlowDir();
        // Spawn upwind so the wisp moves through the area around the player.
        float halfCone = Mathf.Clamp(spawnConeAngle, 30f, 180f);
        float ang = Random.Range(-halfCone, halfCone);
        Vector3 upwind = Quaternion.Euler(0f, ang, 0f) * (-dir);
        float r = Random.Range(spawnRadiusMin, spawnRadiusMax);
        Vector2 jitter = Random.insideUnitCircle * (spawnRadiusMin * 0.5f);
        Vector3 origin = playerPos + upwind * r + new Vector3(jitter.x, 0f, jitter.y);
        w.height = Mathf.Max(oceanSurfaceY, playerPos.y) + Random.Range(heightMin, heightMax);
        origin.y = w.height;
        w.origin = origin;
        w.length = Random.Range(Mathf.Min(wispLengthMin, wispLengthMax), Mathf.Max(wispLengthMin, wispLengthMax));
        w.age = 0f;
        w.seed = Random.value * 1000f;
    }

    Vector3 ResolveFlowDir()
    {
        string d = windSource != null ? windSource.windDirection : "N";
        Vector3 v;
        switch (d)
        {
            case "N":  v = new Vector3( 0f, 0f,  1f); break;
            case "NE": v = new Vector3( 1f, 0f,  1f).normalized; break;
            case "E":  v = new Vector3( 1f, 0f,  0f); break;
            case "SE": v = new Vector3( 1f, 0f, -1f).normalized; break;
            case "S":  v = new Vector3( 0f, 0f, -1f); break;
            case "SW": v = new Vector3(-1f, 0f, -1f).normalized; break;
            case "W":  v = new Vector3(-1f, 0f,  0f); break;
            case "NW": v = new Vector3(-1f, 0f,  1f).normalized; break;
            default:   v = new Vector3( 0f, 0f,  1f); break;
        }
        // Return the direction the wind lines should travel across the screen.
        return -v;
    }
}
