using UnityEngine;

[ExecuteInEditMode]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class WhaleTail : MonoBehaviour
{
    public float flukeWidth = 1.1f;
    public float flukeLength = 0.5f;
    public float tailFreq = 0.8f;
    public float tailAmount = 25f;

    WhaleMovement whaleMovement;

    void OnEnable() => BuildMesh();
    void OnValidate() => BuildMesh();

    void Start()
    {
        whaleMovement = GetComponentInParent<WhaleMovement>();
    }

    void BuildMesh()
    {
        Mesh mesh = new Mesh();

        Vector3[] verts = new Vector3[]
        {
            new Vector3(0,                   0,  0),
            new Vector3( flukeWidth,         0, -flukeLength),
            new Vector3( flukeWidth * 0.3f,  0, -flukeLength * 0.6f),
            new Vector3(-flukeWidth * 0.3f,  0, -flukeLength * 0.6f),
            new Vector3(-flukeWidth,         0, -flukeLength),
        };

        int[] tris = new int[] { 0,1,2, 0,2,3, 0,3,4 };

        mesh.vertices  = verts;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        GetComponent<MeshFilter>().mesh = mesh;
    }

    void Update()
    {
        if (!Application.isPlaying) return;

        float speed = whaleMovement != null ? Mathf.Abs(whaleMovement.currentSpeed) : 0f;
        float normalised = Mathf.Clamp01(speed / 2f);

        float pitch = Mathf.Sin(Time.time * tailFreq * Mathf.PI * 2f) * tailAmount * normalised;
        transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }
}