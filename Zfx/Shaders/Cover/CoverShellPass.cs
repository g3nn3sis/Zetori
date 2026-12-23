// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine.Rendering;
using UnityEngine.Rendering.RendererUtils;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Zetori.Zfx.Shaders.Cover
{
    internal sealed class CoverShellPass : ScriptableRenderPass
    {
        private static readonly ShaderTagId[] Tags =
        {
            new ShaderTagId("UniversalForward"),
            new ShaderTagId("UniversalForwardOnly"),
            new ShaderTagId("SRPDefaultUnlit")
        };

        internal CoverShellPass() => renderPassEvent = RenderPassEvent.AfterRenderingOpaques;

        private sealed class Data
        {
            internal RendererListHandle Renderers;
        }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
        {
            UniversalRenderingData rendering = frame.Get<UniversalRenderingData>();
            UniversalCameraData camera = frame.Get<UniversalCameraData>();
            UniversalResourceData resources = frame.Get<UniversalResourceData>();
            var description = new RendererListDesc(Tags, rendering.cullResults, camera.camera)
            {
                renderQueueRange = RenderQueueRange.opaque,
                sortingCriteria = SortingCriteria.CommonOpaque,
                stateBlock = new RenderStateBlock(RenderStateMask.Raster) { rasterState = new RasterState(CullMode.Off) }
            };
            using IRasterRenderGraphBuilder builder = graph.AddRasterRenderPass<Data>("Zetori Cover Shells", out Data data);
            data.Renderers = graph.CreateRendererList(description);
            builder.UseRendererList(data.Renderers);
            builder.SetRenderAttachmentDepth(resources.backBufferDepth, AccessFlags.ReadWrite);
            builder.SetRenderFunc(static (Data pass, RasterGraphContext context) => context.cmd.DrawRendererList(pass.Renderers));
        }
    }
}
