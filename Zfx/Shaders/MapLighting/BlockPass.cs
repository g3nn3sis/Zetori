// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RendererUtils;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;
using Zetori.Zfx.Shaders.Rendering;

namespace Zetori.Zfx.Shaders.MapLighting
{
    internal sealed class BlockPass : ScriptableRenderPass
    {
        private const int WrittenSlot = 1;

        private static readonly ShaderTagId[] Tags =
        {
            new ShaderTagId("UniversalForward"),
            new ShaderTagId("UniversalForwardOnly"),
            new ShaderTagId("SRPDefaultUnlit")
        };

        private readonly Shader shader;
        private RTHandle? written;
        private Vector4 start;

        internal BlockPass(Shader shader)
        {
            this.shader = shader;
            renderPassEvent = RenderPassEvent.AfterRenderingOpaques;
        }

        private sealed class Data
        {
            internal RendererListHandle Renderers;
            internal Vector4 Start;
        }

        internal void Aim(RTHandle blocks, Vector4 gridStart)
        {
            written = blocks;
            start = gridStart;
        }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
        {
            if (written == null) return;
            UniversalRenderingData rendering = frame.Get<UniversalRenderingData>();
            UniversalCameraData camera = frame.Get<UniversalCameraData>();
            UniversalResourceData resources = frame.Get<UniversalResourceData>();
            var description = new RendererListDesc(Tags, rendering.cullResults, camera.camera)
            {
                renderQueueRange = RenderQueueRange.opaque,
                sortingCriteria = SortingCriteria.CommonOpaque,
                overrideShader = shader,
                overrideShaderPassIndex = 0
            };
            using IRasterRenderGraphBuilder builder = graph.AddRasterRenderPass<Data>("ZFX Blocks", out Data data);
            data.Renderers = graph.CreateRendererList(description);
            data.Start = start;
            builder.UseRendererList(data.Renderers);
            builder.SetRenderAttachment(resources.activeColorTexture, 0);
            builder.SetRandomAccessAttachment(graph.ImportTexture(written), WrittenSlot);
            builder.AllowGlobalStateModification(true);
            builder.AllowPassCulling(false);
            builder.SetRenderFunc(static (Data pass, RasterGraphContext context) =>
            {
                context.cmd.SetGlobalVector(ZfxShaderIds.GridStart, pass.Start);
                context.cmd.DrawRendererList(pass.Renderers);
            });
        }
    }
}
