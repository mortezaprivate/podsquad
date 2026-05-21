using UnityEngine;

// ScriptableObject data for one migration region's visuals and metadata.
[CreateAssetMenu(fileName = "Region_X", menuName = "PodSquad/Region Definition")]
public class RegionDefinition : ScriptableObject
{
    public string displayName;
    public int regionIndex; // 1-5
    [TextArea] public string description;

    [Header("Ocean Surface")]
    // These feed the OceanSurface shader through EnvironmentVisuals.
    public Color shallowColor = new Color(0.40f, 0.70f, 0.85f, 0.50f);
    public Color deepColor = new Color(0.10f, 0.30f, 0.60f, 0.70f);
    public Color foamColor = Color.white;

    [Header("Underwater Fog")]
    // These feed UnderwaterDepth and the overall underwater mood.
    public Color fogShallow = new Color(0.22f, 0.42f, 0.56f, 1f);
    public Color fogDeep = new Color(0.01f, 0.02f, 0.04f, 1f);
    public Color fogSurface = new Color(0.70f, 0.70f, 0.72f, 1f);

    [Header("Underwater Tint")]
    public Color tintShallow = new Color(0.04f, 0.22f, 0.32f, 0.10f);
    public Color tintDeep = new Color(0.00f, 0.04f, 0.10f, 0.44f);

    [Header("Underwater Volume Shader")]
    // These control caustics/light shafts in the generated underwater volume.
    public Color volumeShallow = new Color(0.05f, 0.40f, 0.50f, 0.14f);
    public Color volumeDeep = new Color(0.00f, 0.06f, 0.18f, 0.50f);
    [Range(0f, 1f)] public float causticStrength = 0.20f;
    [Range(0f, 1f)] public float shaftStrength = 0.10f;

    [Header("Above-Water Atmosphere")]
    [Range(0f, 0.15f)] public float fogDensity = 0.025f;

    [Header("Particles")]
    public bool enableParticles = false;
    public Color particleColor = new Color(0.60f, 0.55f, 0.30f, 0.40f);
    public float particleRate = 0f;

    [Header("Pollution Level")]
    [Range(0f, 1f)] public float pollutionLevel = 0f;
}
