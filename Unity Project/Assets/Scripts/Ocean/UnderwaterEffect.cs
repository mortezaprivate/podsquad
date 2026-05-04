using UnityEngine;
using UnityEngine.UI;

// Attach to the Camera.
// At runtime, spawns an inside-out volume box beneath the ocean surface
// (rendered with Custom/UnderwaterVolume shader) and a depth-based screen tint.
// No manual setup required beyond dragging the OceanWavesStylised object into
// the Ocean field in the Inspector.
[RequireComponent(typeof(Camera))]
public class UnderwaterEffect : MonoBehaviour
{
    [Header("References")]
    public OceanWavesStylised ocean;

    [Header("Depth Tint")]
    public Color shallowTint     = new Color(0.04f, 0.22f, 0.32f, 0.18f);
    public Color deepTint        = new Color(0.00f, 0.04f, 0.10f, 0.80f);
    public float maxTintDepth    = 25f;
    public float transitionSpeed = 4f;

    [Tooltip("Overall strength of the tint overlay (0 = no tint, 1 = full). Driven per-region.")]
    public float waterTintIntensity = 1f;

    [Header("Volume Size")]
    public float volumeWidth  = 1000f;
    public float volumeHeight = 60f;

    Image      tintOverlay;
    GameObject volumeGO;
    Material   volumeMat;
    float      currentAlpha;

    void Awake() => CreateOverlay();
    void Start() => CreateVolume();

    void CreateOverlay()
    {
        var cGO = new GameObject("_UnderwaterOverlay");
        cGO.transform.SetParent(transform, false);
        var canvas = cGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;
        cGO.AddComponent<CanvasScaler>();

        var pGO = new GameObject("Tint");
        pGO.transform.SetParent(cGO.transform, false);
        tintOverlay = pGO.AddComponent<Image>();
        tintOverlay.raycastTarget = false;

        var rt = tintOverlay.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        tintOverlay.color = Color.clear;
    }

    void CreateVolume()
    {
        var shader = Shader.Find("Custom/UnderwaterVolume");
        if (shader == null)
        {
            Debug.LogWarning("UnderwaterEffect: shader 'Custom/UnderwaterVolume' not found.");
            return;
        }

        float surfaceY = ocean != null ? ocean.transform.position.y : 0f;

        volumeMat = new Material(shader);
        volumeMat.SetFloat("_SurfaceY", surfaceY);
        volumeMat.SetFloat("_MaxDepth",  volumeHeight);

        volumeGO = GameObject.CreatePrimitive(PrimitiveType.Cube);
        volumeGO.name = "_UnderwaterVolume";
        Destroy(volumeGO.GetComponent<BoxCollider>());
        volumeGO.GetComponent<MeshRenderer>().sharedMaterial = volumeMat;
        volumeGO.transform.position   = new Vector3(0f, surfaceY - volumeHeight * 0.5f, 0f);
        volumeGO.transform.localScale = new Vector3(volumeWidth, volumeHeight, volumeWidth);
        volumeGO.SetActive(false);
    }

    void Update()
    {
        float surfaceY   = ocean != null ? ocean.transform.position.y : 0f;
        float depth      = surfaceY - transform.position.y;
        bool  underwater = depth > 0f;

        if (volumeGO != null)
            volumeGO.SetActive(underwater);

        float  depthT      = Mathf.Clamp01(depth / maxTintDepth);
        Color  target      = Color.Lerp(shallowTint, deepTint, depthT);
        float  targetAlpha = underwater ? target.a * waterTintIntensity : 0f;
        currentAlpha       = Mathf.Lerp(currentAlpha, targetAlpha, transitionSpeed * Time.deltaTime);

        tintOverlay.color = new Color(target.r, target.g, target.b, currentAlpha);
    }

    public void SetTintColors(Color shallow, Color deep)
    {
        shallowTint = shallow;
        deepTint    = deep;
    }

    public void SetVolumeColors(Color shallow, Color deep)
    {
        if (volumeMat == null) return;
        volumeMat.SetColor("_ShallowColor", shallow);
        volumeMat.SetColor("_DeepColor",    deep);
    }

    public void GetVolumeColors(out Color shallow, out Color deep)
    {
        shallow = volumeMat != null ? volumeMat.GetColor("_ShallowColor") : shallowTint;
        deep    = volumeMat != null ? volumeMat.GetColor("_DeepColor")    : deepTint;
    }

    void OnDestroy()
    {
        if (volumeGO  != null) Destroy(volumeGO);
        if (volumeMat != null) Destroy(volumeMat);
    }
}
