using UnityEngine;

[ExecuteInEditMode]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class OceanFoam : MonoBehaviour
{
    public int gridSize = 20;
    public float tileSize = 1f;
    public float waveHeight = 0.4f;
    public float waveFreq = 0.8f;
    public float speed = 1f;
    public float foamThreshold = 0.25f;
    public float foamOffset = 0.02f;

    Mesh mesh;
    Vector3[] verts;
    int[] tris;

    void OnEnable() => BuildMesh();
    void OnValidate() => BuildMesh();

    void BuildMesh()
    {
        mesh = new Mesh();
        GetComponent<MeshFilter>().mesh = mesh;
        UpdateMesh(0f);
    }

    void Update()
    {
        if (mesh == null) return;
        float t = Application.isPlaying ? Time.time * speed : 0f;
        UpdateMesh(t);
    }

    void UpdateMesh(float t)
    {
        var vertList = new System.Collections.Generic.List<Vector3>();
        var triList  = new System.Collections.Generic.List<int>();

        for (int z = 0; z < gridSize; z++)
        for (int x = 0; x < gridSize; x++)
        {
            Vector3[] corners = new Vector3[]
            {
                new Vector3(x,     0, z    ) * tileSize,
                new Vector3(x,     0, z + 1) * tileSize,
                new Vector3(x + 1, 0, z    ) * tileSize,
                new Vector3(x + 1, 0, z + 1) * tileSize,
            };

            // Sample height for each corner
            for (int i = 0; i < corners.Length; i++)
            {
                Vector3 v = corners[i];
                v.y = Mathf.Sin(v.x * waveFreq + t)
                    * Mathf.Sin(v.z * waveFreq + t * 0.8f)
                    * waveHeight;
                corners[i] = v;
            }

            // Only emit foam quads at wave peaks
            float avgHeight = (corners[0].y + corners[1].y + corners[2].y + corners[3].y) * 0.25f;
            if (avgHeight < foamThreshold) continue;

            // Offset foam slightly above surface
            for (int i = 0; i < corners.Length; i++)
                corners[i].y += foamOffset;

            int vi = vertList.Count;
            vertList.Add(corners[0]);
            vertList.Add(corners[1]);
            vertList.Add(corners[2]);
            vertList.Add(corners[3]);

            triList.Add(vi); triList.Add(vi+1); triList.Add(vi+2);
            triList.Add(vi+1); triList.Add(vi+3); triList.Add(vi+2);
        }

        mesh.Clear();
        mesh.vertices  = vertList.ToArray();
        mesh.triangles = triList.ToArray();
        mesh.RecalculateNormals();
    }
}