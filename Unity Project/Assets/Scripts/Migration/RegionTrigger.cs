using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Exit boundary for a region. When the player whale passes through it fires
/// RegionManager.EnterRegion(targetRegionIndex).
///
/// Position rule: always at the END of its parent region, i.e.
///   world Z = (parentRegionIndex + 1) * RegionManager.regionLength
/// This is derived from the parent GameObject's slot in RegionManager.regionObjects,
/// NOT from targetRegionIndex, so wrap-around triggers (targetRegionIndex=0) stay correct.
///
/// The BoxCollider is sized to span the full region width and water column depth.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(BoxCollider))]
public class RegionTrigger : MonoBehaviour
{
    [Tooltip("0-based index of the region this trigger leads INTO (0 = wrap back to start)")]
    public int targetRegionIndex;

    [Header("Auto-sizing (Y)")]
    [Tooltip("Extra height added above and below the ocean play volume.")]
    public float yPadding = 20f;

    // ─────────────────────────────────────────────────────────────────────────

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

    // ─────────────────────────────────────────────────────────────────────────

    public void AutoAlign()
    {
        var rm = RegionManager.Instance;
#if UNITY_EDITOR
        if (rm == null) rm = FindObjectOfType<RegionManager>();
#endif
        if (rm == null)
        {
            Debug.LogWarning($"[RegionTrigger] '{name}': RegionManager not found — keeping baked position.");
            return;
        }

        // Determine which region slot this trigger's parent belongs to.
        int parentIndex = ParentRegionIndex(rm);

        // The exit trigger sits at the END of its parent region.
        // parentIndex 0 → Z = 1 * regionLength, parentIndex 4 → Z = 5 * regionLength.
        float worldZ = (parentIndex + 1) * rm.regionLength;

        Vector3 p = transform.position;
        if (!Mathf.Approximately(p.z, worldZ))
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
                Undo.RecordObject(transform, "AutoAlign RegionTrigger");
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

    // Returns the 0-based index of the nearest ancestor found in rm.regionObjects.
    // Falls back to (targetRegionIndex - 1) if not parented to a known region.
    int ParentRegionIndex(RegionManager rm)
    {
        Transform t = transform.parent;
        while (t != null)
        {
            for (int i = 0; i < rm.regionObjects.Length; i++)
            {
                if (rm.regionObjects[i] != null && rm.regionObjects[i].transform == t)
                    return i;
            }
            t = t.parent;
        }

        // Fallback: infer from targetRegionIndex (entering region N means exiting region N-1).
        int inferred = targetRegionIndex - 1;
        if (inferred < 0) inferred = rm.regionObjects.Length - 1; // wrap-around
        Debug.LogWarning($"[RegionTrigger] '{name}': not parented to a known region — inferred parentIndex={inferred}");
        return inferred;
    }

    // ─────────────────────────────────────────────────────────────────────────

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        var rm = RegionManager.Instance;
        if (rm == null) return;

        if (IsFinalRegionWrapTrigger(rm))
        {
            CompleteMigration();
            return;
        }

        rm.EnterRegion(targetRegionIndex);
    }

    bool IsFinalRegionWrapTrigger(RegionManager rm)
    {
        return targetRegionIndex == 0 && ParentRegionIndex(rm) == rm.regionObjects.Length - 1;
    }

    void CompleteMigration()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.SetState(GameState.Victory);
        else
            SceneManager.LoadScene("VictoryScene");
    }
}
