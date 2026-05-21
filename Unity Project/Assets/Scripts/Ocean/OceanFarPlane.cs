using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Builds the large flat ocean plane that fills the whole migration route.
[ExecuteInEditMode]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class OceanFarPlane : MonoBehaviour
{
    [Header("Plane Size")]
    public float width  = 3000f;
    public float length = 3000f;
    public int   divisions = 30;

    [Header("Auto-size from RegionManager")]
    [Tooltip("Add this many extra units to each side so the plane always bleeds past the play volume.")]
    public float padding = 500f;

    [Tooltip("Keeps the far plane just below the animated detail waves to avoid z-fighting while still covering the underwater view upward.")]
    public float verticalOffset = -0.05f;

    [Header("Material")]
    public Material oceanMaterial;

    void OnEnable()
    {
        RefreshSizeAndBuild();
    }

    void Start()
    {
        RefreshSizeAndBuild();
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        EditorApplication.delayCall += () =>
        {
            if (this == null) return;
            RefreshSizeAndBuild();
        };
    }
#endif

    void RefreshSizeAndBuild()
    {
        var renderer = GetComponent<MeshRenderer>();
        if (renderer != null)
            renderer.enabled = true;

        // RegionManager knows the playable route size, so use it when available.
        var rm = ResolveRegionManager();
        if (rm != null)
            ApplyRegionSize(rm);

        Build();
    }

    void ApplyRegionSize(RegionManager rm)
    {
        int numRegions = (rm.regions != null && rm.regions.Length > 0) ? rm.regions.Length : 1;
        float totalLength = rm.regionLength * numRegions;

        width  = rm.regionHalfWidth * 2f + padding * 2f;
        length = totalLength + padding * 2f;

        // Re-center the plane so it spans from -padding to totalLength+padding in Z.
        Vector3 p = transform.position;
        p.z = totalLength * 0.5f;
        p.y = verticalOffset;
        transform.position = p;
    }

    RegionManager ResolveRegionManager()
    {
        if (RegionManager.Instance != null)
            return RegionManager.Instance;

        return FindAnyObjectByType<RegionManager>(FindObjectsInactive.Include);
    }

    void Build()
    {
        var mf   = GetComponent<MeshFilter>();
        var mesh = new Mesh { name = "OceanFarPlane" };
        // UInt32 lets the generated mesh have more vertices if divisions are high.
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

        int n = divisions + 1;
        var verts = new Vector3[n * n];
        var uvs   = new Vector2[n * n];

        float hw = width  * 0.5f;
        float hl = length * 0.5f;

        for (int z = 0; z < n; z++)
        for (int x = 0; x < n; x++)
        {
            // Build a grid in local space, centred on this GameObject.
            int i  = z * n + x;
            float fx = (float)x / divisions;
            float fz = (float)z / divisions;
            verts[i] = new Vector3(fx * width - hw, 0f, fz * length - hl);
            uvs[i]   = new Vector2(fx * (width / 10f), fz * (length / 10f));
        }

        var tris = new int[divisions * divisions * 6];
        int t = 0;
        for (int z = 0; z < divisions; z++)
        for (int x = 0; x < divisions; x++)
        {
            // Each grid square becomes two triangles.
            int i = z * n + x;
            tris[t++] = i;       tris[t++] = i + n;     tris[t++] = i + 1;
            tris[t++] = i + 1;   tris[t++] = i + n;     tris[t++] = i + n + 1;
        }

        mesh.vertices  = verts;
        mesh.uv        = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        mf.sharedMesh = mesh;

        var mr = GetComponent<MeshRenderer>();
        if (oceanMaterial != null)
            mr.sharedMaterial = oceanMaterial;
    }
}
