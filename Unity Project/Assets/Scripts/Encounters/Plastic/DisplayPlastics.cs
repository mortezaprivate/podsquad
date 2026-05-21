using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

public class DisplayPlastics : MonoBehaviour
{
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

    [Header("Prefab Scale")]
    [SerializeField] float softPlasticScale = 1f;
    [SerializeField] float hardPlasticScale = 1f;
    [SerializeField] float styrofoamScale = 1f;
    [SerializeField] float lineScale = 1f;
    [SerializeField] float pelletScale = 1f;

    [Header("Collision")]
    [SerializeField] string spawnedTag = "Plastic";

    [Serializable]
    class PlasticResponse
    {
        public PlasticItem[] items;
    }

    [Serializable]
    class PlasticItem { }

    OceanWavesStylised ocean;
    RegionManager regionManager;
    readonly List<GameObject> spawnedPlastics = new List<GameObject>();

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

    }

    /* Handles region changes */
    void HandleRegionChanged(RegionDefinition region)
    {
        EnsureReferences();

        if (regionManager != null && regionManager.CurrentIndex >= 0)
            regionIndex = regionManager.CurrentIndex + 1;

        ClearSpawnedPlastics();
        FetchCurrentRegionPlastics();
    }

    /* Ensures the ocean and regions exist */
    void EnsureReferences()
    {
        if (ocean == null)
            ocean = FindObjectOfType<OceanWavesStylised>();

        if (regionManager == null)
            regionManager = FindObjectOfType<RegionManager>();
    }

    /* Calls main function at the current region */
    void FetchCurrentRegionPlastics()
    {
        StartCoroutine(GetPlasticData());
    }

    /* Obtain the live data from the backend */
    IEnumerator GetPlasticData()
    {
        // Send a request to the backend
        string url = $"{backendUrl}?region={regionIndex}";
        using UnityWebRequest webRequest = UnityWebRequest.Get(url);
        yield return webRequest.SendWebRequest();

        // If request was successful
        if (webRequest.result == UnityWebRequest.Result.Success)
        {
            PlasticResponse response = JsonUtility.FromJson<PlasticResponse>(webRequest.downloadHandler.text);
            SpawnPlastics(response.items);

        } else
        {
            Debug.LogError($"Error: {webRequest.error}");
        }
    }

    /* Handles spawning the plastics based on the data */
    void SpawnPlastics(PlasticItem[] items)
    {
        List<PrefabOption> prefabOptions = GetPrefabOptions();

        int spawnCount = Mathf.CeilToInt(items.Length * Mathf.Max(0f, spawnCountMultiplier));

        // Selects a plastic at random to spawn
        for (int i = 0; i < spawnCount; i++)
        {
            PrefabOption option = prefabOptions[UnityEngine.Random.Range(0, prefabOptions.Count)];
            SpawnPlastic(option);
        }

        Debug.Log($"[DisplayPlastics] Spawned {spawnCount} plastics from {items.Length} database items.");
    }

    /* Constructs the plastic to be spawned */
    void SpawnPlastic(PrefabOption option)
    {
        bool spawnedUnderwater;
        float depthBelowSurface;

        // Determine the position and rotation
        GameObject plastic = Instantiate(option.prefab, GetRandomSpawnPosition(out spawnedUnderwater, out depthBelowSurface), GetRandomRotation(), transform);
        plastic.transform.localScale = Vector3.Scale(plastic.transform.localScale, Vector3.one * Mathf.Max(0.01f, option.scale));

        // Add tag and boxcollider to help detect interaction
        ApplyTagRecursive(plastic.transform);
        BoxCollider boxCollider = plastic.AddComponent<BoxCollider>();

        // Add drift to the plastic
        PlasticDrift drift = plastic.AddComponent<PlasticDrift>();
        drift.Init(ocean, spawnedUnderwater, surfaceOffset, depthBelowSurface);

        spawnedPlastics.Add(plastic);
    }

    /* Clears plastic when leaving a region */
    void ClearSpawnedPlastics()
    {
        for (int i = spawnedPlastics.Count - 1; i >= 0; i--)
        {
            if (spawnedPlastics[i] != null)
                Destroy(spawnedPlastics[i]);
        }

        spawnedPlastics.Clear();
    }

    /* Get the prefab for the plastic */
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

    /* Add the prefab and scale to the object */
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

    /* Determines the position to spawn the plastic */
    Vector3 GetRandomSpawnPosition(out bool spawnedUnderwater, out float depthBelowSurface)
    {
        GetSpawnBounds(out float halfWidth, out float zMin, out float zMax);
        float x = UnityEngine.Random.Range(-halfWidth, halfWidth);
        float y;
        float z = UnityEngine.Random.Range(zMin, zMax);
        float surfaceY = GetSurfaceY(x, z);

        spawnedUnderwater = UnityEngine.Random.value < underwaterSpawnChance;

        // Determines depth of plastic if underwater
        if (spawnedUnderwater)
        {
            depthBelowSurface = GetRandomDepthBelowSurface();
            y = surfaceY - depthBelowSurface;
        } else
        {
          depthBelowSurface = 0f;
          y = surfaceY + surfaceOffset;
        }

        return new Vector3(x, y, z);
    }

    /* Determines the bounds at which the plastics can spawn in */
    void GetSpawnBounds(out float halfWidth, out float zMin, out float zMax)
    {
        halfWidth = fallbackHalfWidth;
        zMin = fallbackZMin;
        zMax = fallbackZMax;

        if (!spawnInsideRegion || regionManager == null)
            return;

        halfWidth = regionManager.regionHalfWidth;
        float regionStartZ = Mathf.Max(0, regionIndex - 1) * regionManager.regionLength;
        zMin = regionStartZ;
        zMax = regionStartZ + regionManager.regionLength;
    }

    /* Obtain the coordinate of the ocean */
    float GetSurfaceY(float x, float z)
    {
        if (ocean == null)
            return 0f;

        return ocean.transform.position.y + ocean.SampleHeight(x, z, Time.time * ocean.speed);
    }

    /* Determines how far underwater the plastic can spawn */
    float GetRandomDepthBelowSurface()
    {
        float minDepth = Mathf.Max(0f, minDepthBelowSurface);
        float maxDepth = Mathf.Max(minDepth, maxDepthBelowSurface);
        return UnityEngine.Random.Range(minDepth, maxDepth);
    }

    /* Determines the rotation of the plastic object */
    Quaternion GetRandomRotation()
    {
        return Quaternion.Euler(
            UnityEngine.Random.Range(-10f, 10f),
            UnityEngine.Random.Range(0f, 360f),
            UnityEngine.Random.Range(-10f, 10f));
    }

    /* Applies the tag to the plastic object */
    void ApplyTagRecursive(Transform root)
    {
        root.gameObject.tag = spawnedTag;

        for (int i = 0; i < root.childCount; i++)
            ApplyTagRecursive(root.GetChild(i));
    }
}
