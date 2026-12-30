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

        private const int SurfacePass = 0;
        private const int BlankPass = 1;

        private readonly TaggedSkins skins;
        private readonly bool blanks;

        internal TaggedSkinPass(TaggedSkins skins, bool blanks)
        {
            this.skins = skins;
            this.blanks = blanks;
            renderPassEvent = blanks ? RenderPassEvent.AfterRenderingOpaques : RenderPassEvent.BeforeRenderingTransparents;
        }

        private sealed class Data
        {
            internal TaggedSkins Skins = null!;
            internal Camera Camera = null!;
            internal int Pass;
        }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
        {
            var resources = frameData.Get<UniversalResourceData>();
            if (!resources.activeColorTexture.IsValid() || !resources.activeDepthTexture.IsValid()) return;
            using IRasterRenderGraphBuilder builder = graph.AddRasterRenderPass<Data>(PassName, out Data data);
            data.Skins = skins;
            data.Pass = blanks ? BlankPass : SurfacePass;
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
                if (body.IsShownTo(pass.Camera)) context.cmd.DrawRenderer(body.Body, body.Material, 0, pass.Pass);
            }
        }
    }
}
