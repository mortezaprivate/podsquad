using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class SonarDamageScreenFlash : MonoBehaviour
{
    public Image flashImage;

    [Header("Pulse Settings")]
    public float pulseDuration = 0.35f;
    public float maxAlpha = 0.45f;

    private Coroutine pulseRoutine;

    private void Awake()
    {
        if (flashImage == null)
            flashImage = GetComponent<Image>();

        if (flashImage == null)
            flashImage = GetComponentInChildren<Image>();

        if (flashImage == null)
        {
            Debug.LogWarning("SonarDamageScreenFlash could not find an Image.");
            return;
        }

        flashImage.raycastTarget = false;
        SetAlpha(0f);
    }

    public void Pulse(float severity)
    {
        severity = Mathf.Clamp01(severity);

        Debug.Log($"Sonar damage flash pulse called. Severity: {severity:F2}");

        if (flashImage == null)
        {
            Debug.LogWarning("Cannot pulse sonar damage flash because flashImage is null.");
            return;
        }

        if (pulseRoutine != null)
            StopCoroutine(pulseRoutine);

        pulseRoutine = StartCoroutine(DoPulse(severity));
    }

    private IEnumerator DoPulse(float severity)
    {
        float targetAlpha = Mathf.Lerp(0.15f, maxAlpha, severity);

        float riseDuration = pulseDuration * 0.35f;
        float fadeDuration = pulseDuration * 0.65f;

        float elapsed = 0f;

        while (elapsed < riseDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / riseDuration;

            SetAlpha(Mathf.Lerp(0f, targetAlpha, t));

            yield return null;
        }

        elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / fadeDuration;

            SetAlpha(Mathf.Lerp(targetAlpha, 0f, t));

            yield return null;
        }

        SetAlpha(0f);
        pulseRoutine = null;
    }

    private void SetAlpha(float alpha)
    {
        if (flashImage == null)
            return;

        Color c = flashImage.color;

        // Force it to be red, but preserve alpha from the pulse.
        c.r = 1f;
        c.g = 0f;
        c.b = 0f;
        c.a = alpha;

        flashImage.color = c;
    }
}