using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class UnderwaterDepth : MonoBehaviour
{
    [Header("Depth Parameters")]
    [SerializeField] private float waterLevel = 0f;
    [SerializeField] private Transform whale;

    [Header("View Distance")]
    [Tooltip("Camera far clip while above water. Objects beyond this distance are not rendered.")]
    [SerializeField] private float surfaceFarClip = 900f;
    [Tooltip("Camera far clip while underwater. Keep this near the distance where underwater fog becomes opaque.")]
    [SerializeField] private float underwaterFarClip = 220f;

    [Header("Surface Fog")]
    [SerializeField] private Color surfaceFogColor = new Color(0.7f, 0.7f, 0.72f, 1f);
    [SerializeField] private float surfaceFogDensity = 0.0073f;

    [Header("Underwater Fog")]
    [SerializeField] private Color shallowFogColor = new Color(0.22f, 0.42f, 0.56f, 1f);
    [SerializeField] private Color deepFogColor = new Color(0.01f, 0.02f, 0.04f, 1f);
    [SerializeField] private float shallowFogDensity = 0.018f;
    [SerializeField] private float deepFogDensity = 0.035f;
    [Tooltip("Should match OceanSeabed.depthEnd (absolute value) so fog grades all the way to the deepest point")]
    [SerializeField] private float maxDepth = 220f;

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
        RenderSettings.fogDensity = surfaceFogDensity;
        mainCam.farClipPlane = surfaceFarClip;
    }

    // ── Public bridge for EnvironmentVisuals ──────────────────────────────────
    /// <summary>
    /// Called by EnvironmentVisuals to push new fog colours during environment
    /// transitions. The existing Update() loop will pick up the new values on
    /// the next frame automatically.
    /// </summary>
    public void SetFogColors(Color shallow, Color deep, Color surface)
    {
        SetFogSettings(shallow, deep, surface, surfaceFogDensity, shallowFogDensity, deepFogDensity);
    }

    public void SetFogSettings(
        Color shallow,
        Color deep,
        Color surface,
        float surfaceDensity,
        float shallowDensity,
        float deepDensity
    )
    {
        shallowFogColor = shallow;
        deepFogColor    = deep;
        surfaceFogColor = surface;
        surfaceFogDensity = surfaceDensity;
        shallowFogDensity = shallowDensity;
        deepFogDensity = deepDensity;

        // If we're currently above water, apply the surface colour immediately
        // so the change isn't deferred until the next Update.
        if (!isUnderwater)
        {
            RenderSettings.fogColor = surfaceFogColor;
            RenderSettings.fogDensity = surfaceFogDensity;
        }
    }

    public void SetUnderwaterViewDistance(float farClip)
    {
        underwaterFarClip = farClip;

        if (isUnderwater && mainCam != null)
            mainCam.farClipPlane = underwaterFarClip;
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
                mainCam.farClipPlane = underwaterFarClip;
                RenderSettings.fog = true;
                if (postProcessingVolume != null)
                    postProcessingVolume.profile = underwaterPostProcessing;
            }
            else
            {
                mainCam.clearFlags = originalClearFlags;
                mainCam.backgroundColor = originalBackgroundColor;
                mainCam.farClipPlane = surfaceFarClip;
                RenderSettings.fogColor = surfaceFogColor;
                RenderSettings.fogDensity = surfaceFogDensity;
                if (postProcessingVolume != null)
                    postProcessingVolume.profile = surfacePostProcessing;
            }
        }

        if (isUnderwater)
        {
            float depth = Mathf.Clamp01((waterLevel - depthTarget.position.y) / maxDepth);
            Color fogColor = Color.Lerp(shallowFogColor, deepFogColor, depth);
            float fogDensity = Mathf.Lerp(shallowFogDensity, deepFogDensity, depth);
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;
            mainCam.backgroundColor = fogColor;
        }
    }

    private void OnDestroy()
    {
        if (mainCam != null)
            mainCam.farClipPlane = originalFarClip;
    }
}
