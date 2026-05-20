using UnityEngine;

[RequireComponent(typeof(Camera))]
public class ScreenShakeProjection : MonoBehaviour
{
    public static ScreenShakeProjection Instance { get; private set; }

    [Header("Shake Settings")]
    [Tooltip("Screen-space shake strength. Start around 0.002 to 0.008.")]
    public float defaultIntensity = 0.004f;

    [Tooltip("How fast the vibration jitters.")]
    public float frequency = 45f;

    private Camera cam;
    private Matrix4x4 originalProjection;

    private float intensity;
    private float duration;
    private float timer;

    void Awake()
    {
        Instance = this;

        cam = GetComponent<Camera>();
        originalProjection = cam.projectionMatrix;
    }

    public void Shake(float newIntensity, float newDuration)
    {
        intensity = Mathf.Max(intensity, newIntensity);
        duration = Mathf.Max(0.01f, newDuration);
        timer = duration;
    }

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

        float fade = Mathf.Clamp01(timer / duration);

        Matrix4x4 projection = originalProjection;

        float t = Time.time * frequency;

        float xShake = Mathf.Sin(t * 1.37f) * intensity * fade;
        float yShake = Mathf.Sin(t * 1.91f) * intensity * fade;

        // These offset the rendered image without moving or rotating the camera object.
        projection.m02 += xShake;
        projection.m12 += yShake;

        cam.projectionMatrix = projection;

        if (timer <= 0f)
        {
            cam.projectionMatrix = originalProjection;
            intensity = 0f;
        }
    }

    void OnDisable()
    {
        if (cam != null)
            cam.projectionMatrix = originalProjection;
    }
}