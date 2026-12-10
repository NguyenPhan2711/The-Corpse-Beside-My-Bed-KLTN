using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

// Renderer feature: the colour-depth + ordered-dither pass of the retro look. Runs only for the camera RetroLook renders
// at low resolution, after post-processing and before the upscale, so the dither sits on the low-res pixel grid.
public sealed class RetroDitherFeature : ScriptableRendererFeature
{
    public Shader shader;
    Material material; DitherPass pass;
    static readonly int StrengthId = Shader.PropertyToID("_RetroStrength"), LevelsId = Shader.PropertyToID("_RetroLevels");

    public override void Create()
    {
        if (!shader) shader = Shader.Find("Hidden/BedroomPrototype/RetroDither");
        if (shader && !material) material = CoreUtils.CreateEngineMaterial(shader);
        pass = new DitherPass { renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing, requiresIntermediateTexture = true };
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        var camera = renderingData.cameraData.camera;
        if (!material || camera == null || camera != RetroLook.DitherCamera) return; // runs at strength 0 too: its point-filtered output keeps the upscale crisp
        material.SetFloat(StrengthId, RetroLook.DitherStrength); material.SetFloat(LevelsId, RetroLook.DitherLevels);
        pass.material = material; renderer.EnqueuePass(pass);
    }

    protected override void Dispose(bool disposing) { CoreUtils.Destroy(material); material = null; }

    sealed class DitherPass : ScriptableRenderPass
    {
        public Material material;
        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            var resources = frameData.Get<UniversalResourceData>();
            if (resources.isActiveTargetBackBuffer || !material) return;
            var source = resources.activeColorTexture;
            var desc = renderGraph.GetTextureDesc(source); desc.name = "_RetroDitherColor"; desc.clearBuffer = false;
            desc.filterMode = FilterMode.Point; // URP's final blit samples with the source's filter: point = crisp upscale
            var destination = renderGraph.CreateTexture(desc);
            renderGraph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(source, destination, material, 0), "Retro dither");
            resources.cameraColor = destination;
        }
    }
}
