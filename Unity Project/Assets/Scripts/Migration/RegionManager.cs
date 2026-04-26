using System;
using UnityEngine;

public class RegionManager : MonoBehaviour
{
    public static RegionManager Instance { get; private set; }

    [Tooltip("Assign Region_1 through Region_5 ScriptableObjects in order")]
    public RegionDefinition[] regions = new RegionDefinition[5];

    [Tooltip("Assign the corresponding Region_1–5 root GameObjects in order")]
    public GameObject[] regionObjects = new GameObject[5];

    public RegionDefinition CurrentRegion { get; private set; }
    public int CurrentIndex { get; private set; } = -1;

    public static event Action<RegionDefinition> OnRegionChanged;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        // Disable all regions upfront, then activate index 0
        for (int i = 0; i < regionObjects.Length; i++)
            if (regionObjects[i] != null)
                regionObjects[i].SetActive(false);

        if (regions.Length > 0 && regions[0] != null)
            EnterRegion(0);
    }

    public void EnterRegion(int index)
    {
        if (index < 0 || index >= regions.Length) return;
        if (regions[index] == null) return;

        // Deactivate previous region
        if (CurrentIndex >= 0 && CurrentIndex < regionObjects.Length)
            if (regionObjects[CurrentIndex] != null)
                regionObjects[CurrentIndex].SetActive(false);

        // Activate new region
        if (index < regionObjects.Length && regionObjects[index] != null)
            regionObjects[index].SetActive(true);

        CurrentIndex  = index;
        CurrentRegion = regions[index];

        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetRegionByIndex(index);
        }

        OnRegionChanged?.Invoke(CurrentRegion);
        Debug.Log($"[RegionManager] Entered {CurrentRegion.displayName}");
    }
}
