using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/* Displays a red screen flash pulse when the player takes sonar or rig damage. */
public class SonarDamageScreenFlash : MonoBehaviour
{
    // Image used for the screen flash overlay.
    public Image flashImage;

    [Header("Pulse Settings")]

    // Total duration of the flash pulse.
    public float pulseDuration = 0.35f;

    // Maximum opacity of the flash.
    public float maxAlpha = 0.45f;

    // Active pulse coroutine.
    private Coroutine pulseRoutine;

    /* Finds the flash image and initializes it as transparent. */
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

    /* Starts a screen flash pulse based on damage severity. */
    public void Pulse(float severity)
    {
        severity = Mathf.Clamp01(severity);

        Debug.Log($"Sonar damage flash pulse called. Severity: {severity:F2}");

        if (flashImage == null)
        {
            Debug.LogWarning("Cannot pulse sonar damage flash because flashImage is null.");
            return;
        }

        // Restart any active pulse before starting a new one.
        if (pulseRoutine != null)
            StopCoroutine(pulseRoutine);

        pulseRoutine = StartCoroutine(DoPulse(severity));
    }

    /* Performs the flash rise and fade animation. */
    private IEnumerator DoPulse(float severity)
    {
        float targetAlpha = Mathf.Lerp(0.15f, maxAlpha, severity);

        float riseDuration = pulseDuration * 0.35f;
        float fadeDuration = pulseDuration * 0.65f;

        float elapsed = 0f;

        // Fade in to target alpha.
        while (elapsed < riseDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / riseDuration;

            SetAlpha(Mathf.Lerp(0f, targetAlpha, t));

            yield return null;
        }

        elapsed = 0f;

        // Fade out back to transparent.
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

    /* Sets the flash image colour and alpha. */
    private void SetAlpha(float alpha)
    {
        if (flashImage == null)
            return;

        Color c = flashImage.color;

        // Force red colour while preserving the provided alpha value.
        c.r = 1f;
        c.g = 0f;
        c.b = 0f;
        c.a = alpha;

        flashImage.color = c;
    }
}