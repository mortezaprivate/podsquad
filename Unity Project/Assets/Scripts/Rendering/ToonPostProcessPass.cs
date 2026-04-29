using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Lightweight toon post-process: cel-shading posterisation + Sobel edge outline.
/// Runs after opaque + sky, before transparent + UI so UI is unaffected.
/// </summary>
public class ToonPostProcessPass : ScriptableRenderPass
{
    // -----------------------------------------------------------------------
    // Settings passed in from the Renderer Feature
    // -----------------------------------------------------------------------
    private ToonPostProcessFeature.Settings _settings;
    private Material _material;

    // Material property IDs (cached for GC friendliness)
    private static readonly int PropOutlineThickness   = Shader.PropertyToID("_OutlineThickness");
    private static readonly int PropOutlineDepthThresh = Shader.PropertyToID("_OutlineDepthThresh");
    private static readonly int PropOutlineNormThresh  = Shader.PropertyToID("_OutlineNormThresh");
    private static readonly int PropOutlineColor       = Shader.PropertyToID("_OutlineColor");
    private static readonly int PropCelSteps           = Shader.PropertyToID("_CelSteps");
    private static readonly int PropCelStrength        = Shader.PropertyToID("_CelStrength");

    public ToonPostProcessPass(ToonPostProcessFeature.Settings settings, Material mat)
    {
        _settings = settings;
        _material = mat;

        // Run after skybox / opaques, before transparents & UI
        renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;

        // We need depth+normals for the Sobel edge detection
        ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal);
    }

    // -----------------------------------------------------------------------
    // Unity 6 / URP 17 Render Graph path
    // -----------------------------------------------------------------------
    private class PassData
    {
        public TextureHandle src;
        public Material mat;
    }

    public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
    {
        var resourceData = frameData.Get<UniversalResourceData>();

        if (resourceData.isActiveTargetBackBuffer)
            return; // can't blit from back-buffer as source

        var src = resourceData.activeColorTexture;
        var desc = renderGraph.GetTextureDesc(src);
        desc.name        = "ToonPostProcess_Temp";
        desc.clearBuffer = false;

        TextureHandle dst = renderGraph.CreateTexture(desc);

        // Push material properties
        _material.SetFloat(PropOutlineThickness,   _settings.outlineThickness);
        _material.SetFloat(PropOutlineDepthThresh, _settings.depthThreshold);
        _material.SetFloat(PropOutlineNormThresh,  _settings.normalThreshold);
        _material.SetColor(PropOutlineColor,       _settings.outlineColor);
        _material.SetFloat(PropCelSteps,           _settings.celSteps);
        _material.SetFloat(PropCelStrength,        _settings.celStrength);

        using (var builder = renderGraph.AddRasterRenderPass<PassData>("ToonPostProcess", out var passData))
        {
            passData.src = src;
            passData.mat = _material;

            builder.UseTexture(src);
            builder.SetRenderAttachment(dst, 0);

            builder.SetRenderFunc((PassData data, RasterGraphContext ctx) =>
            {
                Blitter.BlitTexture(ctx.cmd, data.src, new Vector4(1, 1, 0, 0), data.mat, 0);
            });
        }

        // Copy result back to the active colour target
        using (var builder = renderGraph.AddRasterRenderPass<PassData>("ToonPostProcess_CopyBack", out var passData))
        {
            passData.src = dst;
            passData.mat = null; // use identity blit

            builder.UseTexture(dst);
            builder.SetRenderAttachment(src, 0);

            builder.SetRenderFunc((PassData data, RasterGraphContext ctx) =>
            {
                Blitter.BlitTexture(ctx.cmd, data.src, new Vector4(1, 1, 0, 0), 0, false);
            });
        }
    }
}
