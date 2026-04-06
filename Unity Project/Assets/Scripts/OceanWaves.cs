using UnityEngine;

[ExecuteInEditMode]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class OceanWaves : MonoBehaviour
{
    public int gridSize = 30;
    public float tileSize = 1f;
    public float waveHeight = 0.4f;
    public float speed = 1f;

    Mesh mesh;
    Vector3[] baseVerts, verts;
    int[] tris;

    void OnEnable() => BuildMesh();
    void OnValidate() => BuildMesh();

    void BuildMesh()
    {
        mesh = new Mesh();
        GetComponent<MeshFilter>().mesh = mesh;

        int triCount = gridSize * gridSize * 2;
        verts     = new Vector3[triCount * 3];
        baseVerts = new Vector3[triCount * 3];
        tris      = new int[triCount * 3];

        int vi = 0;
        for (int z = 0; z < gridSize; z++)
        for (int x = 0; x < gridSize; x++)
        {
            Vector3 a = new Vector3(x,     0, z    ) * tileSize;
            Vector3 b = new Vector3(x,     0, z + 1) * tileSize;
            Vector3 c = new Vector3(x + 1, 0, z    ) * tileSize;
            Vector3 d = new Vector3(x + 1, 0, z + 1) * tileSize;

            baseVerts[vi]=a; baseVerts[vi+1]=b; baseVerts[vi+2]=c;
            baseVerts[vi+3]=b; baseVerts[vi+4]=d; baseVerts[vi+5]=c;
            for (int i = vi; i < vi + 6; i++) tris[i] = i;
            vi += 6;
        }

        System.Array.Copy(baseVerts, verts, verts.Length);
        mesh.vertices  = verts;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
    }

    float SampleHeight(float x, float z, float t)
{
    float h = 0f;

    // Each wave has its own direction, frequency, amplitude and speed
    // dir = (sin(angle), cos(angle)) for wave travel direction

    // Primary swell — moving north-east
    float d1x = 0.6f, d1z = 0.8f;
    h += Mathf.Sin((x * d1x + z * d1z) * 0.4f + t * 1.1f) * 0.5f;

    // Secondary swell — moving north-west, slower
    float d2x = -0.8f, d2z = 0.6f;
    h += Mathf.Sin((x * d2x + z * d2z) * 0.3f + t * 0.7f) * 0.4f;

    // Cross chop — moving east, short and fast
    float d3x = 1.0f, d3z = 0.2f;
    h += Mathf.Sin((x * d3x + z * d3z) * 0.9f + t * 2.0f) * 0.15f;

    // Long rolling swell — moving slightly off-south
    float d4x = 0.3f, d4z = -0.95f;
    h += Mathf.Sin((x * d4x + z * d4z) * 0.15f + t * 0.4f) * 0.6f;

    // Small wind chop — diagonal
    float d5x = 0.7f, d5z = 0.7f;
    h += Mathf.Sin((x * d5x + z * d5z) * 1.4f + t * 2.5f) * 0.08f;

    return h * waveHeight;
}

    void Update()
    {
        if (mesh == null || baseVerts == null) return;
        float t = Application.isPlaying ? Time.time * speed : 0f;

        for (int i = 0; i < verts.Length; i++)
        {
            Vector3 o = baseVerts[i];
            o.y = SampleHeight(o.x, o.z, t);
            verts[i] = o;
        }

        mesh.vertices = verts;
        mesh.RecalculateNormals();
    }
}