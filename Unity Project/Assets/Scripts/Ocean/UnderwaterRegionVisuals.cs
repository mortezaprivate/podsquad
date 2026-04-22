using UnityEngine;

// Attach to the same GameObject as UnderwaterEffect and UnderwaterDepth (Main Camera).
// Listens to RegionManager.OnRegionChanged and smoothly transitions all underwater
// visual parameters: tint, volume colours, fog colours, and fog density.
[RequireComponent(typeof(UnderwaterEffect))]
public class UnderwaterRegionVisuals : MonoBehaviour
{
    public float transitionDuration = 4f;

    UnderwaterEffect effect;
    UnderwaterDepth  depth;

    Color fromTintShallow, toTintShallow;
    Color fromTintDeep,    toTintDeep;
    Color fromVolShallow,  toVolShallow;
    Color fromVolDeep,     toVolDeep;
    Color fromFogSurface,  toFogSurface;
    Color fromFogShallow,  toFogShallow;
    Color fromFogDeep,     toFogDeep;
    float fromDensity,     toDensity;
    float elapsed;
    bool  transitioning;

    void Awake()
    {
        effect = GetComponent<UnderwaterEffect>();
        depth  = GetComponent<UnderwaterDepth>();
    }

    void OnEnable()  => RegionManager.OnRegionChanged += HandleRegionChanged;
    void OnDisable() => RegionManager.OnRegionChanged -= HandleRegionChanged;

    void HandleRegionChanged(RegionDefinition region)
    {
        fromTintShallow = effect.shallowTint;
        fromTintDeep    = effect.deepTint;
        effect.GetVolumeColors(out fromVolShallow, out fromVolDeep);
        fromFogSurface  = RenderSettings.fogColor;
        fromFogShallow  = RenderSettings.fogColor;
        fromFogDeep     = RenderSettings.fogColor;
        fromDensity     = RenderSettings.fogDensity;

        toTintShallow = region.underwaterShallowColor;
        toTintDeep    = region.underwaterDeepColor;
        toVolShallow  = region.underwaterShallowColor;
        toVolDeep     = region.underwaterDeepColor;
        toFogSurface  = region.surfaceFogColor;
        toFogShallow  = region.underwaterFogShallow;
        toFogDeep     = region.underwaterFogDeep;
        toDensity     = region.fogDensity;

        elapsed = 0f;
        transitioning = true;
    }

    void Update()
    {
        if (!transitioning) return;

        elapsed += Time.deltaTime;
        float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / transitionDuration));

        effect.SetTintColors(
            Color.Lerp(fromTintShallow, toTintShallow, t),
            Color.Lerp(fromTintDeep,    toTintDeep,    t));

        effect.SetVolumeColors(
            Color.Lerp(fromVolShallow, toVolShallow, t),
            Color.Lerp(fromVolDeep,    toVolDeep,    t));

        if (depth != null)
            depth.SetFogColors(
                Color.Lerp(fromFogShallow, toFogShallow, t),
                Color.Lerp(fromFogDeep,    toFogDeep,    t),
                Color.Lerp(fromFogSurface, toFogSurface, t));

        RenderSettings.fogDensity = Mathf.Lerp(fromDensity, toDensity, t);

        if (t >= 1f) transitioning = false;
    }
}
