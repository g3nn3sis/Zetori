// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RendererUtils;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;
using Zetori.Zfx.Shaders.Rendering;

namespace Zetori.Zfx.Effects.Engine.Drawing
{
    internal sealed class EffectVeilPass : ScriptableRenderPass
    {
        private const string PassName = "ZFX Effects Veil";
        private const int Shrink = 2;

        private static readonly ShaderTagId Tag = new ShaderTagId("ZfxVeil");
        private static readonly int Scale = Shader.PropertyToID("_ZfxEffectVeilScale");

        internal EffectVeilPass()
        {
            renderPassEvent = RenderPassEvent.AfterRenderingTransparents;
            ConfigureInput(ScriptableRenderPassInput.Depth);
        }

        private sealed class Data
        {
            internal RendererListHandle Renderers;
        }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
        {
            if (!frameData.Contains<OpaquePicture>() || !frameData.Get<OpaquePicture>().Color.IsValid()) return;
            var resources = frameData.Get<UniversalResourceData>();
            if (resources.isActiveTargetBackBuffer || !resources.cameraDepthTexture.IsValid()) return;
            var camera = frameData.Get<UniversalCameraData>();
            UniversalRenderingData rendering = frameData.Get<UniversalRenderingData>();
            var description = new RendererListDesc(Tag, rendering.cullResults, camera.camera)
            {
                renderQueueRange = RenderQueueRange.transparent,
                sortingCriteria = SortingCriteria.None
            };
            TextureHandle veil = graph.CreateTexture(Describe(graph.GetTextureDesc(resources.activeColorTexture)));
            using IRasterRenderGraphBuilder builder = graph.AddRasterRenderPass<Data>(PassName, out Data data);
            data.Renderers = graph.CreateRendererList(description);
            builder.UseRendererList(data.Renderers);
            builder.UseTexture(resources.cameraDepthTexture);
            builder.SetRenderAttachment(veil, 0);
            builder.AllowPassCulling(false);
            builder.AllowGlobalStateModification(true);
            builder.SetRenderFunc<Data>(Execute);
            frameData.GetOrCreate<VeilPicture>().Share = veil;
        }

        private static TextureDesc Describe(TextureDesc color)
        {
            color.name = "_Zfx Effect Veil";
            color.width = Mathf.Max(1, color.width / Shrink);
            color.height = Mathf.Max(1, color.height / Shrink);
            color.format = GraphicsFormat.R8_UNorm;
            color.clearBuffer = true;
            color.clearColor = Color.white;
            color.msaaSamples = MSAASamples.None;
            color.bindTextureMS = false;
            color.filterMode = FilterMode.Bilinear;
            color.wrapMode = TextureWrapMode.Clamp;
            return color;
        }

        private static void Execute(Data pass, RasterGraphContext context)
        {
            context.cmd.SetGlobalFloat(Scale, Shrink);
            context.cmd.DrawRendererList(pass.Renderers);
            context.cmd.SetGlobalFloat(Scale, 1f);
        }
    }
}
