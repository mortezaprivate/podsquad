using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

public class DisplayPlastics : MonoBehaviour
{
    [Serializable]
    public class ExtraPlasticPrefab
    {
        public GameObject prefab;
        public float scale = 1f;
    }

    [Serializable]
    class PlasticResponse
    {
        public PlasticItem[] items;
    }

    [Serializable]
    class PlasticItem { }

    [Header("Backend")]
    [SerializeField] int regionIndex = 1;
    [SerializeField] string backendUrl = "http://127.0.0.1:5000/getPlasticData";

    [Header("Default Plastic Prefabs")]
    public GameObject softPlasticPrefab;
    public GameObject hardPlasticPrefab;
    public GameObject styrofoamPrefab;
    public GameObject linePrefab;
    public GameObject pelletPrefab;

    [Header("Spawn Area")]
    [SerializeField] bool spawnInsideRegion = true;
    [SerializeField] float fallbackHalfWidth = 100f;
    [SerializeField] float fallbackZMin = 0f;
    [SerializeField] float fallbackZMax = 318.4f;
    [Range(0f, 1f)]
    [SerializeField] float underwaterSpawnChance = 0.35f;
    [SerializeField] float surfaceOffset = -0.75f;
    [SerializeField] float minDepthBelowSurface = 0.5f;
    [SerializeField] float maxDepthBelowSurface = 6f;

    [Header("Spawn Count")]
    [SerializeField] float spawnCountMultiplier = 1f;
    [SerializeField] bool spawnEachAssignedPrefabAtLeastOnce = true;

    [Header("Prefab Scale")]
    [SerializeField] float softPlasticScale = 1f;
    [SerializeField] float hardPlasticScale = 1f;
    [SerializeField] float styrofoamScale = 1f;
    [SerializeField] float lineScale = 1f;
    [SerializeField] float pelletScale = 1f;

    [Header("Collision")]
    [SerializeField] string spawnedTag = "Plastic";
    [SerializeField] Vector3 missingColliderSize = Vector3.one;

    OceanWavesStylised ocean;
    RegionManager regionManager;
    readonly List<GameObject> spawnedPlastics = new List<GameObject>();
    Coroutine fetchCoroutine;

    class PrefabOption
    {
        public GameObject prefab;
        public float scale;
    }

    void OnEnable()
    {
        RegionManager.OnRegionChanged += HandleRegionChanged;
    }

    void OnDisable()
    {
        RegionManager.OnRegionChanged -= HandleRegionChanged;
    }

    void Start()
    {
        EnsureReferences();

        if (regionManager != null && regionManager.CurrentIndex >= 0)
            regionIndex = regionManager.CurrentIndex + 1;

        FetchCurrentRegionPlastics();
    }

    void HandleRegionChanged(RegionDefinition region)
    {
        EnsureReferences();

        if (regionManager != null && regionManager.CurrentIndex >= 0)
            regionIndex = regionManager.CurrentIndex + 1;

        ClearSpawnedPlastics();
        FetchCurrentRegionPlastics();
    }

    void EnsureReferences()
    {
        if (ocean == null)
            ocean = FindObjectOfType<OceanWavesStylised>();

        if (regionManager == null)
            regionManager = FindObjectOfType<RegionManager>();
    }

    void FetchCurrentRegionPlastics()
    {
        if (fetchCoroutine != null)
            StopCoroutine(fetchCoroutine);

        fetchCoroutine = StartCoroutine(GetPlasticData());
    }

    IEnumerator GetPlasticData()
    {
        string url = $"{backendUrl}?region={regionIndex}";
        using UnityWebRequest webRequest = UnityWebRequest.Get(url);
        yield return webRequest.SendWebRequest();

        if (webRequest.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"[DisplayPlastics] Backend request failed: {webRequest.error}");
            fetchCoroutine = null;
            yield break;
        }

        PlasticResponse response = JsonUtility.FromJson<PlasticResponse>(webRequest.downloadHandler.text);
        if (response == null || response.items == null || response.items.Length == 0)
        {
            Debug.LogWarning("[DisplayPlastics] No plastics returned from backend.");
            fetchCoroutine = null;
            yield break;
        }

