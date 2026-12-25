// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace Zetori.GameCamera.Feed
{
    internal sealed class CameraFeedPass : ScriptableRenderPass, IDisposable
    {
        private readonly RTHandle target;

        internal CameraFeedPass(RenderTexture picture)
        {
            target = RTHandles.Alloc(picture);
            renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing + 1;
            requiresIntermediateTexture = true;
        }

        internal bool Copying { get; set; }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
        {
            var resources = frameData.Get<UniversalResourceData>();
            if (!Copying || resources.isActiveTargetBackBuffer) return;
            graph.AddBlitPass(resources.activeColorTexture, graph.ImportTexture(target), Vector2.one, Vector2.zero, passName: "Zetori Camera Feed");
        }

        public void Dispose() => target.Release();
    }
}
