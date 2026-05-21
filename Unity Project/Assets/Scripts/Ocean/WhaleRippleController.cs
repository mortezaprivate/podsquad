/* converts distortion level into ripple parameters  (radius, wobble, and fragmentation) */
using UnityEngine;

public class WhaleRippleController : MonoBehaviour
{
    public static WhaleRippleController Instance { get; private set; }

    [Header("Preview Only")]
    [Range(0f, 1f)]
    [SerializeField] private float previewDistortionLevel;

    // reads the distortion level from game state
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

    // how far the ripple ring expands before fading out
    public float RippleMaxRadius
    {
        get
        {
            return Mathf.Lerp(32f, 11f, DistortionLevel);
        }
    }

    // noise offset on ring vertices
    public float DistortionStrength
    {
        get
        {
            return Mathf.Lerp(0f, 0.9f, DistortionLevel);
        }
    }

    // how much of the ring arc gets chopped into gaps
    public float Fragmentation
    {
        get
        {
            return Mathf.Lerp(0f, 0.5f, DistortionLevel);
        }
    }

    // how long a single ripple takes to expand
    public float RippleDuration
    {
        get
        {
            return Mathf.Lerp(3.0f, 2.0f, DistortionLevel);
        }
    }

    private void Awake()
    {
        // singleton setup as only one ripple controller should exist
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
        // mirror live distortion value into the inspector to see
        previewDistortionLevel = DistortionLevel;
    }
}
