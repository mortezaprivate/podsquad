using System.Collections;
using UnityEngine;

/* Displays expanding ripple rings for the baby whale whisper effect. */
public class WhisperVisual : MonoBehaviour
{
    [Header("Shape")]

    // Number of ripple rings used in the whisper visual.
    public int ringCount = 3;

    // Number of points used to draw each ring.
    public int pointsPerRing = 64;

    // Starting radius of each ripple ring.
    public float startRadius = 0.2f;

    // Final radius of each ripple ring.
    public float endRadius = 2.2f;

    [Header("Animation")]

    // Total time each ring takes to expand and fade.
    public float duration = 1.1f;

    // Delay between each ring starting.
    public float stagger = 0.18f;

    // Amount of wobble applied to each ring.
    public float wiggleAmount = 0.04f;

    // Speed of the ring wobble animation.
    public float wiggleSpeed = 10f;

    [Header("Line")]

    // Width of each ripple line.
    public float lineWidth = 0.035f;

    // Optional material used for the ripple lines.
    public Material lineMaterial;

    // Line renderers used for the ripple rings.
    private LineRenderer[] rings;

    /* Configures all ripple ring line renderers. */
    void Awake()
    {
        rings = GetComponentsInChildren<LineRenderer>();

        foreach (LineRenderer ring in rings)
        {
            ring.positionCount = pointsPerRing;
            ring.useWorldSpace = false;
            ring.loop = true;
            ring.startWidth = lineWidth;
            ring.endWidth = lineWidth;

            if (lineMaterial != null)
                ring.material = lineMaterial;

            ring.startColor = Color.white;
            ring.endColor = Color.white;
        }
    }

    /* Starts the whisper ripple animation when enabled. */
    void OnEnable()
    {
        StartCoroutine(Animate());
    }

    /* Expands and fades all whisper ripple rings over time. */
    IEnumerator Animate()
    {
        float elapsed = 0f;

        while (elapsed < duration + stagger * ringCount)
        {
            elapsed += Time.deltaTime;

            for (int r = 0; r < rings.Length; r++)
            {
                float ringTime = elapsed - r * stagger;

                // Hide rings until their staggered start time.
                if (ringTime < 0f)
                {
                    rings[r].enabled = false;
                    continue;
                }

                rings[r].enabled = true;

                float progress = Mathf.Clamp01(ringTime / duration);
                float radius = Mathf.Lerp(startRadius, endRadius, progress);

                float alpha = 1f - progress;

                DrawRing(rings[r], radius, alpha, r);
            }

            yield return null;
        }

        Destroy(gameObject);
    }

    /* Draws one animated whisper ripple ring. */
    void DrawRing(LineRenderer ring, float radius, float alpha, int ringIndex)
    {
        ring.startColor = new Color(1f, 1f, 1f, alpha);
        ring.endColor = new Color(1f, 1f, 1f, alpha);

        for (int i = 0; i < pointsPerRing; i++)
        {
            float angle = i / (float)pointsPerRing * Mathf.PI * 2f;

            // Add subtle wobble so the ring feels organic.
            float wiggle =
                Mathf.Sin(Time.time * wiggleSpeed + i * 0.35f + ringIndex) *
                wiggleAmount;

            Vector3 point = new Vector3(
                Mathf.Cos(angle) * (radius + wiggle),
                0f,
                Mathf.Sin(angle) * (radius + wiggle)
            );

            ring.SetPosition(i, point);
        }
    }
}