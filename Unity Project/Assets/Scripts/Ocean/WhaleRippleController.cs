
using UnityEngine;

// Converts the current environment distortion level into settings for whale-call ripples.
public class WhaleRippleController : MonoBehaviour
{
    public static WhaleRippleController Instance { get; private set; }

    [Header("Preview Only")]
    [Tooltip("Live distortion value read from GameStateManager. Do not edit here.")]
    [Range(0f, 1f)]
    [SerializeField] private float previewDistortionLevel;

    public float DistortionLevel
    {
        get
        {
            // If the GameManager is not ready, use calm/undistorted ripple values.
            if (GameManager.Instance == null || GameManager.Instance.environment == null)
            {
                return 0f;
            }

            return GameManager.Instance.environment.DistortionLevel;
        }
    }

    // ── Derived ripple parameters ──────────────────────────────────────────

    // How far the ring expands before fading (world units)
    public float RippleMaxRadius
    {
        get
        {
            return Mathf.Lerp(32f, 11f, DistortionLevel);
        }
    }

    // Perlin noise offset applied to each ring vertex.
    // 0 = perfectly smooth ring; 1 = maximum squiggle/distortion.
    public float DistortionStrength
    {
        get
        {
            return Mathf.Lerp(0f, 0.9f, DistortionLevel);
        }
    }

    // Proportion of the ring arc hidden as gaps.
    // 0 = full circle; 1 = almost fully broken.
    public float Fragmentation
    {
        get
        {
            return Mathf.Lerp(0f, 0.5f, DistortionLevel);
        }
    }

    // Seconds for a single ripple ring to finish expanding.
    public float RippleDuration
    {
        get
        {
            return Mathf.Lerp(3.0f, 2.0f, DistortionLevel);
        }
    }

    // ── Lifecycle ──────────────────────────────────────────────────────────

    private void Awake()
    {
        // Singleton pattern: other scripts can read WhaleRippleController.Instance.
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Update()
    {
        // Lets you see the live value in the Inspector during Play Mode.
        previewDistortionLevel = DistortionLevel;
    }
}
