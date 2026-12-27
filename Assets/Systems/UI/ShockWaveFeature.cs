using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Gamebox.UI
{
    // On the 2D renderer: one full screen pass while ShockWaves has any, nothing otherwise. The HUD is an overlay and stays straight.
    public class ShockWaveFeature : ScriptableRendererFeature
    {
        [SerializeField] Shader _shader;

        Material _material;
        WavePass _pass;

        public override void Create()
        {
            if (_shader == null) return;
            CoreUtils.Destroy(_material);
            _material = CoreUtils.CreateEngineMaterial(_shader);
            // The camera then draws into a texture instead of the screen, for as long as the pass is there.
            _pass = new WavePass(_material) { renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing, requiresIntermediateTexture = true };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData data)
        {
            if (ShockWaves.Any && _pass != null && data.cameraData.cameraType == CameraType.Game) renderer.EnqueuePass(_pass);
        }

        protected override void Dispose(bool disposing) => CoreUtils.Destroy(_material);

        class WavePass : ScriptableRenderPass
        {
            static readonly int Rings = Shader.PropertyToID("_WaveRings"), Forces = Shader.PropertyToID("_WaveForces"), View = Shader.PropertyToID("_WaveView");

            class Data { public TextureHandle Source; public Material Material; }

            readonly Material _material;
            readonly Vector4[] _rings = new Vector4[ShockWaves.Most], _forces = new Vector4[ShockWaves.Most];

            public WavePass(Material material) => _material = material;

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var resources = frame.Get<UniversalResourceData>();
                if (resources.isActiveTargetBackBuffer) return;
                var camera = frame.Get<UniversalCameraData>().camera;
                float height = camera.orthographicSize * 2, width = height * camera.aspect;
                ShockWaves.Fill(camera.transform.position, _rings, _forces);
                _material.SetVectorArray(Rings, _rings);
                _material.SetVectorArray(Forces, _forces);
                _material.SetVector(View, new Vector4(width, height, 1 / width, 1 / height));

                var look = graph.GetTextureDesc(resources.cameraColor);
                look.name = "Shock Wave";
                look.clearBuffer = false;
                look.discardBuffer = false;
                var target = graph.CreateTexture(look);
                using (var builder = graph.AddRasterRenderPass<Data>("Shock Wave", out var data))
                {
                    (data.Source, data.Material) = (resources.cameraColor, _material);
                    builder.UseTexture(data.Source);
                    builder.SetRenderAttachment(target, 0, AccessFlags.WriteAll);
                    builder.SetRenderFunc(static (Data d, RasterGraphContext context) => Blitter.BlitTexture(context.cmd, d.Source, new Vector4(1, 1, 0, 0), d.Material, 0));
                }
                resources.cameraColor = target; // no copy back: what follows goes on with the bent picture
            }
        }
    }
}
