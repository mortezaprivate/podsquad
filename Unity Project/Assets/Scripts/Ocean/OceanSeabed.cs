using UnityEngine;

// Generates the sloped seabed mesh that gets deeper across the migration route.
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class OceanSeabed : MonoBehaviour
{
    [Header("Depth")]
    [Tooltip("Seabed Y at the start of Region 1")]
    public float depthStart = -40f;

    [Tooltip("Seabed Y at the end of the last region")]
    public float depthEnd = -220f;

    [Header("Mesh Resolution")]
    public int lengthSegments = 60;
    public int widthSegments  = 10;

    [Header("Geometry Variation")]
    [Tooltip("Adds deterministic low-poly shelves, ridges, trenches, and roughness to the generated seabed.")]
    public bool useGeometryVariation = true;

    [Tooltip("Generates separate triangle vertices so the seabed renders with a faceted low-poly surface.")]
    public bool flatShaded = true;

    [Tooltip("Deterministic offset for the procedural noise fields.")]
    public int variationSeed = 731;

    [Tooltip("Broad rolling rise/fall across the ocean floor.")]
    public float broadVariationAmplitude = 16f;

    [Tooltip("Raised mid-ocean ridge height.")]
    public float ridgeAmplitude = 18f;

    [Tooltip("Narrow trench depth running along the migration route.")]
    public float trenchAmplitude = 26f;

    [Tooltip("Small faceted roughness for low-poly natural breakup.")]
    public float roughnessAmplitude = 7f;

    [Tooltip("How quickly roughness changes in world units. Lower values make larger facets.")]
    public float roughnessScale = 0.018f;

    [Header("Material")]
    public Material seabedMaterial;

    [Header("Override (leave 0 to read from RegionManager)")]
    public float overrideHalfWidth    = 0f;
    public float overrideTotalLength  = 0f;

    void OnEnable()  => Build();
    void OnValidate()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.delayCall += () => { if (this) Build(); };
#endif
    }

    public void Build()
    {
        // Use manual overrides if set; otherwise match RegionManager's route dimensions.
        float hw        = overrideHalfWidth   > 0f ? overrideHalfWidth   : GetHalfWidth();
        float totalLen  = overrideTotalLength > 0f ? overrideTotalLength  : GetTotalLength();

        var mf   = GetComponent<MeshFilter>();
        var mesh = mf.sharedMesh;
        if (mesh == null || !mesh.name.StartsWith("OceanSeabed"))
        {
            mesh = new Mesh { name = "OceanSeabed" };
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        }
        else mesh.Clear();

        int cols = widthSegments  + 1;
        int rows = lengthSegments + 1;
        var verts = new Vector3[cols * rows];
        var uvs   = new Vector2[cols * rows];

        for (int z = 0; z < rows; z++)
        for (int x = 0; x < cols; x++)
        {
            // Convert grid coordinates into world-sized local positions.
            float fz = (float)z / lengthSegments;
            float fx = (float)x / widthSegments;

            float worldX = fx * hw * 2f - hw;
            float worldZ = fz * totalLen;
            float depth = CalculateDepth(worldX, worldZ, hw, totalLen);

            verts[z * cols + x] = new Vector3(worldX, depth, worldZ);
            uvs  [z * cols + x] = new Vector2(fx * (hw / 10f), fz * (totalLen / 40f));
        }

        var tris = new int[widthSegments * lengthSegments * 6];
        int t = 0;
        for (int z = 0; z < lengthSegments; z++)
        for (int x = 0; x < widthSegments; x++)
        {
            int i = z * cols + x;
            tris[t++] = i;         tris[t++] = i + cols;     tris[t++] = i + 1;
            tris[t++] = i + 1;     tris[t++] = i + cols;     tris[t++] = i + cols + 1;
        }

        if (flatShaded)
        {
            // Duplicate vertices per triangle so normals stay faceted and low-poly.
            ApplyFlatShading(ref verts, ref uvs, ref tris);
        }

        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        mf.sharedMesh = mesh;

        var mr = GetComponent<MeshRenderer>();
        if (seabedMaterial != null) mr.sharedMaterial = seabedMaterial;
    }

    // Returns the seabed Y at the given world-Z position.
    public float SampleDepth(float worldZ)
    {
        float totalLen = overrideTotalLength > 0f ? overrideTotalLength : GetTotalLength();
        return CalculateDepth(0f, worldZ, GetHalfWidth(), totalLen);
    }
    public float SampleDepth(float worldX, float worldZ)
    {
        float totalLen = overrideTotalLength > 0f ? overrideTotalLength : GetTotalLength();
        return CalculateDepth(worldX, worldZ, GetHalfWidth(), totalLen);
    }

    float CalculateDepth(float worldX, float worldZ, float halfWidth, float totalLength)
    {
        float fz = totalLength > 0f ? Mathf.Clamp01(worldZ / totalLength) : 0f;

        // Depth increases non-linearly (steeper towards the end).
        float depth = Mathf.Lerp(depthStart, depthEnd, fz * fz);
        if (!useGeometryVariation) return depth;

        float nx = halfWidth > 0f ? worldX / halfWidth : 0f;
        float seedX = variationSeed * 17.31f;
        float seedZ = variationSeed * 9.73f;

        // Australia/Antarctica shelf zones remain a little shallower near the ends.
        float australiaShelf = 1f - SmoothStep(0.02f, 0.18f, fz);
        float antarcticShelf = SmoothStep(0.84f, 0.98f, fz);
        depth += australiaShelf * 14f;
        depth += antarcticShelf * 22f;

        // Mid-ocean ridge and a slightly off-centre migration trench.
        float ridge = Ridge01(fz, 0.48f, 0.16f) * (1f - Mathf.Clamp01(Mathf.Abs(nx) * 0.65f));
        float trenchCenter = Mathf.Lerp(-0.22f, 0.18f, fz);
        float trench = Ridge01(nx, trenchCenter, 0.18f) * Ridge01(fz, 0.64f, 0.34f);

        depth += ridge * ridgeAmplitude;
        depth -= trench * trenchAmplitude;

        float broad = FractalNoise(worldX * roughnessScale * 0.28f + seedX, worldZ * roughnessScale * 0.28f + seedZ, 3);
        float rough = FractalNoise(worldX * roughnessScale + seedX * 0.37f, worldZ * roughnessScale + seedZ * 0.37f, 2);

        // Broad noise changes the overall terrain; rough noise adds smaller low-poly breakup.
        depth += (broad - 0.5f) * broadVariationAmplitude;
        depth += (rough - 0.5f) * roughnessAmplitude;

        return depth;
    }

    static float Ridge01(float value, float center, float halfWidth)
    {
        if (halfWidth <= 0f) return 0f;
        float d = Mathf.Abs(value - center) / halfWidth;
        return Mathf.Clamp01(1f - d * d);
    }

    static float SmoothStep(float edge0, float edge1, float value)
    {
        float t = Mathf.Clamp01((value - edge0) / Mathf.Max(0.0001f, edge1 - edge0));
        return t * t * (3f - 2f * t);
    }

    static float FractalNoise(float x, float y, int octaves)
    {
        // Layer a few Perlin noise samples together for natural-looking variation.
        float value = 0f;
        float amplitude = 0.5f;
        float frequency = 1f;
        float normalizer = 0f;

        for (int i = 0; i < octaves; i++)
        {
            value += Mathf.PerlinNoise(x * frequency, y * frequency) * amplitude;
            normalizer += amplitude;
            amplitude *= 0.5f;
            frequency *= 2.03f;
        }

        return normalizer > 0f ? value / normalizer : 0.5f;
    }

    static void ApplyFlatShading(ref Vector3[] verts, ref Vector2[] uvs, ref int[] tris)
    {
        // Give every triangle its own vertices, so Unity calculates hard edges.
        var flatVerts = new Vector3[tris.Length];
        var flatUvs = new Vector2[tris.Length];
        var flatTris = new int[tris.Length];

        for (int i = 0; i < tris.Length; i++)
        {
            int sourceIndex = tris[i];
            flatVerts[i] = verts[sourceIndex];
            flatUvs[i] = uvs[sourceIndex];
            flatTris[i] = i;
        }

        verts = flatVerts;
        uvs = flatUvs;
        tris = flatTris;
    }

    float GetHalfWidth()
    {
        var mgr = FindObjectOfType<RegionManager>();
        return mgr != null ? mgr.regionHalfWidth : 100f;
    }

    float GetTotalLength()
    {
        var mgr = FindObjectOfType<RegionManager>();
        return mgr != null ? mgr.regionLength * 5f : 1592f;
    }
}
