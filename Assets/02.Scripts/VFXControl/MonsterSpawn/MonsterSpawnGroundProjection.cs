using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Team05.Vfx
{
    /// <summary>
    /// 소환이 보이는 동안 카메라당 수신 표면 마스크를 한 번 만든다.
    /// 커스텀 ForwardOnly 지면에도 대응하며 공용 Renderer Asset과 지면 재질을 변경하지 않는다.
    /// </summary>
    internal static class MonsterSpawnGroundProjection
    {
        private static readonly HashSet<MonsterSpawnVfx> ActiveEffects = new HashSet<MonsterSpawnVfx>();
        private static ReceiverPass _pass;

        public static void Register(MonsterSpawnVfx effect, Material material)
        {
            if (material == null) return;
            _pass ??= new ReceiverPass(material);
            if (ActiveEffects.Count == 0) RenderPipelineManager.beginCameraRendering += BeginCamera;
            ActiveEffects.Add(effect);
        }

        public static void Unregister(MonsterSpawnVfx effect)
        {
            ActiveEffects.Remove(effect);
            if (ActiveEffects.Count == 0) RenderPipelineManager.beginCameraRendering -= BeginCamera;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            RenderPipelineManager.beginCameraRendering -= BeginCamera;
            ActiveEffects.Clear();
            _pass = null;
        }

        private static void BeginCamera(ScriptableRenderContext context, Camera camera)
        {
            ActiveEffects.RemoveWhere(effect => effect == null || !effect.isActiveAndEnabled);
            if (ActiveEffects.Count == 0)
            {
                RenderPipelineManager.beginCameraRendering -= BeginCamera;
                return;
            }

            var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (pipeline == null || camera.cameraType == CameraType.Reflection) return;
            ScriptableRenderer renderer = camera.TryGetComponent<UniversalAdditionalCameraData>(out var data)
                ? data.scriptableRenderer : pipeline.scriptableRenderer;
            renderer.EnqueuePass(_pass);
        }

        private sealed class ReceiverPass : ScriptableRenderPass
        {
            private static readonly int MaskId = Shader.PropertyToID("_MonsterSpawnReceiverMask");
            private static readonly List<ShaderTagId> ShaderTags = new List<ShaderTagId>
            {
                new ShaderTagId("UniversalForwardOnly"), new ShaderTagId("UniversalForward"),
                new ShaderTagId("UniversalGBuffer"), new ShaderTagId("SRPDefaultUnlit")
            };
            private readonly Material _material;

            private sealed class PassData
            {
                internal RendererListHandle _receivers;
            }

            public ReceiverPass(Material material)
            {
                _material = material;
                renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;
                ConfigureInput(ScriptableRenderPassInput.Depth);
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var camera = frameData.Get<UniversalCameraData>();
                var rendering = frameData.Get<UniversalRenderingData>();
                var resources = frameData.Get<UniversalResourceData>();
                var light = frameData.Get<UniversalLightData>();
                var descriptor = camera.cameraTargetDescriptor;
                descriptor.depthBufferBits = 0;
                descriptor.msaaSamples = 1;
                descriptor.graphicsFormat = GraphicsFormat.R8_UNorm;
                TextureHandle mask = UniversalRenderer.CreateRenderGraphTexture(renderGraph, descriptor,
                    "Monster Spawn Receiver Mask", true, FilterMode.Point);
                DrawingSettings drawing = RenderingUtils.CreateDrawingSettings(ShaderTags, rendering, camera,
                    light, camera.defaultOpaqueSortFlags);
                drawing.overrideMaterial = _material;
                var filtering = new FilteringSettings(RenderQueueRange.opaque, -1, 256u);
                var list = renderGraph.CreateRendererList(new RendererListParams(rendering.cullResults, drawing, filtering));

                using (var builder = renderGraph.AddRasterRenderPass<PassData>("Monster Spawn Receivers", out var passData))
                {
                    passData._receivers = list;
                    builder.SetRenderAttachment(mask, 0, AccessFlags.Write);
                    builder.UseTexture(resources.cameraDepthTexture, AccessFlags.Read);
                    builder.UseRendererList(list);
                    builder.SetGlobalTextureAfterPass(mask, MaskId);
                    builder.AllowPassCulling(false);
                    builder.AllowGlobalStateModification(true);
                    builder.SetRenderFunc(static (PassData data, RasterGraphContext renderContext) =>
                    {
                        renderContext.cmd.ClearRenderTarget(RTClearFlags.Color, Color.clear, 1, 0);
                        renderContext.cmd.DrawRendererList(data._receivers);
                    });
                }
            }
        }
    }
}
