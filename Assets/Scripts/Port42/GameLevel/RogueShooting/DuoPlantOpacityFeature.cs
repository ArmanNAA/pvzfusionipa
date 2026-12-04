using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GameLevel.RogueShooting
{
    public sealed class DuoPlantOpacityFeature : ScriptableRendererFeature
    {
        [SerializeField] private Shader compositeShader;
        private Material material;
        private CompositePass pass;

        public override void Create()
        {
            pass = new CompositePass { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (compositeShader == null || pass == null ||
                !DuoPlantOpacity.TryGetBackground(renderingData.cameraData.camera, out var background, out var rect))
                return;

            if (material == null) material = CoreUtils.CreateEngineMaterial(compositeShader);
            pass.Setup(material, background, rect);
            renderer.EnqueuePass(pass);
        }

        protected override void Dispose(bool disposing)
        {
            CoreUtils.Destroy(material);
            material = null;
        }

        private sealed class CompositePass : ScriptableRenderPass
        {
            private static readonly int BackgroundId = Shader.PropertyToID("_DuoBackground");
            private static readonly int RectangleId = Shader.PropertyToID("_DuoRect");
            private readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
            private Material composite;

            internal void Setup(Material material, RenderTexture background, Rect rect)
            {
                composite = material;
                properties.SetTexture(BackgroundId, background);
                properties.SetVector(RectangleId, new Vector4(rect.xMin, rect.yMin, rect.xMax, rect.yMax));
            }

            public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
            {
                var commands = CommandBufferPool.Get("Duo plant opacity");
                try
                {
                    commands.DrawProcedural(Matrix4x4.identity, composite, 0, MeshTopology.Triangles, 6, 1, properties);
                    context.ExecuteCommandBuffer(commands);
                }
                finally
                {
                    CommandBufferPool.Release(commands);
                }
            }
        }
    }
}
