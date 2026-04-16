using UnityEngine;

[ExecuteInEditMode]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class OceanWavesStylised : MonoBehaviour
{
    [Header("Grid")]
    public int gridSize = 30;
    public float tileSize = 1f;
    public Transform followTarget;

    [Header("Wave Settings")]
    public float waveHeight = 0.4f;
    public float speed = 1f;

    [Header("Stylisation")]
    public bool enableVertexSnapping = true;
    public float snapStep = 0.05f;

    Mesh mesh;
    Vector3[] baseVerts, verts;
    int[] tris;

    void OnEnable() => BuildMesh();
    void OnValidate() => BuildMesh();

    void BuildMesh()
    {
        mesh = new Mesh();
        mesh.name = "Ocean Mesh (Stylised)";
        GetComponent<MeshFilter>().mesh = mesh;

        int triCount = gridSize * gridSize * 2;
        verts     = new Vector3[triCount * 3];
        baseVerts = new Vector3[triCount * 3];
        tris      = new int[triCount * 3];

        int vi = 0;
        for (int z = 0; z < gridSize; z++)
        for (int x = 0; x < gridSize; x++)
        {
            float halfSize = gridSize * tileSize * 0.5f;

            Vector3 a = new Vector3(x,     0, z    ) * tileSize - new Vector3(halfSize, 0, halfSize);
            Vector3 b = new Vector3(x,     0, z + 1) * tileSize - new Vector3(halfSize, 0, halfSize);
            Vector3 c = new Vector3(x + 1, 0, z    ) * tileSize - new Vector3(halfSize, 0, halfSize);
            Vector3 d = new Vector3(x + 1, 0, z + 1) * tileSize - new Vector3(halfSize, 0, halfSize);

            baseVerts[vi]   = a;
            baseVerts[vi+1] = b;
            baseVerts[vi+2] = c;

            baseVerts[vi+3] = b;
            baseVerts[vi+4] = d;
            baseVerts[vi+5] = c;

            for (int i = vi; i < vi + 6; i++)
                tris[i] = i;

            vi += 6;
        }

        System.Array.Copy(baseVerts, verts, verts.Length);

        mesh.vertices  = verts;
        mesh.triangles = tris;

        mesh.RecalculateNormals(0f); // keep sharp low-poly edges
    }

    float SharpWave(float v, float sharpness)
    {
        float s = Mathf.Sin(v);
        return Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), sharpness);
    }

    public float SampleHeight(float x, float z, float t)
    {
        float h = 0f;

        // --- DOMAIN WARP (breaks uniformity) ---
        float warp = Mathf.Sin((x + z) * 0.2f + t * 0.5f) * 0.5f;
        x += warp;
        z += warp;

        // --- PRIMARY SWELL ---
        float d1x = 0.6f, d1z = 0.8f;
        h += SharpWave((x * d1x + z * d1z) * 0.4f + t * 1.1f, 2.5f) * 0.5f;

        // --- SECONDARY SWELL ---
        float d2x = -0.8f, d2z = 0.6f;
        h += SharpWave((x * d2x + z * d2z) * 0.3f + t * 0.7f, 2.2f) * 0.4f;

        // --- CROSS CHOP ---
        float d3x = 1.0f, d3z = 0.2f;
        h += SharpWave((x * d3x + z * d3z) * 0.9f + t * 2.0f, 3.0f) * 0.15f;

        // --- LONG SWELL (smooth contrast) ---
        float d4x = 0.3f, d4z = -0.95f;
        h += Mathf.Sin((x * d4x + z * d4z) * 0.15f + t * 0.4f) * 0.6f;

        // --- MICRO CHOP ---
        float d5x = 0.7f, d5z = 0.7f;
        h += Mathf.Sin((x * d5x + z * d5z) * 2.0f + t * 3.0f) * 0.05f;

        // --- CREST EMPHASIS ---
        float crest = Mathf.Clamp01(h);
        h += crest * crest * 0.2f;

        // --- NON-LINEAR SHAPING (better foam alignment) ---
        h = Mathf.Lerp(h, Mathf.Sign(h) * Mathf.Pow(Mathf.Abs(h), 1.5f), 0.5f);

        return h * waveHeight;
    }

    void Update()
    {
        if (mesh == null || baseVerts == null) return;

        float t = Application.isPlaying ? Time.time * speed : 0f;

        for (int i = 0; i < verts.Length; i++)
        {
            Vector3 o = baseVerts[i];

            // Use world-space position for wave sampling so waves don't slide when following
            Vector3 worldPos = transform.TransformPoint(o);
            o.y = SampleHeight(worldPos.x, worldPos.z, t);

            // --- OPTIONAL VERTEX SNAPPING (chunky low-poly look) ---
            if (enableVertexSnapping)
            {
                o.y = Mathf.Round(o.y / snapStep) * snapStep;
            }

            verts[i] = o;
        }

        mesh.vertices = verts;

        // Keep sharp edges (low-poly look)
        mesh.RecalculateNormals(0f);

        // Follow the target on X,Z, snapped to tileSize to avoid popping
        if (followTarget != null)
        {
            float sx = Mathf.Round(followTarget.position.x / tileSize) * tileSize;
            float sz = Mathf.Round(followTarget.position.z / tileSize) * tileSize;
            transform.position = new Vector3(sx, transform.position.y, sz);
        }
    }
}