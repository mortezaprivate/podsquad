using System.Collections;
using UnityEngine;

public class WhisperVisual : MonoBehaviour
{
    [Header("Shape")]
    public int ringCount = 3;
    public int pointsPerRing = 64;
    public float startRadius = 0.2f;
    public float endRadius = 2.2f;

    [Header("Animation")]
    public float duration = 1.1f;
    public float stagger = 0.18f;
    public float wiggleAmount = 0.04f;
    public float wiggleSpeed = 10f;

    [Header("Line")]
    public float lineWidth = 0.035f;
    public Material lineMaterial;

    private LineRenderer[] rings;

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

    void OnEnable()
    {
        StartCoroutine(Animate());
    }

    IEnumerator Animate()
    {
        float elapsed = 0f;

        while (elapsed < duration + stagger * ringCount)
        {
            elapsed += Time.deltaTime;

            for (int r = 0; r < rings.Length; r++)
            {
                float ringTime = elapsed - r * stagger;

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

    void DrawRing(LineRenderer ring, float radius, float alpha, int ringIndex)
    {
        ring.startColor = new Color(1f, 1f, 1f, alpha);
        ring.endColor = new Color(1f, 1f, 1f, alpha);

        for (int i = 0; i < pointsPerRing; i++)
        {
            float angle = i / (float)pointsPerRing * Mathf.PI * 2f;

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