using UnityEngine;

/// <summary>
/// Spawns fish and sea creatures in specific regions.
/// Great Barrier Reef / Whitsundays: ClownFish, DoryFish, Turtle
/// NSW Coast: TunaFish
/// Bass Strait: BrownFish
/// Southern Ocean: Jellyfish
/// Fish are kept between 10f above seabed and 20f below surface.
/// </summary>
public class FishSpawner : MonoBehaviour
{
    [Header("Reef / Whitsundays (Z 0–2076)")]
    public GameObject clownFishPrefab;
    public GameObject doryFishPrefab;
    public GameObject turtlePrefab;
    public int reefCount = 500;

    [Header("NSW Coast (Z 2076–3113)")]
    public GameObject tunaFishPrefab;
    public int nswCount = 300;

    [Header("Bass Strait (Z 3113–4151)")]
    public GameObject brownFishPrefab;
    public int bassCount = 300;

    [Header("Southern Ocean (Z 4151+)")]
    public GameObject jellyfishPrefab;
    public int southernCount = 300;

    [Header("Depth Limits")]
    [Tooltip("Fish will not spawn below this Y (above seabed floor)")]
    public float minYAboveSeabed = 10f;

    [Tooltip("Fish will not spawn above this Y (below ocean surface)")]
    public float maxY = -20f;

    [Tooltip("Ray origin height — must be above the water surface")]
    public float rayOriginY = 50f;

    void Start()
    {
        var seabed = FindObjectOfType<OceanSeabed>();
        var mgr    = FindObjectOfType<RegionManager>();

        if (seabed == null) { Debug.LogError("[FishSpawner] No OceanSeabed found."); return; }
        if (mgr    == null) { Debug.LogError("[FishSpawner] No RegionManager found."); return; }

        float hw         = mgr.regionHalfWidth;
        float southernZ  = mgr.regionLength * 5f; // adjust multiplier to match your world end

        // Reef + Whitsundays — clownfish, dory, turtle mixed
        GameObject[] reefPrefabs = new GameObject[] { clownFishPrefab, doryFishPrefab, turtlePrefab };
        SpawnRegion(reefPrefabs,                   reefCount,    0f,     2076f,  hw, seabed, "Reef");

        // NSW Coast — tuna only
        SpawnRegion(new[] { tunaFishPrefab },      nswCount,     2076f,  3113f,  hw, seabed, "NSW");

        // Bass Strait — brown fish only
        SpawnRegion(new[] { brownFishPrefab },     bassCount,    3113f,  4151f,  hw, seabed, "Bass");

        // Southern Ocean — jellyfish only
        SpawnRegion(new[] { jellyfishPrefab },     southernCount, 4151f, southernZ, hw, seabed, "Southern");
    }

    void SpawnRegion(GameObject[] prefabs, int count, float zStart, float zEnd,
                     float hw, OceanSeabed seabed, string regionLabel)
    {
        for (int i = 0; i < count; i++)
        {
            // Skip if any prefab in this region is unassigned
            bool anyNull = false;
            foreach (var p in prefabs) if (p == null) { anyNull = true; break; }
            if (anyNull) { Debug.LogWarning($"[FishSpawner] A prefab in {regionLabel} is not assigned."); return; }

            float x = Random.Range(-hw, hw);
            float z = Random.Range(zStart, zEnd);

            // Get seabed Y at this X,Z
            float seabedY = seabed.SampleDepth(x, z);

            // Fish swim somewhere between just above the seabed and 20m below surface
            float minY = seabedY + minYAboveSeabed;
            float spawnY = Random.Range(minY, maxY);

            // If the seabed is so deep that minY is still below maxY, clamp to maxY
            if (spawnY > maxY) spawnY = maxY;

            // Skip if seabed is shallower than maxY (e.g. above -20) — nowhere valid to spawn
            if (minY >= maxY)
            {
                i--; // retry this fish
                continue;
            }

            Vector3    pos    = new Vector3(x, spawnY, z);
            Quaternion rot    = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            GameObject prefab = prefabs[Random.Range(0, prefabs.Length)];

            GameObject fish = Instantiate(prefab, pos, rot, transform);
            fish.name = $"{regionLabel}_{prefab.name}_{i}";

            // Scale down reef creatures to half size
            if (regionLabel == "Reef")
                fish.transform.localScale = Vector3.one * 0.5f;
        }
    }
}
