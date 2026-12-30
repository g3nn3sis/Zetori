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

namespace Zetori.Zfx.Shaders.Surfaces
{
    internal sealed class SurfaceRecorder
    {
        private const string StereoKeyword = "ZFX_SURFACE_STEREO";
        private const string PassName = "ZFX Surfaces";

        private static readonly ShaderTagId[] Tags =
        {
            new ShaderTagId("UniversalForward"),
            new ShaderTagId("UniversalForwardOnly"),
            new ShaderTagId("SRPDefaultUnlit")
        };

        private readonly Shader shader;

        internal SurfaceRecorder(Shader shader) => this.shader = shader;

        private sealed class Data
        {
            internal RendererListHandle Renderers;
            internal TextureHandle SceneDepth;
            internal Vector4 Size;
            internal SurfaceDetail Detail;
        }

        internal static void UseBothEyes(bool bothEyes)
        {
            if (bothEyes) Shader.EnableKeyword(StereoKeyword);
            else Shader.DisableKeyword(StereoKeyword);
        }

        internal SurfaceTargets Record(RenderGraph graph, ContextContainer frame, TextureHandle sceneDepth, int width, int height, int slices, in SurfaceDetail detail)
        {
            UniversalRenderingData rendering = frame.Get<UniversalRenderingData>();
            UniversalCameraData camera = frame.Get<UniversalCameraData>();
            var targets = new SurfaceTargets
            {
                Albedo = Create(graph, width, height, slices, GraphicsFormat.R8G8B8A8_SRGB, "_Zfx Albedo"),
                Normal = Create(graph, width, height, slices, GraphicsFormat.A2B10G10R10_UNormPack32, "_Zfx Surface Normal"),
                Emission = Create(graph, width, height, slices, GraphicsFormat.B10G11R11_UFloatPack32, "_Zfx Emission"),
                Depth = CreateDepth(graph, width, height, slices)
            };
            if (detail.Level > 0) targets.Relief = Create(graph, width, height, slices, GraphicsFormat.R8G8B8A8_UNorm, "_Zfx Relief");
            var description = new RendererListDesc(Tags, rendering.cullResults, camera.camera)
            {
                renderQueueRange = RenderQueueRange.opaque,
                sortingCriteria = SortingCriteria.CommonOpaque,
                overrideShader = shader,
                overrideShaderPassIndex = 0
            };
            using IRasterRenderGraphBuilder builder = graph.AddRasterRenderPass<Data>(PassName, out Data data);
            data.Renderers = graph.CreateRendererList(description);
            data.SceneDepth = sceneDepth;
            data.Detail = detail;
            data.Size = new Vector4(width, height, 1f / width, 1f / height);
            builder.UseRendererList(data.Renderers);
            builder.UseTexture(sceneDepth);
            builder.AllowGlobalStateModification(true);
            builder.SetRenderAttachment(targets.Albedo, 0);
            builder.SetRenderAttachment(targets.Normal, 1);
            builder.SetRenderAttachment(targets.Emission, 2);
            if (targets.Relief.IsValid()) builder.SetRenderAttachment(targets.Relief, 3);
            builder.SetRenderAttachmentDepth(targets.Depth);
            builder.AllowPassCulling(false);
            builder.SetRenderFunc<Data>(Execute);
            return targets;
        }

        private static void Execute(Data pass, RasterGraphContext context)
        {
            context.cmd.SetGlobalTexture(ZfxShaderIds.SceneDepth, pass.SceneDepth);
            context.cmd.SetGlobalVector(ZfxShaderIds.SurfaceSize, pass.Size);
            pass.Detail.Apply(context.cmd);
            context.cmd.DrawRendererList(pass.Renderers);
        }

        private static TextureHandle Create(RenderGraph graph, int width, int height, int slices, GraphicsFormat format, string name)
        {
            TextureDesc description = Describe(width, height, slices, name);
            description.format = format;
            return graph.CreateTexture(description);
        }

        private static TextureHandle CreateDepth(RenderGraph graph, int width, int height, int slices)
        {
            TextureDesc description = Describe(width, height, slices, "_Zfx Surface Depth");
            description.format = GraphicsFormat.D32_SFloat;
            return graph.CreateTexture(description);
        }

        private static TextureDesc Describe(int width, int height, int slices, string name) => new TextureDesc(width, height)
        {
            dimension = slices > 1 ? TextureDimension.Tex2DArray : TextureDimension.Tex2D,
            slices = slices,
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            msaaSamples = MSAASamples.None,
            clearBuffer = true,
            clearColor = Color.clear,
            name = name
        };
    }
}
