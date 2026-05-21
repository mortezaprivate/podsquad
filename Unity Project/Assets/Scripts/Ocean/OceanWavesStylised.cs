using UnityEngine;

// Builds and animates a stylised low-poly ocean wave mesh around the player.
[ExecuteInEditMode]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class OceanWavesStylised : MonoBehaviour
{
    [Header("Grid")]
    public int gridSize = 30;
    public float tileSize = 1f;
    public Transform followTarget;
    [Tooltip("Keeps the wave grid centred on the target. Snapping avoids visible UV/mesh drift, but the snap must happen before wave sampling.")]
    public bool followTargetOnGrid = true;

    [Header("Wave Settings")]
    public float waveHeight = 0.4f;
    public float speed = 1f;

    [Header("Stylisation")]
    public bool enableVertexSnapping = true;
    public float snapStep = 0.08f;

    Mesh mesh;
    MeshFilter meshFilter;
    Vector3[] baseVerts, verts;
    int[] tris;
    float[] heightCache;

    public Material oceanMaterial;

    void OnEnable() => BuildMesh();
    
    void OnValidate() 
    {
        // Delaying the build prevents a Unity Editor warning about destroying objects inside OnValidate
        UnityEditor.EditorApplication.delayCall += () => { if (this != null) BuildMesh(); };
    }

    void BuildMesh()
    {
        if (meshFilter == null) meshFilter = GetComponent<MeshFilter>();

        // Safely clear or create the mesh to prevent Editor memory leaks
        if (mesh == null)
        {
            mesh = new Mesh();
            mesh.name = "Ocean Mesh (Stylised)";
        }
        else
        {
            mesh.Clear();
        }

        meshFilter.sharedMesh = mesh; // Use sharedMesh instead of mesh to avoid cloning

        int triCount = gridSize * gridSize * 2;
        verts     = new Vector3[triCount * 3];
        baseVerts = new Vector3[triCount * 3];
        tris      = new int[triCount * 3];

        int vi = 0;
        float halfSize = gridSize * tileSize * 0.5f;

        for (int z = 0; z < gridSize; z++)
        for (int x = 0; x < gridSize; x++)
        {
            // Build every square as separate triangle vertices for a faceted style.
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
        mesh.RecalculateNormals(0f);

        // Assign material for the ocean surface (Helps with restarting the game)
        MeshRenderer renderer = GetComponent<MeshRenderer>();
        if (renderer != null && oceanMaterial != null)
        {
            renderer.sharedMaterial = oceanMaterial;
        }
    }

    public float SampleHeight(float x, float z, float t)
    {
        // --- DOMAIN WARP ---
        // Warp the input position so the waves do not look like perfect stripes.
        float warp1 = Mathf.Sin((x + z) * 0.15f + t * 0.4f) * 0.8f;
        float warp2 = Mathf.Sin((x - z) * 0.2f - t * 0.3f) * 0.6f;

        x += warp1;
        z += warp2;

        // --- ROTATED WAVES ---
        float angle1 = 0.6f;
        float angle2 = -1.1f;

        float dir1 = x * Mathf.Cos(angle1) + z * Mathf.Sin(angle1);
        float dir2 = x * Mathf.Cos(angle2) + z * Mathf.Sin(angle2);

        float swell = Mathf.Sin(dir1 * 0.25f + t * 0.8f);
        float secondary = Mathf.Sin(dir2 * 0.18f + t * 0.5f) * 0.6f;

        // --- SHARPEN FOR STYLE ---
        // Raising the absolute value makes wave peaks flatter and more cartoon-like.
        swell = Mathf.Sign(swell) * Mathf.Pow(Mathf.Abs(swell), 2.2f);
        secondary = Mathf.Sign(secondary) * Mathf.Pow(Mathf.Abs(secondary), 2.0f);

        float h = swell + secondary;

        // --- CREST EMPHASIS ---
        float crest = Mathf.Clamp01(h);
        h += crest * crest * 0.35f;

        // --- LIGHT BREAKUP ---
        h += Mathf.Sin((x * 0.4f + z * 0.3f) + t * 0.7f) * 0.15f;

        return h * waveHeight;
    }

    void LateUpdate()
    {
        if (mesh == null) return;

        // Move the mesh first, then sample waves in the new world position.
        FollowTargetBeforeSampling();

        float t = Application.isPlaying ? Time.time * speed : 0f;

        int numVerts = gridSize + 1;
        if (heightCache == null || heightCache.Length != numVerts * numVerts)
            heightCache = new float[numVerts * numVerts];

        float halfSize = gridSize * tileSize * 0.5f;

        for (int z = 0; z <= gridSize; z++)
        {
            for (int x = 0; x <= gridSize; x++)
            {
                // Cache shared grid heights so neighbouring triangles use the same height.
                float localX = x * tileSize - halfSize;
                float localZ = z * tileSize - halfSize;

                Vector3 worldPos = transform.TransformPoint(new Vector3(localX, 0, localZ));
                float height = SampleHeight(worldPos.x, worldPos.z, t);

                if (enableVertexSnapping)
                    height = Mathf.Round(height / snapStep) * snapStep;

                heightCache[z * numVerts + x] = height;
            }
        }

        int vi = 0;
        for (int z = 0; z < gridSize; z++)
        {
            for (int x = 0; x < gridSize; x++)
            {
                // Copy the cached corner heights onto this square's two triangles.
                float hA = heightCache[z * numVerts + x];
                float hB = heightCache[(z + 1) * numVerts + x];
                float hC = heightCache[z * numVerts + (x + 1)];
                float hD = heightCache[(z + 1) * numVerts + (x + 1)];

                verts[vi].y   = hA;
                verts[vi+1].y = hB;
                verts[vi+2].y = hC;

                verts[vi+3].y = hB;
                verts[vi+4].y = hD;
                verts[vi+5].y = hC;

                vi += 6;
            }
        }

        mesh.vertices = verts;
        mesh.RecalculateNormals(0f);
    }

    void FollowTargetBeforeSampling()
    {
        if (followTarget == null)
            return;

        if (followTargetOnGrid)
        {
            // Snap to tile units to hide the ocean plane moving under the player.
            float sx = Mathf.Round(followTarget.position.x / tileSize) * tileSize;
            float sz = Mathf.Round(followTarget.position.z / tileSize) * tileSize;
            transform.position = new Vector3(sx, transform.position.y, sz);
            return;
        }

        transform.position = new Vector3(
            followTarget.position.x,
            transform.position.y,
            followTarget.position.z);
    }
}
