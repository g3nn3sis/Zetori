// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace Zetori.Zfx.Shaders.Rendering
{
    internal sealed class OpaquePass : ScriptableRenderPass
    {
        internal OpaquePass()
        {
            renderPassEvent = RenderPassEvent.AfterRenderingSkybox;
            requiresIntermediateTexture = true;
        }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
        {
            var resources = frameData.Get<UniversalResourceData>();
            if (resources.isActiveTargetBackBuffer || !resources.activeColorTexture.IsValid()) return;
            TextureHandle source = resources.activeColorTexture;
            TextureDesc description = graph.GetTextureDesc(source);
            description.name = "_Zfx Opaque Picture";
            description.clearBuffer = false;
            description.msaaSamples = MSAASamples.None;
            description.filterMode = FilterMode.Point;
            TextureHandle copy = graph.CreateTexture(description);
            graph.AddBlitPass(source, copy, Vector2.one, Vector2.zero, filterMode: RenderGraphUtils.BlitFilterMode.ClampNearest, passName: "ZFX Opaque Picture");
            frameData.GetOrCreate<OpaquePicture>().Color = copy;
        }
    }
}
