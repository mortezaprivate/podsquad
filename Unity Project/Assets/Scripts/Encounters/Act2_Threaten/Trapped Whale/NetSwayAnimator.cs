using System.Collections;
using UnityEngine;

/* Animates procedural net lines with subtle underwater sway and ripple motion. */
public class NetSwayAnimator : MonoBehaviour
{
    [Header("Sway")]

    // Horizontal sway strength.
    public float swayAmount = 0.12f;

    // Speed of the horizontal sway motion.
    public float swaySpeed = 0.9f;

    [Header("Vertical Ripple")]

    // Vertical ripple strength.
    public float verticalSwayAmount = 0.08f;

    // Speed of the vertical ripple motion.
    public float verticalSwaySpeed = 1.1f;

    [Header("Wave Variation")]

    // Spacing between wave offsets along each line.
    public float waveSpacing = 0.7f;

    // Phase offset between different net lines.
    public float linePhaseOffset = 0.4f;

    // Cached LineRenderer components from the net.
    private LineRenderer[] lines;

    // Original local positions for each point in each line.
    private Vector3[][] originalPositions;

    /* Waits for net generation before caching line positions. */
    IEnumerator Start()
    {
        // Wait one frame so procedural net scripts can build first.
        yield return null;

        CacheLinePositions();
    }

    /* Caches the starting positions of all net line points. */
    void CacheLinePositions()
    {
        lines = GetComponentsInChildren<LineRenderer>();

        originalPositions = new Vector3[lines.Length][];

        for (int i = 0; i < lines.Length; i++)
        {
            originalPositions[i] = new Vector3[lines[i].positionCount];

            for (int p = 0; p < lines[i].positionCount; p++)
            {
                originalPositions[i][p] = lines[i].GetPosition(p);
            }
        }
    }

    /* Applies animated sway offsets to cached line points every frame. */
    void Update()
    {
        if (lines == null || originalPositions == null)
            return;

        float time = Time.time;

        for (int i = 0; i < lines.Length; i++)
        {
            LineRenderer line = lines[i];

            if (line == null)
                continue;

            for (int p = 0; p < line.positionCount; p++)
            {
                Vector3 original = originalPositions[i][p];

                // Calculate horizontal wave phase for this line point.
                float phase =
                    time * swaySpeed +
                    i * linePhaseOffset +
                    p * waveSpacing;

                // Calculate vertical ripple phase for this line point.
                float verticalPhase =
                    time * verticalSwaySpeed +
                    i * linePhaseOffset * 0.7f +
                    p * waveSpacing * 0.5f;

                // Apply combined horizontal and vertical sway.
                Vector3 offset = new Vector3(
                    Mathf.Sin(phase) * swayAmount,
                    Mathf.Sin(verticalPhase) * verticalSwayAmount,
                    Mathf.Cos(phase * 0.8f) * swayAmount
                );

                line.SetPosition(p, original + offset);
            }
        }
    }

    [ContextMenu("Refresh Line Cache")]
    /* Refreshes cached line positions from the current net. */
    public void RefreshLineCache()
    {
        CacheLinePositions();
    }
}