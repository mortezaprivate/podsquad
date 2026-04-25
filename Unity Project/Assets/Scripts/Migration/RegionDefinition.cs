using UnityEngine;

[CreateAssetMenu(fileName = "Region_X", menuName = "PodSquad/Region Definition")]
public class RegionDefinition : ScriptableObject
{
    public string displayName;
    public int regionIndex; // 1–5
    [TextArea] public string description;

    [Header("Ocean Surface")]
    public Color shallowColor = new Color(0.40f, 0.70f, 0.85f, 1.00f);
    public Color deepColor    = new Color(0.10f, 0.30f, 0.60f, 1.00f);

    [Header("Underwater")]
    public Color underwaterShallowColor = new Color(0.04f, 0.22f, 0.32f, 0.18f);
    public Color underwaterDeepColor    = new Color(0.00f, 0.04f, 0.10f, 0.80f);
    public Color surfaceFogColor        = new Color(0.70f, 0.70f, 0.72f, 1.00f);
    public Color underwaterFogShallow   = new Color(0.22f, 0.42f, 0.56f, 1.00f);
    public Color underwaterFogDeep      = new Color(0.01f, 0.02f, 0.04f, 1.00f);
    [Range(0f, 0.15f)] public float fogDensity = 0.025f;
}
