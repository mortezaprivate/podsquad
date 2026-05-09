using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Distance-based LOD for region content.
///
/// All region ROOT GameObjects stay permanently active (triggers must always be live).
/// Every child of a region root is streamed in/out by whale proximity — EXCEPT children
/// named "Boundaries" or "ExitTrigger" which are always kept active.
///
/// Designers: add content as children of Region_1 … Region_5 (not under
/// Boundaries or ExitTrigger) and it will automatically load/unload near the whale.
/// </summary>
public class OceanLODManager : MonoBehaviour
{
    [Header("Whale")]
    public Transform whale;

    [Header("Detail Waves (follows whale)")]
    public OceanWavesStylised detailWaves;

    [Header("Region Roots (Region_1 … Region_5 in order)")]
    public GameObject[] regionRoots = new GameObject[5];

    [Header("LOD Distances")]
    [Tooltip("Content activates when whale is within this Z distance of region centre")]
    public float loadDistance   = 220f;
    [Tooltip("Content deactivates beyond this distance (hysteresis prevents pop)")]
    public float unloadDistance = 280f;

    // Children that must never be deactivated (triggers / collider walls)
    static readonly HashSet<string> AlwaysActive = new HashSet<string>
        { "Boundaries", "ExitTrigger" };

    float[] _centresZ;

    void Start()
    {
        CacheRegionCentres();
        ActivateAllRegionRoots();
    }

    void Update()
    {
        if (whale == null) return;
        float wz = whale.position.z;

        for (int i = 0; i < regionRoots.Length; i++)
        {
            if (regionRoots[i] == null) continue;
            float dist = Mathf.Abs(wz - _centresZ[i]);
            bool load  = dist < loadDistance || (dist < unloadDistance && AnyContentActive(i));
            SetRegionContentActive(i, load);
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    void CacheRegionCentres()
    {
        float len = 159.2f;
        var bounds = whale != null ? whale.GetComponent<WhaleBounds>() : null;
        if (bounds != null) len = bounds.regionLength;

        _centresZ = new float[regionRoots.Length];
        for (int i = 0; i < regionRoots.Length; i++)
            _centresZ[i] = regionRoots[i] != null
                ? regionRoots[i].transform.position.z + len * 0.5f
                : i * len + len * 0.5f;
    }

    bool AnyContentActive(int i)
    {
        if (regionRoots[i] == null) return false;
        var t = regionRoots[i].transform;
        for (int c = 0; c < t.childCount; c++)
        {
            var child = t.GetChild(c);
            if (!AlwaysActive.Contains(child.name) && child.gameObject.activeSelf)
                return true;
        }
        return false;
    }

    void SetRegionContentActive(int i, bool active)
    {
        if (regionRoots[i] == null) return;
        var t = regionRoots[i].transform;
        for (int c = 0; c < t.childCount; c++)
        {
            var child = t.GetChild(c);
            if (AlwaysActive.Contains(child.name)) continue;
            if (child.gameObject.activeSelf != active)
                child.gameObject.SetActive(active);
        }
    }

    void ActivateAllRegionRoots()
    {
        foreach (var r in regionRoots)
            if (r != null && !r.activeSelf)
                r.SetActive(true);
    }
}
