using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// URP Renderer Feature — Toon Post-Process
/// Adds a single-pass cel-shading + Sobel outline effect after opaques, before UI.
/// </summary>
[System.Serializable]
public class ToonPostProcessFeature : ScriptableRendererFeature
{
    // -----------------------------------------------------------------------
    // Public settings (editable in the URP Renderer inspector)
    // -----------------------------------------------------------------------
    [System.Serializable]
    public class Settings
    {
        [Header("Outline")]
        [Range(0.5f, 4f)]
        [Tooltip("Thickness of edges in texels.")]
        public float outlineThickness = 1f;

        [Range(0f, 0.05f)]
        [Tooltip("Depth difference that triggers an edge. Lower = more edges.")]
        public float depthThreshold = 0.003f;

        [Range(0f, 1f)]
        [Tooltip("Normal difference that triggers an edge. Lower = more edges.")]
        public float normalThreshold = 0.25f;

        [Tooltip("Colour and opacity of the outline. Alpha controls blend strength.")]
        public Color outlineColor = new Color(0.05f, 0.05f, 0.1f, 0.85f);

        [Header("Cel Shading")]
        [Range(2f, 12f)]
        [Tooltip("Number of discrete luminance bands.")]
        public float celSteps = 4f;

        [Range(0f, 1f)]
        [Tooltip("How strongly cel-posterisation is applied.")]
        public float celStrength = 0.6f;
    }

    [SerializeField] public Settings settings = new Settings();

    // -----------------------------------------------------------------------
    // Internal
    // -----------------------------------------------------------------------
    private Material _material;
    private ToonPostProcessPass _pass;

    private const string ShaderName = "Hidden/ToonPostProcess";

    // -----------------------------------------------------------------------
    // ScriptableRendererFeature API
    // -----------------------------------------------------------------------
    public override void Create()
    {
        if (_material == null)
        {
            var shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                Debug.LogError($"[ToonPostProcess] Shader '{ShaderName}' not found. " +
                               "Ensure ToonPostProcess.shader is in the project.");
                return;
            }
            _material = CoreUtils.CreateEngineMaterial(shader);
        }

        _pass = new ToonPostProcessPass(settings, _material);
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        // Skip the Scene View camera and preview cameras to avoid editor artefacts
        var camType = renderingData.cameraData.cameraType;
        if (camType == CameraType.Preview || camType == CameraType.Reflection)
            return;

        if (_pass == null || _material == null)
            return;

        // Re-push latest settings in case they changed in the inspector at runtime
        _pass = new ToonPostProcessPass(settings, _material);
        renderer.EnqueuePass(_pass);
    }

    protected override void Dispose(bool disposing)
    {
        CoreUtils.Destroy(_material);
    }
}
