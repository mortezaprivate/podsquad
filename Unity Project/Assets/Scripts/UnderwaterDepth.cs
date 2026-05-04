using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class UnderwaterDepth : MonoBehaviour
{
    [Header("Depth Parameters")]
    [SerializeField] private float waterLevel = 0f;
    [SerializeField] private Transform whale;

    [Header("Surface Fog")]
    [SerializeField] private Color surfaceFogColor = new Color(0.7f, 0.7f, 0.72f, 1f);

    [Header("Underwater Fog")]
    [SerializeField] private Color shallowFogColor = new Color(0.22f, 0.42f, 0.56f, 1f);
    [SerializeField] private Color deepFogColor = new Color(0.01f, 0.02f, 0.04f, 1f);
    [SerializeField] private float maxDepth = 40f;

    // Water-quality params driven by EnvironmentVisuals per region
    private float visibilityDepth      = 60f;
    private float underwaterFogStart   = 0f;
    private float underwaterFogEnd     = 80f;
    private float underwaterFogDensity = 0.02f;

    [Header("Post Processing Volume")]
    [SerializeField] private Volume postProcessingVolume;

    [Header("Post Processing Profiles")]
    [SerializeField] private VolumeProfile surfacePostProcessing;
    [SerializeField] private VolumeProfile underwaterPostProcessing;

    private Transform cam;
    private Camera mainCam;
    private bool isUnderwater;
    private CameraClearFlags originalClearFlags;
    private Color originalBackgroundColor;
    private Color originalFogColor;
    private float originalFarClip;

    private void Start()
    {
        mainCam = Camera.main;
        cam = mainCam.transform;
        originalClearFlags = mainCam.clearFlags;
        originalBackgroundColor = mainCam.backgroundColor;
        originalFogColor = RenderSettings.fogColor;
        originalFarClip = mainCam.farClipPlane;

        // Enable surface fog on start
        RenderSettings.fog = true;
        RenderSettings.fogColor = surfaceFogColor;
    }

    // ── Public bridge for EnvironmentVisuals ──────────────────────────────────
    /// <summary>
    /// Called by EnvironmentVisuals to push new fog colours during environment
    /// transitions. The existing Update() loop will pick up the new values on
    /// the next frame automatically.
    /// </summary>
    public void SetFogColors(Color shallow, Color deep, Color surface)
    {
        shallowFogColor = shallow;
        deepFogColor    = deep;
        surfaceFogColor = surface;

        // If we're currently above water, apply the surface colour immediately
        // so the change isn't deferred until the next Update.
        if (!isUnderwater)
            RenderSettings.fogColor = surfaceFogColor;
    }

    /// <summary>
    /// Called by EnvironmentVisuals to push per-region water-quality values.
    /// </summary>
    public void SetWaterQuality(float visibility, float fogStart, float fogEnd, float fogDensity)
    {
        visibilityDepth      = visibility;
        underwaterFogStart   = fogStart;
        underwaterFogEnd     = fogEnd;
        underwaterFogDensity = fogDensity;

        // Use visibility depth to drive how quickly the depth-colour lerp
        // transitions from shallow to deep (maxDepth was the old fixed value).
        maxDepth = visibilityDepth;
    }

    private void Update()
    {
        if (cam == null) return;

        // Use whale position for depth if assigned, otherwise fall back to camera
        Transform depthTarget = whale != null ? whale : cam;

        bool shouldBeUnderwater = cam.position.y < waterLevel;

        if (shouldBeUnderwater != isUnderwater)
        {
            isUnderwater = shouldBeUnderwater;

            if (isUnderwater)
            {
                mainCam.clearFlags = CameraClearFlags.SolidColor;
                RenderSettings.fog = true;
                postProcessingVolume.profile = underwaterPostProcessing;
            }
            else
            {
                mainCam.clearFlags = originalClearFlags;
                mainCam.backgroundColor = originalBackgroundColor;
                RenderSettings.fogColor = surfaceFogColor;
                RenderSettings.fogMode  = FogMode.Exponential;  // restore above-water fog mode
                mainCam.farClipPlane   = originalFarClip;       // restore original clip distance
                postProcessingVolume.profile = surfacePostProcessing;
            }
        }

        if (isUnderwater)
        {
            float depth = Mathf.Clamp01((waterLevel - depthTarget.position.y) / maxDepth);
            Color fogColor = Color.Lerp(shallowFogColor, deepFogColor, depth);
            RenderSettings.fogColor = fogColor;
            mainCam.backgroundColor = fogColor;

            // Apply per-region underwater fog parameters
            RenderSettings.fogMode         = FogMode.ExponentialSquared;
            RenderSettings.fogDensity      = underwaterFogDensity;
            RenderSettings.fogStartDistance = underwaterFogStart;
            RenderSettings.fogEndDistance   = underwaterFogEnd;

            // Clamp far clip plane to visibility depth so geometry beyond
            // the fog horizon is culled, improving both visuals and perf.
            mainCam.farClipPlane = Mathf.Max(visibilityDepth * 1.2f, 30f);
        }
    }
}
