using System;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
public class RegionManager : MonoBehaviour
{
    public static RegionManager Instance { get; private set; }

    [Header("Global Region Size — change here to resize all regions at once")]
    [Tooltip("Half-width of each region in world X (full width = 2 × this value)")]
    public float regionHalfWidth = 100f;

    [Tooltip("Length of each region along Z (also drives WhaleBounds, triggers, and LOD distances)")]
    public float regionLength = 318.4f;

    [Tooltip("Assign Region_1 through Region_5 ScriptableObjects in order")]
    public RegionDefinition[] regions = new RegionDefinition[5];

    [Tooltip("Assign the corresponding Region_1–5 root GameObjects in order")]
    public GameObject[] regionObjects = new GameObject[5];

    public RegionDefinition CurrentRegion { get; private set; }
    public int CurrentIndex { get; private set; } = -1;

    public static event Action<RegionDefinition> OnRegionChanged;

    // ─────────────────────────────────────────────────────────────────────

    void Awake()
    {
        if (Application.isPlaying)
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }
    }

    void Start()
    {
        LayoutRegions();

        if (!Application.isPlaying) return;

        // Keep all region roots active — triggers and colliders must always be live.
        for (int i = 0; i < regionObjects.Length; i++)
            if (regionObjects[i] != null)
                regionObjects[i].SetActive(true);

        if (regions.Length > 0 && regions[0] != null)
            EnterRegion(0);
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        // Delay one frame so Unity has finished applying the inspector change.
        EditorApplication.delayCall += () =>
        {
            if (this == null) return;
            LayoutRegions();
        };
    }
#endif

    // ─────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Repositions every region root to i * regionLength along Z so the
    /// scene view always shows the real in-game layout with no overlap.
    /// </summary>
    public void LayoutRegions()
    {
        for (int i = 0; i < regionObjects.Length; i++)
        {
            var go = regionObjects[i];
            if (go == null) continue;

            Vector3 target = new Vector3(0f, 0f, i * regionLength);
            if (go.transform.position != target)
            {
#if UNITY_EDITOR
                if (!Application.isPlaying)
                    Undo.RecordObject(go.transform, "Layout Regions");
#endif
                go.transform.position = target;
#if UNITY_EDITOR
                if (!Application.isPlaying)
                    EditorUtility.SetDirty(go);
#endif
            }

            // Keep the GameObject name in sync so hierarchy labels are clear.
            string def = (regions != null && i < regions.Length && regions[i] != null)
                ? regions[i].displayName
                : $"Region {i + 1}";
            string expectedName = $"Region_{i + 1} — {def}  (Z {i * regionLength:F0}–{(i + 1) * regionLength:F0})";
            if (go.name != expectedName)
            {
#if UNITY_EDITOR
                if (!Application.isPlaying)
                    Undo.RecordObject(go, "Layout Regions");
#endif
                go.name = expectedName;
            }
        }
    }

    // ─────────────────────────────────────────────────────────────────────

    public void EnterRegion(int index)
    {
        if (index < 0 || index >= regions.Length) return;
        if (regions[index] == null) return;

        CurrentIndex  = index;
        CurrentRegion = regions[index];

        if (GameManager.Instance != null)
            GameManager.Instance.SetRegionByIndex(index);

        OnRegionChanged?.Invoke(CurrentRegion);
        Debug.Log($"[RegionManager] Entered {CurrentRegion.displayName}");
    }
}
