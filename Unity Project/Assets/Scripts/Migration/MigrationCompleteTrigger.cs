using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Placed at the END of Region 5 (the final region). When the player whale
/// enters this trigger it fires GameManager.SetState(Victory), ending the
/// migration successfully.
///
/// Positioned slightly BEFORE the region boundary so it fires before any
/// wrap-around RegionTrigger, and disables sibling RegionTriggers to prevent
/// the "Great Barrier Reef" title card from flashing on screen.
///
/// Scene Setup:
///   Create a child GameObject under the Region 5 root, add this component.
///   The BoxCollider is sized automatically to span the full region cross-section.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(BoxCollider))]
public class MigrationCompleteTrigger : MonoBehaviour
{
    [Header("Auto-sizing (Y)")]
    [Tooltip("Extra height added above and below the ocean play volume.")]
    public float yPadding = 20f;

    [Header("Positioning")]
    [Tooltip("How many units BEFORE the region boundary to place this trigger. " +
             "Must be > 0 so this fires before any wrap-around RegionTrigger.")]
    public float offsetBeforeEnd = 10f;

    bool hasFired;

    // ─────────────────────────────────────────────────────────────────────

    void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    void Start()
    {
        AutoAlign();
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        EditorApplication.delayCall += () => { if (this) AutoAlign(); };
    }
#endif

    // ─────────────────────────────────────────────────────────────────────

    public void AutoAlign()
    {
        var rm = RegionManager.Instance;
#if UNITY_EDITOR
        if (rm == null) rm = FindObjectOfType<RegionManager>();
#endif
        if (rm == null)
        {
            Debug.LogWarning($"[MigrationCompleteTrigger] '{name}': RegionManager not found.");
            return;
        }

        // Position slightly BEFORE the end of the final region so this
        // trigger fires before any wrap-around RegionTrigger at the boundary.
        int lastIndex = rm.regions.Length - 1;
        float worldZ = (lastIndex + 1) * rm.regionLength - offsetBeforeEnd;

        Vector3 p = transform.position;
        if (!Mathf.Approximately(p.z, worldZ))
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
                Undo.RecordObject(transform, "AutoAlign MigrationCompleteTrigger");
#endif
            p.z = worldZ;
            transform.position = p;
        }

        // Size the BoxCollider to cover the full region cross-section.
        var wb = FindObjectOfType<WhaleBounds>();
        float fullWidth  = rm.regionHalfWidth * 2f;
        float yMin       = wb != null ? wb.yMin : -60f;
        float yMax       = wb != null ? wb.yMax :   5f;
        float fullHeight = (yMax - yMin) + yPadding * 2f;

        var bc = GetComponent<BoxCollider>();
        bc.size   = new Vector3(fullWidth, fullHeight, 1f);
        bc.center = new Vector3(0f, (yMin + yMax) * 0.5f - p.y, 0f);

#if UNITY_EDITOR
        if (!Application.isPlaying) EditorUtility.SetDirty(this);
#endif
    }

    // ─────────────────────────────────────────────────────────────────────

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (hasFired) return;  // prevent double-fire
        hasFired = true;

        Debug.Log("[MigrationCompleteTrigger] Player reached the end of the migration!");

        // Disable any RegionTrigger siblings in the same region root to
        // prevent a wrap-around from firing and flashing "Great Barrier Reef".
        DisableSiblingRegionTriggers();

        if (GameManager.Instance != null)
            GameManager.Instance.SetState(GameState.Victory);
    }

    void DisableSiblingRegionTriggers()
    {
        // Walk up to the region root (parent in RegionManager.regionObjects)
        // and disable every RegionTrigger found in children.
        Transform regionRoot = transform.parent;
        if (regionRoot == null) return;

        var triggers = regionRoot.GetComponentsInChildren<RegionTrigger>(true);
        foreach (var trigger in triggers)
        {
            trigger.enabled = false;
            var col = trigger.GetComponent<Collider>();
            if (col != null) col.enabled = false;
            Debug.Log($"[MigrationCompleteTrigger] Disabled RegionTrigger '{trigger.name}'");
        }
    }
}