        SpawnPlastics(response.items);
        fetchCoroutine = null;
    }

    void SpawnPlastics(PlasticItem[] items)
    {
        List<PrefabOption> prefabOptions = GetPrefabOptions();
        if (prefabOptions.Count == 0)
        {
            Debug.LogWarning("[DisplayPlastics] No plastic prefabs assigned.");
            return;
        }

        int spawnCount = Mathf.CeilToInt(items.Length * Mathf.Max(0f, spawnCountMultiplier));

        for (int i = 0; i < spawnCount; i++)
        {
            PrefabOption option = GetPrefabForSpawn(prefabOptions, i);
            SpawnPlastic(option);
        }

        Debug.Log($"[DisplayPlastics] Spawned {spawnCount} plastics from {items.Length} backend items.");
    }

    PrefabOption GetPrefabForSpawn(List<PrefabOption> options, int spawnIndex)
    {
        if (spawnEachAssignedPrefabAtLeastOnce && spawnIndex < options.Count)
            return options[spawnIndex];

        return options[UnityEngine.Random.Range(0, options.Count)];
    }

    void SpawnPlastic(PrefabOption option)
    {
        bool spawnedUnderwater;
        float depthBelowSurface;
        GameObject plastic = Instantiate(option.prefab, GetRandomSpawnPosition(out spawnedUnderwater, out depthBelowSurface), GetRandomRotation(), transform);
        plastic.transform.localScale = Vector3.Scale(plastic.transform.localScale, Vector3.one * Mathf.Max(0.01f, option.scale));

        ApplyTagRecursive(plastic.transform);
        BoxCollider boxCollider = plastic.AddComponent<BoxCollider>();
        boxCollider.size = missingColliderSize;
        boxCollider.isTrigger = true;

        PlasticDrift drift = plastic.AddComponent<PlasticDrift>();
        drift.Init(ocean, spawnedUnderwater, surfaceOffset, depthBelowSurface);

        spawnedPlastics.Add(plastic);
    }

    void ClearSpawnedPlastics()
    {
        for (int i = spawnedPlastics.Count - 1; i >= 0; i--)
        {
            if (spawnedPlastics[i] != null)
                Destroy(spawnedPlastics[i]);
        }

        spawnedPlastics.Clear();
    }

    List<PrefabOption> GetPrefabOptions()
    {
        List<PrefabOption> options = new List<PrefabOption>();

        AddPrefabOption(options, softPlasticPrefab, softPlasticScale);
        AddPrefabOption(options, hardPlasticPrefab, hardPlasticScale);
        AddPrefabOption(options, styrofoamPrefab, styrofoamScale);
        AddPrefabOption(options, linePrefab, lineScale);
        AddPrefabOption(options, pelletPrefab, pelletScale);

        return options;
    }

    void AddPrefabOption(List<PrefabOption> options, GameObject prefab, float scale)
    {
        if (prefab == null)
            return;

        options.Add(new PrefabOption
        {
            prefab = prefab,
            scale = scale
        });
    }

    Vector3 GetRandomSpawnPosition(out bool spawnedUnderwater, out float depthBelowSurface)
    {
        float halfWidth = fallbackHalfWidth;
        float zMin = fallbackZMin;
        float zMax = fallbackZMax;

        if (spawnInsideRegion && regionManager != null)
        {
            halfWidth = regionManager.regionHalfWidth;
            float regionStartZ = Mathf.Max(0, regionIndex - 1) * regionManager.regionLength;
            zMin = regionStartZ;
            zMax = regionStartZ + regionManager.regionLength;
        }

        float x = UnityEngine.Random.Range(-halfWidth, halfWidth);
        float z = UnityEngine.Random.Range(zMin, zMax);
        float surfaceY = ocean != null ? ocean.transform.position.y + ocean.SampleHeight(x, z, Time.time * ocean.speed) : 0f;

        spawnedUnderwater = UnityEngine.Random.value < underwaterSpawnChance;
        if (!spawnedUnderwater)
        {
            depthBelowSurface = 0f;
            return new Vector3(x, surfaceY + surfaceOffset, z);
        }

        depthBelowSurface = UnityEngine.Random.Range(Mathf.Max(0f, minDepthBelowSurface), Mathf.Max(minDepthBelowSurface, maxDepthBelowSurface));
        return new Vector3(x, surfaceY - depthBelowSurface, z);
    }

    Quaternion GetRandomRotation()
    {
        return Quaternion.Euler(
            UnityEngine.Random.Range(-10f, 10f),
            UnityEngine.Random.Range(0f, 360f),
            UnityEngine.Random.Range(-10f, 10f));
    }

    void ApplyTagRecursive(Transform root)
    {
        root.gameObject.tag = spawnedTag;

        for (int i = 0; i < root.childCount; i++)
            ApplyTagRecursive(root.GetChild(i));
    }
}
