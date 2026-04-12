using UnityEngine;

[ExecuteInEditMode]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class WhaleGenerator : MonoBehaviour
{
    public int bodyRings = 8;
    public int bodySides = 6;
    public float bodyLength = 3f;
    public float bodyWidth = 0.8f;
    public float bodyHeight = 0.5f;

    void OnEnable() => BuildMesh();
    void OnValidate() => BuildMesh();

    void BuildMesh()
    {
        Mesh mesh = new Mesh();
        var verts = new System.Collections.Generic.List<Vector3>();
        var tris  = new System.Collections.Generic.List<int>();

        for (int r = 0; r <= bodyRings; r++)
        {
            float t = (float)r / bodyRings;
            float z = Mathf.Lerp(-bodyLength * 0.5f, bodyLength * 0.5f, t);
            float profile = Mathf.Sin(t * Mathf.PI);
            float w = bodyWidth  * profile;
            float h = bodyHeight * profile;

            for (int s = 0; s < bodySides; s++)
            {
                float angle = (float)s / bodySides * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(angle) * w, Mathf.Sin(angle) * h, z));
            }
        }

        for (int r = 0; r < bodyRings; r++)
        for (int s = 0; s < bodySides; s++)
        {
            int curr      = r * bodySides + s;
            int next      = r * bodySides + (s + 1) % bodySides;
            int aboveCurr = (r + 1) * bodySides + s;
            int aboveNext = (r + 1) * bodySides + (s + 1) % bodySides;
            tris.Add(curr);      tris.Add(aboveCurr); tris.Add(next);
            tris.Add(next);      tris.Add(aboveCurr); tris.Add(aboveNext);
        }

        // Pectoral fins
        int finRBase = verts.Count;
        verts.Add(new Vector3( bodyWidth * 0.8f, -0.1f,  bodyLength * 0.1f));
        verts.Add(new Vector3( bodyWidth * 1.5f, -0.2f, -bodyLength * 0.05f));
        verts.Add(new Vector3( bodyWidth * 0.8f, -0.1f, -bodyLength * 0.15f));
        tris.Add(finRBase); tris.Add(finRBase + 1); tris.Add(finRBase + 2);

        int finLBase = verts.Count;
        verts.Add(new Vector3(-bodyWidth * 0.8f, -0.1f,  bodyLength * 0.1f));
        verts.Add(new Vector3(-bodyWidth * 1.5f, -0.2f, -bodyLength * 0.05f));
        verts.Add(new Vector3(-bodyWidth * 0.8f, -0.1f, -bodyLength * 0.15f));
        tris.Add(finLBase); tris.Add(finLBase + 2); tris.Add(finLBase + 1);

        // Dorsal fin
        int dorsal = verts.Count;
        verts.Add(new Vector3(0, bodyHeight * 0.8f, -bodyLength * 0.1f));
        verts.Add(new Vector3(0, bodyHeight * 1.6f, -bodyLength * 0.2f));
        verts.Add(new Vector3(0, bodyHeight * 0.8f, -bodyLength * 0.35f));
        tris.Add(dorsal); tris.Add(dorsal + 1); tris.Add(dorsal + 2);

        mesh.vertices  = verts.ToArray();
        mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals();
        GetComponent<MeshFilter>().mesh = mesh;
    }
}