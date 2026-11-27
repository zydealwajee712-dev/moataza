using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace YemenTactical.Graphics
{
    public enum NightVisionPhosphorMode { ClassicGreen, WhitePhosphor }

    /// <summary>
    /// Single-pass mobile-optimized URP Renderer Feature for Night Combat NVG goggles.
    /// Assign to the URP Renderer asset and reference from AndroidGraphicsManager.
    /// </summary>
    public class NightVisionRenderFeature : ScriptableRendererFeature
    {
        [SerializeField] private Material nightVisionMaterial;
        [SerializeField] private NightVisionPhosphorMode phosphorMode = NightVisionPhosphorMode.ClassicGreen;
        [SerializeField] private RenderPassEvent passEvent = RenderPassEvent.BeforeRenderingPostProcessing;

        private NightVisionPass _pass;

        public override void Create()
        {
            _pass = new NightVisionPass(nightVisionMaterial) { renderPassEvent = passEvent };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (nightVisionMaterial == null || renderingData.cameraData.isPreviewCamera) return;

            Color tint = phosphorMode == NightVisionPhosphorMode.WhitePhosphor
                ? new Color(0.76f, 0.90f, 1.0f, 1f)
                : new Color(0.18f, 1.0f, 0.36f, 1f);

            nightVisionMaterial.SetColor("_PhosphorColor", tint);
            renderer.EnqueuePass(_pass);
        }

        private class NightVisionPass : ScriptableRenderPass
        {
            private readonly Material _material;
            private RTHandle _tempTarget;

            public NightVisionPass(Material material) => _material = material;

            public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData renderingData)
            {
                var desc = renderingData.cameraData.cameraTargetDescriptor;
                desc.depthBufferBits = 0;
                RenderingUtils.ReAllocateIfNeeded(ref _tempTarget, desc, FilterMode.Bilinear, TextureWrapMode.Clamp, name: "_NVGTempRT");
            }

            public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
            {
                if (_material == null) return;
                CommandBuffer cmd = CommandBufferPool.Get("YemenTactical_NightVision");
                RTHandle camTarget = renderingData.cameraData.renderer.cameraColorTargetHandle;

                Blitter.BlitCameraTexture(cmd, camTarget, _tempTarget, _material, 0);
                Blitter.BlitCameraTexture(cmd, _tempTarget, camTarget);

                context.ExecuteCommandBuffer(cmd);
                CommandBufferPool.Release(cmd);
            }

            public override void OnCameraCleanup(CommandBuffer cmd)
            {
                _tempTarget?.Release();
            }
        }
    }
}
