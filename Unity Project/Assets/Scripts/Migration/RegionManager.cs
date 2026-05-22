using System;
using UnityEngine;
using UnityEngine.InputSystem;
#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
// Owns the ordered migration regions and handles region switching/layout.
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

    [Header("Development Teleport")]
    [Tooltip("In editor and development builds, number keys 1-5 teleport the player to that region.")]
    public bool enableDevelopmentTeleport = true;

    [Tooltip("Normalized Z position inside the destination region. 0 = start, 1 = end.")]
    [Range(0f, 1f)] public float developmentTeleportRegionOffset = 0.5f;

    public RegionDefinition CurrentRegion { get; private set; }
    public int CurrentIndex { get; private set; } = -1;

    public static event Action<RegionDefinition> OnRegionChanged;

    // ─────────────────────────────────────────────────────────────────────

    void Awake()
    {
        if (Application.isPlaying)
        {
            // Runtime singleton so other scripts can ask for current region data.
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

    void Update()
    {
        if (!Application.isPlaying || !DevelopmentTeleportEnabled())
            return;

        var keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        // Development region teleport is disabled for shipping builds.
        // if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) TeleportPlayerToRegion(0);
        // if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) TeleportPlayerToRegion(1);
        // if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) TeleportPlayerToRegion(2);
        // if (keyboard.digit4Key.wasPressedThisFrame || keyboard.numpad4Key.wasPressedThisFrame) TeleportPlayerToRegion(3);
        // if (keyboard.digit5Key.wasPressedThisFrame || keyboard.numpad5Key.wasPressedThisFrame) TeleportPlayerToRegion(4);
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

    // Repositions every region root so the scene view matches the real in-game layout.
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
            // This makes region roots easier to identify in the Unity hierarchy.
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

    public Vector3 GetRegionCenter(int index)
    {
        return GetRegionPosition(index, 0.5f);
    }

    public Vector3 GetRegionPosition(int index, float normalizedZ)
    {
        // normalizedZ lets callers ask for start/middle/end positions in a region.
        int regionCount = Mathf.Max(1, regions != null ? regions.Length : 0, regionObjects != null ? regionObjects.Length : 0);
        int clampedIndex = Mathf.Clamp(index, 0, regionCount - 1);
        float z = (clampedIndex + Mathf.Clamp01(normalizedZ)) * regionLength;
        return new Vector3(0f, 0f, z);
    }

    // ─────────────────────────────────────────────────────────────────────

    public void EnterRegion(int index)
    {
        if (index < 0 || index >= regions.Length) return;
        if (regions[index] == null) return;
        if (index == CurrentIndex) return;

        // Store current region, update GameManager, then notify listeners.
        CurrentIndex  = index;
        CurrentRegion = regions[index];

        if (GameManager.Instance != null)
            GameManager.Instance.SetRegionByIndex(index);

        OnRegionChanged?.Invoke(CurrentRegion);
        Debug.Log($"[RegionManager] Entered {CurrentRegion.displayName}");
    }

    bool DevelopmentTeleportEnabled()
    {
        if (!enableDevelopmentTeleport)
            return false;

        // Allow teleport in editor and development builds only.
#if UNITY_EDITOR
        return true;
#else
        return Debug.isDebugBuild;
#endif
    }

    void TeleportPlayerToRegion(int index)
    {
        if (index < 0 || index >= regions.Length || regions[index] == null)
            return;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            Debug.LogWarning("[RegionManager] Development teleport failed: no GameObject tagged Player found.");
            return;
        }

        EnterRegion(index);

        // Keep the player's current X/Y where sensible, but move Z into the chosen region.
        Vector3 destination = GetRegionPosition(index, developmentTeleportRegionOffset);
        Vector3 current = player.transform.position;
        destination.x = Mathf.Clamp(current.x, -regionHalfWidth, regionHalfWidth);
        destination.y = current.y;

        if (player.TryGetComponent(out Rigidbody rb))
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.position = destination;
        }
        else
        {
            player.transform.position = destination;
        }

        Debug.Log($"[RegionManager] Development teleport to {regions[index].displayName} ({index + 1}/5).");
    }
}
