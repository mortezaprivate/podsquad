using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Placed at the END of Region 5 (the final region). When the player whale
/// enters this trigger it fires GameManager.SetState(Victory), ending the
/// migration successfully.
///
/// Positioned manually in the scene near the end of Region 5. Disables sibling
/// RegionTriggers to prevent the "Great Barrier Reef" title card from flashing
/// on screen.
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

        Vector3 p = transform.position;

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

        // Disable region transition triggers before loading the victory scene
        // so a same-frame wrap trigger cannot send the whale back to Region 1.
        DisableRegionTriggers();

        if (GameManager.Instance != null)
            GameManager.Instance.SetState(GameState.Victory);
        else
            SceneManager.LoadScene("VictoryScene");
    }

    void DisableRegionTriggers()
    {
        var triggers = FindObjectsByType<RegionTrigger>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        foreach (var trigger in triggers)
        {
            trigger.enabled = false;
            var col = trigger.GetComponent<Collider>();
            if (col != null) col.enabled = false;
            Debug.Log($"[MigrationCompleteTrigger] Disabled RegionTrigger '{trigger.name}'");
        }
    }
}
