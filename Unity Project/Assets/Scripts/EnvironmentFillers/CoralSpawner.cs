using UnityEngine;

/// <summary>
/// Spawns coral prefabs across the entire ocean floor, placing each piece at the
/// correct seabed depth by sampling OceanSeabed.SampleDepth at its world Z.
/// Bounds are read from RegionManager so they stay in sync with the global size controls.
/// </summary>
public class CoralSpawner : MonoBehaviour
{
    [Header("Prefabs")]
    public GameObject[] coralPrefabs;

    [Header("Coverage")]
    [Tooltip("Total number of coral pieces to spawn across the whole ocean floor")]
    public int count = 2000;

    [Tooltip("How far below the seabed surface to embed coral bases (prevents floating)")]
    public float embedDepth = 0.5f;

    [Tooltip("Random Y jitter applied on top of the seabed height")]
    public float yScatter = 0.3f;

    [Header("Z Range Override (0 = full world from RegionManager)")]
    public float zStart = 0f;
    public float zEnd   = 0f;

    void Start()
    {
        if (coralPrefabs == null || coralPrefabs.Length == 0) return;

        var seabed = FindObjectOfType<OceanSeabed>();
        var mgr    = FindObjectOfType<RegionManager>();

        float hw      = mgr != null ? mgr.regionHalfWidth : 100f;
        float worldZ0 = zStart;
        float worldZ1 = zEnd > 0f ? zEnd : (mgr != null ? mgr.regionLength * 5f : 1592f);

        for (int i = 0; i < count; i++)
        {
            float x = Random.Range(-hw, hw);
            float z = Random.Range(worldZ0, worldZ1);
            float y = seabed != null ? seabed.SampleDepth(z) : -40f;

            // Embed slightly into the floor then scatter slightly above
            y = y - embedDepth + Random.Range(0f, yScatter);

            Vector3 pos = new Vector3(x, y, z);

            // Random Y rotation so coral faces different directions
            Quaternion rot = Quaternion.Euler(-90f, Random.Range(0f, 360f), 0f);

            GameObject prefab = coralPrefabs[Random.Range(0, coralPrefabs.Length)];
            GameObject coral  = Instantiate(prefab, pos, rot, transform);
            coral.name        = prefab.name;
        }
    }
}
