using UnityEngine;

/// <summary>
/// Generates a sloped seabed mesh that starts shallow at Region 1 and
/// deepens progressively through all regions, visualising increasing ocean depth.
/// Reads region count/length/width from RegionManager so it stays in sync with
/// the global size controls.
/// </summary>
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
            float fz = (float)z / lengthSegments;
            float fx = (float)x / widthSegments;

            // Depth increases non-linearly (steeper towards the end)
            float depth = Mathf.Lerp(depthStart, depthEnd, fz * fz);

            verts[z * cols + x] = new Vector3(fx * hw * 2f - hw, depth, fz * totalLen);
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

        mesh.vertices  = verts;
        mesh.uv        = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        mf.sharedMesh = mesh;

        var mr = GetComponent<MeshRenderer>();
        if (seabedMaterial != null) mr.sharedMaterial = seabedMaterial;
    }

    /// <summary>
    /// Returns the seabed Y at the given world-Z position.
    /// Uses the same squared curve as the mesh generation.
    /// </summary>
    public float SampleDepth(float worldZ)
    {
        float totalLen = overrideTotalLength > 0f ? overrideTotalLength : GetTotalLength();
        float fz = Mathf.Clamp01(worldZ / totalLen);
        return Mathf.Lerp(depthStart, depthEnd, fz * fz);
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
