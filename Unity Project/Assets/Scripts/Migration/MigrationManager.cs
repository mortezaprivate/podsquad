using UnityEngine;

// Tracks the player's migration progress and swaps segment scenes when needed.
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

        // GameManager owns the player reference, so use it as the shared source of truth.
        var player = GameManager.Instance?.playerWhale;
        if (player == null) return;

        // Update progress based on the player's closest point on the migration spline.
        progress = path.GetClosestProgress(player.transform.position);

        // Check which segment range the current progress falls inside.
        for (int i = 0; i < segments.Length; i++)
        {
            if (progress >= segments[i].startProgress && progress < segments[i].endProgress)
            {
                if (i != currentSegmentIndex)
                    TransitionToSegment(i);
                break;
            }
        }

        // Mirror the progress into GameManager so UI and other systems can read it.
        if (GameManager.Instance != null)
            GameManager.Instance.migrationProgress = progress;
    }

    void TransitionToSegment(int newIndex)
    {
        // Unload the old additive scene before loading the new segment scene.
        if (currentSegmentIndex >= 0 && currentSegmentIndex < segments.Length)
        {
            var prev = segments[currentSegmentIndex];
            if (!string.IsNullOrEmpty(prev.sceneName))
                GameManager.Instance?.UnloadSegmentScene(prev.sceneName);
        }

        currentSegmentIndex = newIndex;
        var seg = segments[newIndex];

        // Load the new segment's additive scene if one has been set in the asset.
        if (!string.IsNullOrEmpty(seg.sceneName))
            GameManager.Instance?.LoadSegmentScene(seg.sceneName);

        // Tell GameManager that the migration act changed.
        GameManager.Instance?.AdvanceSegment(newIndex, seg.segmentName);
    }
}
