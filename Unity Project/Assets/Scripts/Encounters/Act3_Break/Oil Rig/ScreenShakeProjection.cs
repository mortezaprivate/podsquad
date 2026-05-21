using UnityEngine;

[RequireComponent(typeof(Camera))]
/* Applies screen-space camera shake using projection matrix offsets. */
public class ScreenShakeProjection : MonoBehaviour
{
    // Singleton instance for global access.
    public static ScreenShakeProjection Instance { get; private set; }

    [Header("Shake Settings")]
    [Tooltip("Screen-space shake strength. Start around 0.002 to 0.008.")]

    // Default strength used for screen shake.
    public float defaultIntensity = 0.004f;

    [Tooltip("How fast the vibration jitters.")]

    // Frequency of the shake jitter.
    public float frequency = 45f;

    // Camera affected by the screen shake.
    private Camera cam;

    // Original projection matrix used to reset the camera.
    private Matrix4x4 originalProjection;

    // Current shake strength.
    private float intensity;

    // Current shake duration.
    private float duration;

    // Remaining shake time.
    private float timer;

    /* Caches the camera and original projection matrix. */
    void Awake()
    {
        Instance = this;

        cam = GetComponent<Camera>();
        originalProjection = cam.projectionMatrix;
    }

    /* Starts or strengthens a screen shake effect. */
    public void Shake(float newIntensity, float newDuration)
    {
        intensity = Mathf.Max(intensity, newIntensity);
        duration = Mathf.Max(0.01f, newDuration);
        timer = duration;
    }

    /* Applies projection-based shake after camera updates. */
    void LateUpdate()
    {
        if (cam == null)
            return;

        if (timer <= 0f)
        {
            cam.projectionMatrix = originalProjection;
            intensity = 0f;
            return;
        }

        timer -= Time.deltaTime;

        // Fade shake out over the remaining duration.
        float fade = Mathf.Clamp01(timer / duration);

        Matrix4x4 projection = originalProjection;

        float t = Time.time * frequency;

        // Calculate independent horizontal and vertical shake offsets.
        float xShake = Mathf.Sin(t * 1.37f) * intensity * fade;
        float yShake = Mathf.Sin(t * 1.91f) * intensity * fade;

        // Offset the rendered image without moving or rotating the camera object.
        projection.m02 += xShake;
        projection.m12 += yShake;

        cam.projectionMatrix = projection;

        if (timer <= 0f)
        {
            cam.projectionMatrix = originalProjection;
            intensity = 0f;
        }
    }

    /* Restores the original projection matrix when disabled. */
    void OnDisable()
    {
        if (cam != null)
            cam.projectionMatrix = originalProjection;
    }
}