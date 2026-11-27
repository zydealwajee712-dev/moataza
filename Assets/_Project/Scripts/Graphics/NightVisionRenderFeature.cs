using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace YemenTactical.Graphics
{
    public enum NightVisionPhosphorMode { ClassicGreen, WhitePhosphor }

    /// <summary>
    /// Single-pass mobile-optimized URP 14 Renderer Feature for Night Combat NVG goggles.
    /// </summary>
    public class NightVisionRenderFeature : ScriptableRendererFeature
    {
        [SerializeField] private Material nightVisionMaterial;
        [SerializeField] private NightVisionPhosphorMode phosphorMode = NightVisionPhosphorMode.ClassicGreen;
        [SerializeField] private RenderPassEvent passEvent = RenderPassEvent.BeforeRenderingPostProcessing;

        public static bool GlobalNightVisionEnabled { get; set; }

        private NightVisionPass _pass;

        public override void Create()
        {
            _pass = new NightVisionPass(nightVisionMaterial) { renderPassEvent = passEvent };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (!GlobalNightVisionEnabled || nightVisionMaterial == null || renderingData.cameraData.isPreviewCamera) return;

            Color tint = phosphorMode == NightVisionPhosphorMode.WhitePhosphor
                ? new Color(0.76f, 0.90f, 1.0f, 1f)
                : new Color(0.18f, 1.0f, 0.36f, 1f);

            nightVisionMaterial.SetColor("_PhosphorColor", tint);
            renderer.EnqueuePass(_pass);
        }

        protected override void Dispose(bool disposing)
        {
            _pass?.Dispose();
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
                if (_material == null || _tempTarget == null) return;
                CommandBuffer cmd = CommandBufferPool.Get("YemenTactical_NightVision");
                RTHandle camTarget = renderingData.cameraData.renderer.cameraColorTargetHandle;

                Blitter.BlitCameraTexture(cmd, camTarget, _tempTarget, _material, 0);
                Blitter.BlitCameraTexture(cmd, _tempTarget, camTarget, 0f, false);

                context.ExecuteCommandBuffer(cmd);
                CommandBufferPool.Release(cmd);
            }

            public void Dispose()
            {
                _tempTarget?.Release();
                _tempTarget = null;
            }
        }
    }
}
