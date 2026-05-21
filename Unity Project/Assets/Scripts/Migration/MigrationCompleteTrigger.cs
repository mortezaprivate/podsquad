using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Final migration trigger that ends the game successfully when the player reaches Region 5's end.
[ExecuteAlways]
[RequireComponent(typeof(BoxCollider))]
public class MigrationCompleteTrigger : MonoBehaviour
{
    [Header("Auto-sizing (Y)")]
    [Tooltip("Extra height added above and below the ocean play volume.")]
    public float yPadding = 20f;

    [Header("Objective Zone Visual")]
    public bool showObjectiveZone = true;
    public float visualDepth = 22f;
    public float visualSurfaceY = 0.35f;
    public Color dashOutlineColor = new Color(0.55f, 1f, 1f, 0.74f);

    [Header("Objective Zone Dash")]
    public float dashThickness = 3.5f;
    public float dashLength = 14f;
    public float dashGap = 8f;
    public float dashScrollSpeed = 2f;
    public float dashSurfaceOffset = 0.08f;
    public float visualPulseSpeed = 2.4f;
    [Range(0f, 1f)]
    public float visualPulseAlphaAmount = 0.22f;

    bool hasFired;
    GameObject dashOutlineGO;
    Material dashOutlineMaterial;
    readonly List<Vector3> dashVertices = new();
    readonly List<Vector2> dashUVs = new();
    readonly List<int> dashTriangles = new();

    // ─────────────────────────────────────────────────────────────────────

    void Awake()
    {
        // This collider should detect entry, not physically block the whale.
        GetComponent<BoxCollider>().isTrigger = true;
    }

    void Start()
    {
        AutoAlign();
        UpdateObjectiveZoneVisual();
    }

    void Update()
    {
        if (Application.isPlaying)
            AnimateObjectiveZoneVisual();
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        EditorApplication.delayCall += () => { if (this) AutoAlign(); };
    }
#endif

    // ─────────────────────────────────────────────────────────────────────

    public void AutoAlign()
    {
        var rm = RegionManager.Instance;
#if UNITY_EDITOR
        if (rm == null) rm = FindObjectOfType<RegionManager>();
#endif
        if (rm == null)
        {
            Debug.LogWarning($"[MigrationCompleteTrigger] '{name}': RegionManager not found.");
            return;
        }

        Vector3 p = transform.position;

        // Size the BoxCollider to cover the full region cross-section.
        // WhaleBounds gives the playable vertical range if it exists.
        var wb = FindObjectOfType<WhaleBounds>();
        float fullWidth  = rm.regionHalfWidth * 2f;
        float yMin       = wb != null ? wb.yMin : -60f;
        float yMax       = wb != null ? wb.yMax :   5f;
        float fullHeight = (yMax - yMin) + yPadding * 2f;

        var bc = GetComponent<BoxCollider>();
        bc.size   = new Vector3(fullWidth, fullHeight, 1f);
        bc.center = new Vector3(0f, (yMin + yMax) * 0.5f - p.y, 0f);

        if (Application.isPlaying)
            UpdateObjectiveZoneVisual();

#if UNITY_EDITOR
        if (!Application.isPlaying) EditorUtility.SetDirty(this);
#endif
    }

    // ─────────────────────────────────────────────────────────────────────

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (hasFired) return;  // prevent double-fire
        hasFired = true;

        Debug.Log("[MigrationCompleteTrigger] Player reached the end of the migration!");

        // Disable region transition triggers before loading the victory scene
        // so a same-frame wrap trigger cannot send the whale back to Region 1.
        DisableRegionTriggers();

