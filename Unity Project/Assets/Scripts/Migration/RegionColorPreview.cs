using UnityEngine;

/// <summary>
/// Creates a single flat coloured plane at the ocean surface (y=0) per region
/// so artists can see each region's water colour directly in the Scene view.
/// The seabed slope is handled by OceanSeabed — this only colours the surface.
/// Editor-only geometry (HideFlags.HideAndDontSave).
/// </summary>
[ExecuteAlways]
public class RegionColorPreview : MonoBehaviour
{
    [Tooltip("Assign the same RegionDefinition as RegionZoneVisualizer on this object.")]
    public RegionDefinition regionData;

    [Range(0f, 1f)]
    public float previewOpacity = 0.5f;

    const string kSurface = "_Preview_Surface";

    Color _lastColor;
    float _lastOpacity;

    void OnEnable()  => Rebuild();
    void OnDisable() => DestroyPreviews();
    void OnDestroy() => DestroyPreviews();

#if UNITY_EDITOR
    void OnValidate()
    {
        UnityEditor.EditorApplication.delayCall += () => { if (this) Rebuild(); };
    }

    void Update()
    {
        if (Application.isPlaying || regionData == null) return;
        // Poll for ScriptableObject color changes — OnValidate doesn't fire for SO edits.
        if (regionData.shallowColor != _lastColor || previewOpacity != _lastOpacity)
            Rebuild();
    }
#endif

    public void Rebuild()
    {
        if (regionData == null) { DestroyPreviews(); return; }

        var mgr = FindObjectOfType<RegionManager>();
        float hw = mgr != null ? mgr.regionHalfWidth : 100f;
        float rl = mgr != null ? mgr.regionLength    : 318.4f;

        Color surf = WithAlpha(regionData.shallowColor, previewOpacity);
        BuildFlatPlane(kSurface, y: 0.05f, hw, rl, surf);

        _lastColor   = regionData.shallowColor;
        _lastOpacity = previewOpacity;
    }

    void BuildFlatPlane(string layerName, float y, float hw, float rl, Color color)
    {
        var child = transform.Find(layerName);
        GameObject go;
        if (child == null)
        {
            go = new GameObject(layerName);
            go.hideFlags = HideFlags.HideAndDontSave;
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>();
            go.AddComponent<MeshRenderer>();
        }
        else go = child.gameObject;

        go.transform.localPosition = Vector3.zero;

        var mf   = go.GetComponent<MeshFilter>();
        var mesh = new Mesh { name = layerName };
        mesh.vertices  = new[]
        {
            new Vector3(-hw, y, 0f),
            new Vector3( hw, y, 0f),
            new Vector3( hw, y, rl),
            new Vector3(-hw, y, rl),
        };
        mesh.triangles = new[] { 0, 2, 1,  0, 3, 2 };
        mesh.RecalculateNormals();
        mf.sharedMesh = mesh;

        var mr  = go.GetComponent<MeshRenderer>();
        var mat = new Material(FindShader()) { color = color };
        mat.name = layerName + "_Mat";
        mr.sharedMaterial = mat;
    }

    void DestroyPreviews()
    {
        // Clean up both old and new layer names
        foreach (var n in new[] { kSurface, "_Preview_Mid", "_Preview_Deep" })
        {
            var child = transform.Find(n);
            if (child != null) DestroyImmediate(child.gameObject);
        }
    }

    static Shader FindShader()
    {
        return Shader.Find("Universal Render Pipeline/Unlit")
            ?? Shader.Find("Unlit/Color")
            ?? Shader.Find("Standard");
    }

    static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
}
