// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RendererUtils;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace Zetori.Zfx.Effects.Engine.Drawing
{
    internal sealed class EffectBendPass : ScriptableRenderPass
    {
        private const string PassName = "ZFX Effects Bend";

        private static readonly ShaderTagId Tag = new ShaderTagId("ZfxBend");
        private static readonly int Scene = Shader.PropertyToID("_ZfxEffectScene");

        internal EffectBendPass()
        {
            renderPassEvent = RenderPassEvent.AfterRenderingTransparents;
            requiresIntermediateTexture = true;
            ConfigureInput(ScriptableRenderPassInput.Depth);
        }

        private sealed class Data
        {
            internal RendererListHandle Renderers;
            internal TextureHandle Scene;
        }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
        {
            var resources = frameData.Get<UniversalResourceData>();
            if (resources.isActiveTargetBackBuffer) return;
            var camera = frameData.Get<UniversalCameraData>();
            UniversalRenderingData rendering = frameData.Get<UniversalRenderingData>();
            TextureHandle color = resources.activeColorTexture;
            TextureHandle copy = Copy(graph, color);
            var description = new RendererListDesc(Tag, rendering.cullResults, camera.camera)
            {
                renderQueueRange = RenderQueueRange.transparent,
                sortingCriteria = SortingCriteria.CommonTransparent
            };
            using IRasterRenderGraphBuilder builder = graph.AddRasterRenderPass<Data>(PassName, out Data data);
            data.Renderers = graph.CreateRendererList(description);
            data.Scene = copy;
            builder.UseRendererList(data.Renderers);
            builder.UseTexture(copy);
            if (resources.cameraDepthTexture.IsValid()) builder.UseTexture(resources.cameraDepthTexture);
            builder.SetRenderAttachment(color, 0);
            builder.SetRenderAttachmentDepth(resources.activeDepthTexture, AccessFlags.Read);
            builder.AllowGlobalStateModification(true);
            builder.SetRenderFunc<Data>(Execute);
        }

        private static TextureHandle Copy(RenderGraph graph, TextureHandle color)
        {
            TextureDesc description = graph.GetTextureDesc(color);
            description.name = "_Zfx Effect Scene";
            description.clearBuffer = false;
            description.msaaSamples = MSAASamples.None;
            description.filterMode = FilterMode.Bilinear;
            description.wrapMode = TextureWrapMode.Clamp;
            TextureHandle copy = graph.CreateTexture(description);
            graph.AddBlitPass(color, copy, Vector2.one, Vector2.zero, passName: "ZFX Effects Copy");
            return copy;
        }

        private static void Execute(Data pass, RasterGraphContext context)
        {
            context.cmd.SetGlobalTexture(Scene, pass.Scene);
            context.cmd.DrawRendererList(pass.Renderers);
        }
    }
}
