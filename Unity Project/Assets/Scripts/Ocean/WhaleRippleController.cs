using UnityEngine;

/* Converts distortion level into ripple radius, wobble, fragmentation, and timing values. */
public class WhaleRippleController : MonoBehaviour
{
    // Singleton instance for global access.
    public static WhaleRippleController Instance { get; private set; }

    [Header("Preview Only")]

    // Inspector preview of the current distortion level.
    [Range(0f, 1f)]
    [SerializeField] private float previewDistortionLevel;

    /* Reads the current distortion level from the game environment state. */
    public float DistortionLevel
    {
        get
        {
            if (GameManager.Instance == null || GameManager.Instance.environment == null)
            {
                return 0f;
            }

            return GameManager.Instance.environment.DistortionLevel;
        }
    }

    /* Calculates how far the ripple expands before fading. */
    public float RippleMaxRadius
    {
        get
        {
            return Mathf.Lerp(32f, 11f, DistortionLevel);
        }
    }

    /* Calculates the noise offset applied to ripple vertices. */
    public float DistortionStrength
    {
        get
        {
            return Mathf.Lerp(0f, 0.9f, DistortionLevel);
        }
    }

    /* Calculates how much of the ripple arc is broken into gaps. */
    public float Fragmentation
    {
        get
        {
            return Mathf.Lerp(0f, 0.5f, DistortionLevel);
        }
    }

    /* Calculates how long each ripple takes to expand. */
    public float RippleDuration
    {
        get
        {
            return Mathf.Lerp(3.0f, 2.0f, DistortionLevel);
        }
    }

    /* Sets up the singleton instance. */
    private void Awake()
    {
        // Ensure only one ripple controller exists.
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        DontDestroyOnLoad(gameObject);
    }

    /* Updates the inspector preview value. */
    private void Update()
    {
        previewDistortionLevel = DistortionLevel;
    }
}