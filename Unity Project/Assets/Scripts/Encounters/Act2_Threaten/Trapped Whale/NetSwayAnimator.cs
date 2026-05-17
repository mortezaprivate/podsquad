using System.Collections;
using UnityEngine;

public class NetSwayAnimator : MonoBehaviour
{
    [Header("Sway")]
    public float swayAmount = 0.12f;
    public float swaySpeed = 0.9f;

    [Header("Vertical Ripple")]
    public float verticalSwayAmount = 0.08f;
    public float verticalSwaySpeed = 1.1f;

    [Header("Wave Variation")]
    public float waveSpacing = 0.7f;
    public float linePhaseOffset = 0.4f;

    private LineRenderer[] lines;
    private Vector3[][] originalPositions;

    IEnumerator Start()
    {
        // Wait one frame so procedural net scripts can build first.
        yield return null;

        CacheLinePositions();
    }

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

                float phase =
                    time * swaySpeed +
                    i * linePhaseOffset +
                    p * waveSpacing;

                float verticalPhase =
                    time * verticalSwaySpeed +
                    i * linePhaseOffset * 0.7f +
                    p * waveSpacing * 0.5f;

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
    public void RefreshLineCache()
    {
        CacheLinePositions();
    }
}