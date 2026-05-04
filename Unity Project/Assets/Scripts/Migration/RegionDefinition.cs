using UnityEngine;

[CreateAssetMenu(fileName = "Region_X", menuName = "PodSquad/Region Definition")]
public class RegionDefinition : ScriptableObject
{
    public string displayName;
    public int regionIndex; // 1–5
    [TextArea] public string description;

    [Header("Ocean Surface")]
    public Color shallowColor = new Color(0.40f, 0.70f, 0.85f, 0.50f);
    public Color deepColor = new Color(0.10f, 0.30f, 0.60f, 0.70f);
    public Color foamColor = Color.white;

    [Header("Underwater Fog")]
    public Color fogShallow = new Color(0.22f, 0.42f, 0.56f, 1f);
    public Color fogDeep = new Color(0.01f, 0.02f, 0.04f, 1f);
    public Color fogSurface = new Color(0.70f, 0.70f, 0.72f, 1f);

    [Header("Underwater Tint")]
    public Color tintShallow = new Color(0.04f, 0.22f, 0.32f, 0.18f);
    public Color tintDeep = new Color(0.00f, 0.04f, 0.10f, 0.80f);

    [Header("Underwater Volume Shader")]
    public Color volumeShallow = new Color(0.05f, 0.40f, 0.50f, 0.25f);
    public Color volumeDeep = new Color(0.00f, 0.06f, 0.18f, 0.90f);
    [Range(0f, 1f)] public float causticStrength = 0.20f;
    [Range(0f, 1f)] public float shaftStrength = 0.10f;

    [Header("Above-Water Atmosphere")]
    [Range(0f, 0.15f)] public float fogDensity = 0.025f;

    [Header("Water Quality")]
    [Tooltip("Maximum underwater visibility distance (metres). Lower = murkier water.")]
    [Range(5f, 200f)] public float visibilityDepth = 60f;

    [Tooltip("Depth at which the underwater fog begins (metres below surface).")]
    [Range(0f, 50f)] public float underwaterFogStart = 0f;

    [Tooltip("Depth at which the underwater fog fully saturates (metres below surface).")]
    [Range(5f, 200f)] public float underwaterFogEnd = 80f;

    [Tooltip("Exponential fog density used when submerged. Higher = thicker water.")]
    [Range(0f, 0.2f)] public float underwaterFogDensity = 0.02f;

    [Tooltip("Depth at which the screen tint reaches full intensity.")]
    [Range(5f, 100f)] public float maxTintDepth = 25f;

    [Tooltip("Overall strength of the underwater colour tint overlay.")]
    [Range(0f, 1f)] public float waterTintIntensity = 1f;

    [Header("Particles")]
    public bool enableParticles = false;
    public Color particleColor = new Color(0.60f, 0.55f, 0.30f, 0.40f);
    public float particleRate = 0f;
}