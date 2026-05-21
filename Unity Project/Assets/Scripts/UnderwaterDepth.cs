/* manages underwater fog and camera settings based on how deep the whale is */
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
    [SerializeField] private float surfaceFarClip = 900f;
    [SerializeField] private float underwaterFarClip = 420f;

    [Header("Surface Fog")]
    [SerializeField] private Color surfaceFogColor = new Color(0.7f, 0.7f, 0.72f, 1f);
    [SerializeField] private float surfaceFogDensity = 0.0073f;

    [Header("Underwater Fog")]
    [SerializeField] private Color shallowFogColor = new Color(0.22f, 0.42f, 0.56f, 1f);
    [SerializeField] private Color deepFogColor = new Color(0.01f, 0.02f, 0.04f, 1f);
    [SerializeField] private float shallowFogDensity = 0.012f;
    [SerializeField] private float deepFogDensity = 0.022f;
    [SerializeField] private float maxDepth = 220f;

    [Header("Post Processing Volume")]
    [SerializeField] private Volume postProcessingVolume;

    [Header("Post Processing Profiles")]
    [SerializeField] private VolumeProfile surfacePostProcessing;
    [SerializeField] private VolumeProfile underwaterPostProcessing;

    private Transform cam;
    private Camera mainCam;
    private bool isUnderwater;
    // stash the original camera settings so we can restore them when surfacing
    private CameraClearFlags originalClearFlags;
    private Color originalBackgroundColor;
    private Color originalFogColor;
    private float originalFarClip;

    private void Start()
    {
        mainCam = Camera.main;
        cam = mainCam.transform;

        // save the defaults
        originalClearFlags = mainCam.clearFlags;
        originalBackgroundColor = mainCam.backgroundColor;
        originalFogColor = RenderSettings.fogColor;
        originalFarClip = mainCam.farClipPlane;

        // start surface fog
        RenderSettings.fog = true;
        RenderSettings.fogColor = surfaceFogColor;
        RenderSettings.fogDensity = surfaceFogDensity;
        mainCam.farClipPlane = surfaceFarClip;
    }

    // lets EnvironmentVisuals push fog colors during region transitions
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

        // if above water, apply the surface fog immediately
        if (!isUnderwater)
        {
            RenderSettings.fogColor = surfaceFogColor;
            RenderSettings.fogDensity = surfaceFogDensity;
        }
    }

    // change how far you can see underwater
    public void SetUnderwaterViewDistance(float farClip)
    {
        underwaterFarClip = farClip;

        if (isUnderwater && mainCam != null)
            mainCam.farClipPlane = underwaterFarClip;
    }

    private void Update()
    {
        if (cam == null) return;

        // use the whale's depth if available, otherwise fall back to the camera
        Transform depthTarget = whale != null ? whale : cam;

        bool shouldBeUnderwater = cam.position.y < waterLevel;

        // detect the transition between above and below water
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
            // blend fog color and density based on how deep
            float depth = Mathf.Clamp01((waterLevel - depthTarget.position.y) / maxDepth);
            Color fogColor = Color.Lerp(shallowFogColor, deepFogColor, depth);
            float fogDensity = Mathf.Lerp(shallowFogDensity, deepFogDensity, depth);
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;
            // match the camera background to fog
            mainCam.backgroundColor = fogColor;
        }
    }

    private void OnDestroy()
    {
        // put the far clip back to what it was before
        if (mainCam != null)
            mainCam.farClipPlane = originalFarClip;
    }
}
