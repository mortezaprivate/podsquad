using UnityEngine;

public class RingMesh : MonoBehaviour
{
    /* This class generates the wave of the cargo ship */
    public int segments = 64;
    public float innerRadius = 1f;
    public float outerRadius = 1.2f;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Mesh mesh = new Mesh();
        Vector3[] vertices = new Vector3[segments * 2];
        int[] triangles = new int[segments * 6];

        float angleStep = 360f / segments;

        for (int i = 0; i < segments; i++)
        {
            float angle = Mathf.Deg2Rad * angleStep * i;
            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);

            vertices[i * 2] = new Vector3(cos * innerRadius, 0, sin * innerRadius);
            vertices[i * 2 + 1] = new Vector3(cos * outerRadius, 0, sin * outerRadius);

            int triIndex = i * 6;
            int vertIndex = i * 2;

            triangles[triIndex] = vertIndex;
            triangles[triIndex + 1] = (vertIndex + 2) % (segments * 2);
            triangles[triIndex + 2] = vertIndex + 1;

            triangles[triIndex + 3] = vertIndex + 1;
            triangles[triIndex + 4] = (vertIndex + 2) % (segments * 2);
            triangles[triIndex + 5] = (vertIndex + 3) % (segments * 2); 

        }

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();

        // Assign mesh to rendered
        GetComponent<MeshFilter>().mesh = mesh;
        // Assign mesh to collider
        MeshCollider mc = GetComponent<MeshCollider>();
        if (mc != null)
        {
            mc.sharedMesh = mesh;
        }
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
