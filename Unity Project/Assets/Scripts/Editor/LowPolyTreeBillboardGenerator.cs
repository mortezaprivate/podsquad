using System.IO;
using UnityEditor;
using UnityEngine;

public static class LowPolyTreeBillboardGenerator
{
    const string SourceFolder = "Assets/BrokenVector/LowPolyTreePack/Prefabs";
    const string OutputFolder = "Assets/BrokenVector/LowPolyTreePack/BillboardedPrefabs";
    const string BillboardFolder = "Assets/BrokenVector/LowPolyTreePack/GeneratedBillboards";
    const int BillboardResolution = 256;
    const int PreviewLayer = 31;

    [MenuItem("Tools/Low Poly Trees/Generate Billboarded Prefabs")]
    public static void GenerateBillboardedPrefabs()
    {
        EnsureFolder(OutputFolder);
        EnsureFolder(BillboardFolder);
        EnsureFolder($"{BillboardFolder}/Textures");
        EnsureFolder($"{BillboardFolder}/Materials");
        EnsureFolder($"{BillboardFolder}/Assets");

        int generated = 0;
        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { SourceFolder });
        foreach (string guid in prefabGuids)
        {
            string sourcePath = AssetDatabase.GUIDToAssetPath(guid);
            GameObject sourcePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
            if (sourcePrefab == null)
                continue;

            GenerateBillboardedPrefab(sourcePrefab, sourcePath);
            generated++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"Generated {generated} billboarded tree prefabs in {OutputFolder}.");
    }

    static void GenerateBillboardedPrefab(GameObject sourcePrefab, string sourcePath)
    {
        string safeName = sourcePrefab.name;
        string texturePath = $"{BillboardFolder}/Textures/{safeName}_Billboard.png";
        string materialPath = $"{BillboardFolder}/Materials/{safeName}_Billboard.mat";
        string billboardPath = $"{BillboardFolder}/Assets/{safeName}_Billboard.asset";
        string prefabPath = $"{OutputFolder}/{safeName}_Billboarded.prefab";

        Bounds bounds;
        Texture2D billboardTexture = RenderBillboardTexture(sourcePrefab, texturePath, out bounds);
        Material billboardMaterial = CreateBillboardMaterial(materialPath, billboardTexture);
        BillboardAsset billboardAsset = CreateBillboardAsset(billboardPath, billboardMaterial, bounds);

        GameObject root = new GameObject($"{safeName}_Billboarded");

        GameObject meshLod = (GameObject)PrefabUtility.InstantiatePrefab(sourcePrefab);
        meshLod.name = "Mesh LOD";
        meshLod.transform.SetParent(root.transform, false);

        GameObject billboardLod = new GameObject("Billboard LOD");
        billboardLod.transform.SetParent(root.transform, false);
        BillboardRenderer billboardRenderer = billboardLod.AddComponent<BillboardRenderer>();
        billboardRenderer.billboard = billboardAsset;
        billboardRenderer.sharedMaterial = billboardMaterial;

        LODGroup lodGroup = root.AddComponent<LODGroup>();
        Renderer[] meshRenderers = meshLod.GetComponentsInChildren<Renderer>(true);
        lodGroup.SetLODs(new[]
        {
            new LOD(0.2f, meshRenderers),
            new LOD(0.02f, new Renderer[] { billboardRenderer })
        });
        lodGroup.animateCrossFading = true;
        lodGroup.fadeMode = LODFadeMode.CrossFade;
        lodGroup.lastLODBillboard = true;
        lodGroup.RecalculateBounds();

        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
    }

    static Texture2D RenderBillboardTexture(GameObject sourcePrefab, string texturePath, out Bounds bounds)
    {
        GameObject stage = new GameObject("Billboard Render Stage");
        stage.hideFlags = HideFlags.HideAndDontSave;
        stage.transform.position = new Vector3(100000f, 100000f, 100000f);

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(sourcePrefab);
        instance.hideFlags = HideFlags.HideAndDontSave;
        instance.transform.SetParent(stage.transform, false);
        SetLayerRecursive(instance, PreviewLayer);

        bounds = CalculateBounds(instance);
        Vector3 localOffset = bounds.center - stage.transform.position;
        instance.transform.localPosition -= localOffset;
        bounds = CalculateBounds(instance);

        Camera camera = new GameObject("Billboard Camera").AddComponent<Camera>();
        camera.gameObject.hideFlags = HideFlags.HideAndDontSave;
        camera.transform.position = stage.transform.position + Vector3.back * 20f;
        camera.transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.clear;
        camera.orthographic = true;
        camera.orthographicSize = Mathf.Max(bounds.extents.y, bounds.extents.x) * 1.15f;
        camera.nearClipPlane = 0.01f;
        camera.farClipPlane = 100f;
        camera.cullingMask = 1 << PreviewLayer;
        camera.allowHDR = false;
        camera.allowMSAA = true;

        RenderTexture renderTexture = new RenderTexture(BillboardResolution, BillboardResolution, 24, RenderTextureFormat.ARGB32);
        renderTexture.antiAliasing = 4;
        camera.targetTexture = renderTexture;
        camera.Render();

        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = renderTexture;
        Texture2D texture = new Texture2D(BillboardResolution, BillboardResolution, TextureFormat.RGBA32, false);
        texture.ReadPixels(new Rect(0, 0, BillboardResolution, BillboardResolution), 0, 0);
        texture.Apply();
        RenderTexture.active = previous;

        File.WriteAllBytes(texturePath, texture.EncodeToPNG());
        AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
        importer.textureType = TextureImporterType.Default;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = true;
        importer.SaveAndReimport();

        Object.DestroyImmediate(camera.gameObject);
        Object.DestroyImmediate(stage);
        renderTexture.Release();
        Object.DestroyImmediate(renderTexture);
        Object.DestroyImmediate(texture);

        return AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
    }

    static Material CreateBillboardMaterial(string materialPath, Texture2D texture)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Unlit/Transparent");

            material = new Material(shader);
            AssetDatabase.CreateAsset(material, materialPath);
        }

        material.mainTexture = texture;
        if (material.HasProperty("_BaseMap"))
            material.SetTexture("_BaseMap", texture);
        if (material.HasProperty("_MainTex"))
            material.SetTexture("_MainTex", texture);
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", Color.white);
        if (material.HasProperty("_Color"))
            material.SetColor("_Color", Color.white);
        if (material.HasProperty("_Surface"))
            material.SetFloat("_Surface", 1f);
        if (material.HasProperty("_Blend"))
            material.SetFloat("_Blend", 0f);

        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        EditorUtility.SetDirty(material);
        return material;
    }

    static BillboardAsset CreateBillboardAsset(string billboardPath, Material material, Bounds bounds)
    {
        BillboardAsset billboard = AssetDatabase.LoadAssetAtPath<BillboardAsset>(billboardPath);
        if (billboard == null)
        {
            billboard = new BillboardAsset();
            AssetDatabase.CreateAsset(billboard, billboardPath);
        }

        float width = Mathf.Max(0.01f, bounds.size.x);
        float height = Mathf.Max(0.01f, bounds.size.y);
        billboard.width = width;
        billboard.height = height;
        billboard.bottom = 0f;
        billboard.material = material;
        billboard.SetVertices(new[]
        {
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(0f, 1f),
            new Vector2(1f, 1f)
        });
        billboard.SetIndices(new ushort[] { 0, 2, 1, 2, 3, 1 });
        billboard.SetImageTexCoords(new[] { new Vector4(0f, 0f, 1f, 1f) });
        EditorUtility.SetDirty(billboard);
        return billboard;
    }

    static Bounds CalculateBounds(GameObject root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
            return new Bounds(root.transform.position, Vector3.one);

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    static void SetLayerRecursive(GameObject root, int layer)
    {
        root.layer = layer;
        foreach (Transform child in root.transform)
            SetLayerRecursive(child.gameObject, layer);
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent = Path.GetDirectoryName(path).Replace("\\", "/");
        string folder = Path.GetFileName(path);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, folder);
    }
}