        if (GameManager.Instance != null)
            GameManager.Instance.SetState(GameState.Victory);
        else
            SceneManager.LoadScene("VictoryScene");
    }

    void DisableRegionTriggers()
    {
        // Stop normal region transitions so victory cannot be interrupted.
        var triggers = FindObjectsByType<RegionTrigger>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        foreach (var trigger in triggers)
        {
            trigger.enabled = false;
            var col = trigger.GetComponent<Collider>();
            if (col != null) col.enabled = false;
            Debug.Log($"[MigrationCompleteTrigger] Disabled RegionTrigger '{trigger.name}'");
        }
    }

    void UpdateObjectiveZoneVisual()
    {
        if (!Application.isPlaying)
            return;

        if (!showObjectiveZone)
        {
            SetVisualActive(false);
            return;
        }

        var bc = GetComponent<BoxCollider>();
        if (bc == null)
            return;

        EnsureObjectiveZoneObjects();

        // Convert the surface height into this trigger's local space.
        float surfaceY = visualSurfaceY - transform.position.y;
        float halfWidth = bc.size.x * 0.5f;
        float halfDepth = Mathf.Max(1f, visualDepth) * 0.5f;

        dashOutlineGO.SetActive(true);
        UpdateDashOutlineMesh(halfWidth, halfDepth, surfaceY);
        AnimateObjectiveZoneVisual();
    }

    void EnsureObjectiveZoneObjects()
    {
        // Old visual children are disabled so only the dashed outline remains.
        DisableLegacyVisualChild("_MigrationCompleteZoneFill");
        DisableLegacyVisualChild("_MigrationCompleteZoneBoundary");
        DisableLegacyVisualChild("_MigrationCompleteZoneScanLine");
        dashOutlineGO = EnsureVisualChild("_MigrationCompleteZoneDashOutline", dashOutlineColor, ref dashOutlineMaterial);
    }

    GameObject EnsureVisualChild(string childName, Color color, ref Material material)
    {
        // Create or reuse a child object with a mesh renderer for the dashed outline.
        Transform child = transform.Find(childName);
        GameObject go = child != null ? child.gameObject : new GameObject(childName);

        if (go.transform.parent != transform)
            go.transform.SetParent(transform, false);

        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        MeshFilter filter = go.GetComponent<MeshFilter>();
        if (filter == null)
            filter = go.AddComponent<MeshFilter>();

        MeshRenderer renderer = go.GetComponent<MeshRenderer>();
        if (renderer == null)
            renderer = go.AddComponent<MeshRenderer>();

        if (material == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Unlit/Color");
            if (shader == null)
                shader = Shader.Find("Standard");

            if (shader == null)
                return go;

            material = new Material(shader);
            ConfigureTransparentMaterial(material);
        }

        material.color = color;
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        return go;
    }

    void DisableLegacyVisualChild(string childName)
    {
        Transform child = transform.Find(childName);
        if (child != null)
            child.gameObject.SetActive(false);
    }

    void ConfigureTransparentMaterial(Material material)
    {
        if (material == null)
            return;

        if (material.HasProperty("_Surface"))
            material.SetFloat("_Surface", 1f);
        if (material.HasProperty("_Blend"))
            material.SetFloat("_Blend", 0f);

        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = 3000;
    }

    void AnimateObjectiveZoneVisual()
    {
        if (!showObjectiveZone || dashOutlineGO == null)
            return;

        // Pulse the colour alpha and rebuild dash positions to create scrolling movement.
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * visualPulseSpeed);
        SetPulsedColor(dashOutlineMaterial, dashOutlineColor, pulse);

        var bc = GetComponent<BoxCollider>();
        if (bc == null)
            return;

        float halfWidth = bc.size.x * 0.5f;
        float halfDepth = Mathf.Max(1f, visualDepth) * 0.5f;
        float surfaceY = visualSurfaceY - transform.position.y;
        UpdateDashOutlineMesh(halfWidth, halfDepth, surfaceY);
    }

    void SetPulsedColor(Material material, Color baseColor, float pulse)
    {
        if (material == null)
            return;

        float alphaScale = Mathf.Lerp(1f - visualPulseAlphaAmount, 1f, pulse);
        Color c = baseColor;
        c.a = baseColor.a * alphaScale;
        material.color = c;

        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", c);
        if (material.HasProperty("_Color"))
            material.SetColor("_Color", c);
    }

    void UpdateDashOutlineMesh(float halfWidth, float halfDepth, float surfaceY)
    {
        if (dashOutlineGO == null)
            return;

        MeshFilter filter = dashOutlineGO.GetComponent<MeshFilter>();
        if (filter == null)
            return;

        Mesh mesh = filter.sharedMesh;
        if (mesh == null)
        {
            mesh = new Mesh { name = "_MigrationCompleteDashOutlineMesh" };
            mesh.MarkDynamic();
            filter.sharedMesh = mesh;
        }

        dashVertices.Clear();
        dashUVs.Clear();
        dashTriangles.Clear();

        float width = halfWidth * 2f;
        float depth = halfDepth * 2f;
        float perimeter = (width + depth) * 2f;
        if (perimeter <= 0.001f)
            return;

        float dash = Mathf.Max(0.1f, dashLength);
        float cycle = dash + Mathf.Max(0f, dashGap);
        // Phase scrolls the dash pattern around the rectangle over time.
        float phase = Mathf.Repeat(Time.time * dashScrollSpeed, cycle);

        for (float start = -phase; start < perimeter; start += cycle)
            AddWrappedDashRange(start, start + dash, perimeter, halfWidth, halfDepth, surfaceY + dashSurfaceOffset);

        mesh.Clear();
        mesh.SetVertices(dashVertices);
        mesh.SetUVs(0, dashUVs);
        mesh.SetTriangles(dashTriangles, 0);
        mesh.RecalculateBounds();
    }

    void AddWrappedDashRange(float start, float end, float perimeter, float halfWidth, float halfDepth, float y)
    {
        // Dashes can wrap past the end of the rectangle perimeter, so split them safely.
        float cursor = start;
        int safety = 0;

        while (cursor < end && safety < 8)
        {
            float wrappedStart = Mathf.Repeat(cursor, perimeter);
            float length = Mathf.Min(end - cursor, perimeter - wrappedStart);
            if (length <= 0.001f)
                break;

            AddDashRange(wrappedStart, wrappedStart + length, halfWidth, halfDepth, y);
            cursor += length;
            safety++;
        }
    }

    void AddDashRange(float start, float end, float halfWidth, float halfDepth, float y)
    {
        // Break a dash into smaller chunks if it crosses a rectangle corner.
        float cursor = start;
        int safety = 0;

        while (cursor < end && safety < 8)
        {
            Vector3 a = GetPerimeterPoint(cursor, halfWidth, halfDepth, y, out Vector3 direction, out float edgeEnd);
            float segmentEnd = Mathf.Min(end, edgeEnd);
            Vector3 b = GetPerimeterPoint(segmentEnd, halfWidth, halfDepth, y, out _, out _);
            AddDashQuad(a, b, direction);
            cursor = segmentEnd;
            safety++;
        }
    }

    Vector3 GetPerimeterPoint(float distance, float halfWidth, float halfDepth, float y, out Vector3 direction, out float edgeEnd)
    {
        // Walk clockwise around the rectangle and return the point at this perimeter distance.
        float width = halfWidth * 2f;
        float depth = halfDepth * 2f;

        if (distance <= width)
        {
            direction = Vector3.right;
            edgeEnd = width;
            return new Vector3(-halfWidth + distance, y, -halfDepth);
        }

        if (distance <= width + depth)
        {
            direction = Vector3.forward;
            edgeEnd = width + depth;
            return new Vector3(halfWidth, y, -halfDepth + distance - width);
        }

        if (distance <= width * 2f + depth)
        {
            direction = Vector3.left;
            edgeEnd = width * 2f + depth;
            return new Vector3(halfWidth - (distance - width - depth), y, halfDepth);
        }

        direction = Vector3.back;
        edgeEnd = (width + depth) * 2f;
        return new Vector3(-halfWidth, y, halfDepth - (distance - width * 2f - depth));
    }

    void AddDashQuad(Vector3 a, Vector3 b, Vector3 direction)
    {
        if ((b - a).sqrMagnitude <= 0.0001f)
            return;

        // Turn a line segment into a thin rectangle so it has visible thickness.
        Vector3 perpendicular = new Vector3(-direction.z, 0f, direction.x).normalized
            * Mathf.Max(0.1f, dashThickness)
            * 0.5f;

        int index = dashVertices.Count;
        dashVertices.Add(a - perpendicular);
        dashVertices.Add(a + perpendicular);
        dashVertices.Add(b + perpendicular);
        dashVertices.Add(b - perpendicular);

        dashUVs.Add(new Vector2(0f, 0f));
        dashUVs.Add(new Vector2(0f, 1f));
        dashUVs.Add(new Vector2(1f, 1f));
        dashUVs.Add(new Vector2(1f, 0f));

        dashTriangles.Add(index);
        dashTriangles.Add(index + 1);
        dashTriangles.Add(index + 2);
        dashTriangles.Add(index);
        dashTriangles.Add(index + 2);
        dashTriangles.Add(index + 3);

        dashTriangles.Add(index);
        dashTriangles.Add(index + 2);
        dashTriangles.Add(index + 1);
        dashTriangles.Add(index);
        dashTriangles.Add(index + 3);
        dashTriangles.Add(index + 2);
    }

    void SetVisualActive(bool active)
    {
        if (dashOutlineGO != null)
            dashOutlineGO.SetActive(active);
    }
}
