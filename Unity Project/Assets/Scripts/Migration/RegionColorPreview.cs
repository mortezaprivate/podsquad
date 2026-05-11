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
        ConfigureTransparentMaterial(mat, color);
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
            ?? Shader.Find("Unlit/Transparent")
            ?? Shader.Find("Unlit/Color")
            ?? Shader.Find("Standard");
    }

    static void ConfigureTransparentMaterial(Material mat, Color color)
    {
        mat.color = color;
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

        // URP Lit/Unlit shaders keep alpha opaque unless the Surface option is changed.
        if (mat.HasProperty("_Surface"))
            mat.SetFloat("_Surface", 1f); // Transparent

        if (mat.HasProperty("_Blend"))
            mat.SetFloat("_Blend", 0f); // Alpha

        if (mat.HasProperty("_AlphaClip"))
            mat.SetFloat("_AlphaClip", 0f);

        if (mat.HasProperty("_SrcBlend"))
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);

        if (mat.HasProperty("_DstBlend"))
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);

        if (mat.HasProperty("_ZWrite"))
            mat.SetFloat("_ZWrite", 0f);

        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.DisableKeyword("_ALPHATEST_ON");

        // Built-in Standard shader fallback.
        if (mat.HasProperty("_Mode"))
        {
            mat.SetFloat("_Mode", 3f); // Transparent
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        }
    }

    static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
}
