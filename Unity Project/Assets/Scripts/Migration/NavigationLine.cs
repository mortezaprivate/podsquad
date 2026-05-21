using UnityEngine;

// Draws the visible navigation line ahead of the player using points from MigrationPath.
[RequireComponent(typeof(LineRenderer))]
public class NavigationLine : MonoBehaviour
{
    [Header("References")]
    public MigrationPath path;

    [Header("Display")]
    public int pointCount = 40;
    public float lookAheadDistance = 0.1f; // in progress units (0-1)
    public float depthBelowSurface = 2f;

    [Header("Fade")]
    public float visibility = 1f;
    public float fadeSpeed = 3f;

    [Header("Colour")]
    public Gradient lineGradient;

    LineRenderer lr;
    float targetVisibility = 1f;

    void Awake()
    {
        lr = GetComponent<LineRenderer>();
        lr.positionCount = pointCount;

        // Encounters can publish this event to fade the navigation line.
        EventBus.Subscribe<NavLineVisibilityEvent>(OnVisibilityChanged);
    }

    void OnDestroy()
    {
        EventBus.Unsubscribe<NavLineVisibilityEvent>(OnVisibilityChanged);
    }

    void OnVisibilityChanged(NavLineVisibilityEvent e)
    {
        // Store the target and let Update fade toward it smoothly.
        targetVisibility = e.visibility;
    }

    void Update()
    {
        if (path == null) return;

        // Smooth fade.
        visibility = Mathf.Lerp(visibility, targetVisibility, fadeSpeed * Time.deltaTime);

        // Get current player progress.
        float currentProgress = GameManager.Instance?.migrationProgress ?? 0f;

        // Sample points ahead of the player.
        for (int i = 0; i < pointCount; i++)
        {
            float t = currentProgress + (lookAheadDistance * i / pointCount);
            Vector3 pos = path.GetPositionAtProgress(t);
            pos.y -= depthBelowSurface;
            lr.SetPosition(i, pos);
        }

        // Apply visibility to alpha.
        var startColor = lr.startColor;
        var endColor = lr.endColor;
        startColor.a = visibility * 0.8f;
        endColor.a = visibility * 0.2f;
        lr.startColor = startColor;
        lr.endColor = endColor;
    }
}
