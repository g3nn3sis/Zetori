// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Zetori.Zfx.Effects.Engine.Skins
{
    internal sealed class TaggedSkinPass : ScriptableRenderPass
    {
        private const string PassName = "ZFX Tagged Skins";

        private readonly TaggedSkins skins;

        internal TaggedSkinPass(TaggedSkins skins)
        {
            this.skins = skins;
            renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;
        }

        private sealed class Data
        {
            internal TaggedSkins Skins = null!;
            internal Camera Camera = null!;
        }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
        {
            var resources = frameData.Get<UniversalResourceData>();
            if (!resources.activeColorTexture.IsValid() || !resources.activeDepthTexture.IsValid()) return;
            using IRasterRenderGraphBuilder builder = graph.AddRasterRenderPass<Data>(PassName, out Data data);
            data.Skins = skins;
            data.Camera = frameData.Get<UniversalCameraData>().camera;
            builder.SetRenderAttachment(resources.activeColorTexture, 0);
            builder.SetRenderAttachmentDepth(resources.activeDepthTexture, AccessFlags.Read);
            builder.AllowPassCulling(false);
            builder.SetRenderFunc<Data>(Execute);
        }

        private static void Execute(Data pass, RasterGraphContext context)
        {
            IReadOnlyList<DressedBody> worn = pass.Skins.Worn;
            for (int i = 0; i < worn.Count; i++)
            {
                DressedBody body = worn[i];
                if (body.IsShownTo(pass.Camera)) context.cmd.DrawRenderer(body.Body, body.Material, 0, 0);
            }
        }
    }
}
