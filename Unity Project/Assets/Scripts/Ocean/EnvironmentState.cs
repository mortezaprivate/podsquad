using System;
using UnityEngine;

/// <summary>
/// Describes the physical quality of the ocean environment the whale is currently in.
/// Encounter controllers write to this. WhaleSingRipple reads this each time a call fires.
///
/// New entries here as more ocean zones are built.
/// For each new entry, add a matching case to the four switch properties below.
/// </summary>
public enum EnvironmentQuality
{
    /// <summary>
    /// Protected, undisturbed ocean waters.
    /// Call travels far; smooth, clean concentric rings at full range.
    /// </summary>
    ProtectedWaters,

    /// <summary>
    /// Warming or degraded ocean waters affected by human activity and noise pollution.
    /// Call is squiggly (Perlin distortion), broken into arcs, and short range.
    /// </summary>
    WarmingWaters
}

/// <summary>
/// Singleton that tracks the current ocean environment quality.
/// Encounter controllers call SetQuality() when the player enters/exits an encounter zone.
/// WhaleSingRipple and WhaleCall read the derived parameters each time a call is fired.
///
/// Scene Setup:
///   Add this component to the Bootstrap or GameManager GameObject.
///   It persists across scene loads via DontDestroyOnLoad.
/// </summary>
public class EnvironmentState : MonoBehaviour
{
    public static EnvironmentState Instance { get; private set; }

    [Header("Current Environment")]
    [Tooltip("Change at runtime (or in Inspector during Play Mode) to preview ripple behaviour.")]
    public EnvironmentQuality quality = EnvironmentQuality.ProtectedWaters;

    /// <summary>Fired whenever the environment quality changes.</summary>
    public event Action<EnvironmentQuality> OnQualityChanged;

    // ── Derived ripple parameters ──────────────────────────────────────────

    /// <summary>How far the ring expands before fading (world units).</summary>
    public float RippleMaxRadius => quality switch
    {
        EnvironmentQuality.ProtectedWaters => 32f,
        EnvironmentQuality.WarmingWaters   => 11f,
        _                                  => 20f
    };

    /// <summary>
    /// Perlin noise offset applied to each ring vertex.
    /// 0 = perfectly smooth ring; 1 = maximum squiggle/distortion.
    /// </summary>
    public float DistortionStrength => quality switch
    {
        EnvironmentQuality.ProtectedWaters => 0f,
        EnvironmentQuality.WarmingWaters   => 0.9f,
        _                                  => 0f
    };

    /// <summary>
    /// Proportion of the ring arc hidden as gaps.
    /// 0 = full circle; 1 = almost fully broken.
    /// </summary>
    public float Fragmentation => quality switch
    {
        EnvironmentQuality.ProtectedWaters => 0f,
        EnvironmentQuality.WarmingWaters   => 0.5f,
        _                                  => 0f
    };

    /// <summary>Seconds for a single ripple ring to finish expanding.</summary>
    public float RippleDuration => quality switch
    {
        EnvironmentQuality.ProtectedWaters => 3.0f,
        EnvironmentQuality.WarmingWaters   => 2.0f,
        _                                  => 2.5f
    };

    // ── Lifecycle ──────────────────────────────────────────────────────────

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // ── Public API ─────────────────────────────────────────────────────────

    /// <summary>
    /// Called by encounter controllers to switch environment state.
    /// Example (entering shipping lane):
    ///   EnvironmentState.Instance.SetQuality(EnvironmentQuality.WarmingWaters);
    /// Example (exiting encounter zone):
    ///   EnvironmentState.Instance.SetQuality(EnvironmentQuality.ProtectedWaters);
    /// </summary>
    public void SetQuality(EnvironmentQuality newQuality)
    {
        quality = newQuality;
        OnQualityChanged?.Invoke(newQuality);
    }

#if UNITY_EDITOR
    private EnvironmentQuality _lastQuality;

    private void OnValidate()
    {
        // This detects if you change the dropdown in the Inspector during Play Mode
        if (Application.isPlaying && quality != _lastQuality)
        {
            _lastQuality = quality;
            
            // We delay the call slightly because Unity can complain if events
            // are fired directly from inside OnValidate.
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this != null && Application.isPlaying)
                {
                    SetQuality(quality);
                }
            };
        }
    }
#endif
}
