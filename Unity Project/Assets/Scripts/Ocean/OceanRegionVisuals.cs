using UnityEngine;

[RequireComponent(typeof(Renderer))]
public class OceanRegionVisuals : MonoBehaviour
{
    [Tooltip("Seconds to blend between region visuals")]
    public float transitionDuration = 4f;

    Renderer oceanRenderer;
    Material oceanMaterial;

    Color fromShallow, toShallow;
    Color fromDeep,    toDeep;
    float elapsed;
    bool  transitioning;

    void Awake()
    {
        oceanRenderer = GetComponent<Renderer>();
        oceanMaterial = oceanRenderer.material;
    }

    void OnEnable()  => RegionManager.OnRegionChanged += HandleRegionChanged;
    void OnDisable() => RegionManager.OnRegionChanged -= HandleRegionChanged;

    void HandleRegionChanged(RegionDefinition region)
    {
        fromShallow = oceanMaterial.GetColor("_ShallowColor");
        fromDeep    = oceanMaterial.GetColor("_DeepColor");
        toShallow   = region.shallowColor;
        toDeep      = region.deepColor;
        elapsed     = 0f;
        transitioning = true;
    }

    void Update()
    {
        if (!transitioning) return;

        elapsed += Time.deltaTime;
        float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / transitionDuration));

        oceanMaterial.SetColor("_ShallowColor", Color.Lerp(fromShallow, toShallow, t));
        oceanMaterial.SetColor("_DeepColor",    Color.Lerp(fromDeep,    toDeep,    t));

        if (t >= 1f) transitioning = false;
    }
}
