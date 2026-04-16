using UnityEngine;

/// <summary>
/// Tracks the player's progress along the migration path.
/// Triggers segment transitions (loading/unloading additive scenes).
/// Updates the NavigationLine.
/// </summary>
public class MigrationManager : MonoBehaviour
{
    [Header("References")]
    public MigrationPath path;
    public MigrationSegment[] segments;

    [Header("State")]
    public float progress = 0f;   // 0 = GBR, 1 = Antarctica

    int currentSegmentIndex = -1;

    void Update()
    {
        if (path == null) return;

        var player = GameManager.Instance?.playerWhale;
        if (player == null) return;

        // Update progress based on player position along the spline
        progress = path.GetClosestProgress(player.transform.position);

        // Check for segment transitions
        for (int i = 0; i < segments.Length; i++)
        {
            if (progress >= segments[i].startProgress && progress < segments[i].endProgress)
            {
                if (i != currentSegmentIndex)
                    TransitionToSegment(i);
                break;
            }
        }

        // Update GameManager
        if (GameManager.Instance != null)
            GameManager.Instance.migrationProgress = progress;
    }

    void TransitionToSegment(int newIndex)
    {
        // Unload previous segment scene
        if (currentSegmentIndex >= 0 && currentSegmentIndex < segments.Length)
        {
            var prev = segments[currentSegmentIndex];
            if (!string.IsNullOrEmpty(prev.sceneName))
                GameManager.Instance?.UnloadSegmentScene(prev.sceneName);
        }

        currentSegmentIndex = newIndex;
        var seg = segments[newIndex];

        // Load new segment scene
        if (!string.IsNullOrEmpty(seg.sceneName))
            GameManager.Instance?.LoadSegmentScene(seg.sceneName);

        GameManager.Instance?.AdvanceSegment(newIndex, seg.segmentName);
    }
}
