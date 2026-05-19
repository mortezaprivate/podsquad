using UnityEngine;

public class RockSpawner : MonoBehaviour
{
    [Header("Prefabs")]
    [Tooltip("Smaller rock prefab (used for NSW Coast)")]
    public GameObject rock1Prefab;

    [Tooltip("Larger rock prefab (used for Bass Strait and Southern Ocean)")]
    public GameObject rock3Prefab;

    [Header("Embed")]
    [Tooltip("How far below the seabed surface to sink rock bases (prevents floating)")]
    public float embedDepth = 0.5f;

    [Header("NSW Coast (Z 1038–2076) — normal rocks")]
    public int   whitsundaysCount    = 200;
    public float whitsundaysScaleMin = 0.6f;
    public float whitsundaysScaleMax = 1.2f;

    [Header("Bass Strait (Z 2076–3113) — bigger rocks")]
    public int   nswCount    = 300;
    public float nswScaleMin = 1.4f;
    public float nswScaleMax = 2.4f;

    [Header("Southern Ocean (Z 3113–4151) — biggest rocks")]
    public int   bassCount    = 200;
    public float bassScaleMin = 2.6f;
    public float bassScaleMax = 4.0f;

    [Tooltip("Extra uniform scale multiplier applied only to Southern Ocean rocks")]
    public float bassScaleMultiplier = 1.8f;

    void Start()
    {
        var seabed = FindObjectOfType<OceanSeabed>();
        if (seabed == null)
        {
            Debug.LogError("[RockSpawner] No OceanSeabed found in scene.");
            return;
        }

        var mgr = FindObjectOfType<RegionManager>();
        if (mgr == null)
        {
            Debug.LogError("[RockSpawner] No RegionManager found in scene.");
            return;
        }

        if (rock1Prefab == null || rock3Prefab == null)
        {
            Debug.LogError("[RockSpawner] Rock prefabs are not assigned.");
            return;
        }

        float hw = mgr.regionHalfWidth;

        SpawnRegion(rock1Prefab, whitsundaysCount, 1038f, 2076f,
                    whitsundaysScaleMin, whitsundaysScaleMax, 1f,
                    hw, seabed, "NSWCoast");

        SpawnRegion(rock3Prefab, nswCount, 2076f, 3113f,
                    nswScaleMin, nswScaleMax, 1f,
                    hw, seabed, "BassStrait");

        SpawnRegion(rock3Prefab, bassCount, 3113f, 4151f,
                    bassScaleMin, bassScaleMax, bassScaleMultiplier,
                    hw, seabed, "SouthernOcean");
    }

    void SpawnRegion(GameObject prefab, int count, float zStart, float zEnd,
                     float scaleMin, float scaleMax, float scaleMultiplier,
                     float hw, OceanSeabed seabed, string regionLabel)
    {
        for (int i = 0; i < count; i++)
        {
            float x     = Random.Range(-hw, hw);
            float z     = Random.Range(zStart, zEnd);
            float scale = Random.Range(scaleMin, scaleMax) * scaleMultiplier;

            // Sample seabed at the rock's actual X,Z and at 4 footprint edges.
            // Take the highest Y so the rock always rests on the tallest nearby surface.
            float radius = scale * 0.5f;
            float y = seabed.SampleDepth(x, z);
            y = Mathf.Max(y, seabed.SampleDepth(x + radius, z));
            y = Mathf.Max(y, seabed.SampleDepth(x - radius, z));
            y = Mathf.Max(y, seabed.SampleDepth(x, z + radius));
            y = Mathf.Max(y, seabed.SampleDepth(x, z - radius));

            y -= embedDepth;

            Vector3    pos = new Vector3(x, y, z);
            Quaternion rot = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            GameObject rock = Instantiate(prefab, pos, rot, transform);
            rock.name = $"{regionLabel}_{prefab.name}_{i}";
            rock.transform.localScale = Vector3.one * scale;
        }
    }
}
