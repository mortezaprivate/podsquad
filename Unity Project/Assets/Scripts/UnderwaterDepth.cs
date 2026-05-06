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

    private void Start()
    {
        mainCam = Camera.main;
        cam = mainCam.transform;
        originalClearFlags = mainCam.clearFlags;
        originalBackgroundColor = mainCam.backgroundColor;
        originalFogColor = RenderSettings.fogColor;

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
                postProcessingVolume.profile = surfacePostProcessing;
            }
        }

        if (isUnderwater)
        {
            float depth = Mathf.Clamp01((waterLevel - depthTarget.position.y) / maxDepth);
            Color fogColor = Color.Lerp(shallowFogColor, deepFogColor, depth);
            RenderSettings.fogColor = fogColor;
            mainCam.backgroundColor = fogColor;
        }
    }
}
