// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using Zetori.Zfx.Shaders.Looks;

namespace Zetori.Zfx.Shaders.Rendering
{
    internal sealed partial class ZfxView
    {
        private bool Fuses => eased && !Relights;

        private TextureHandle RecordFused(RenderGraph graph, TextureHandle color, TextureHandle depth, GraphicsFormat format, bool smooths)
        {
            SetRelit(false);
            bool glows = look.Uses(ZfxControl.Bloom);
            material.SetVector(ZfxShaderIds.Fuse, new Vector4(Shades ? 1f : 0f, smooths ? 1f : 0f, look[ZfxControl.OwnLight] * environment.Night, 0f));
            TextureHandle picture = Shades || glows || Meters ? RecordShrink(graph, color, format) : TextureHandle.nullHandle;
            Shading shading = Shades ? RecordShade(graph, depth, ref picture) : default;
            TextureHandle meter = Meters ? RecordMeter(graph, picture, depth) : TextureHandle.nullHandle;
            TextureHandle bloom = glows ? RecordBloom(graph, picture, halfSize, halfSize, budget.BloomLevels - 1) : TextureHandle.nullHandle;

            TextureHandle fused = Create(graph, fullSize, format, "_Zfx Fused");
            Read(ZfxShaderIds.Source, color);
            Read(ZfxShaderIds.Depth, depth);
            Read(ZfxShaderIds.HalfDepth, shading.Depth);
            Read(ZfxShaderIds.Filter, shading.Filter);
            Read(ZfxShaderIds.Gain, shading.Gain);
            Read(ZfxShaderIds.Veil, shading.Veil);
            Read(ZfxShaderIds.Bloom, bloom);
            Read(ZfxShaderIds.Meter, meter);
            Draw(graph, ZfxStep.Fuse, fused, TextureHandle.nullHandle, fullSize, fullSize);
            return fused;
        }

        private Shading RecordShade(RenderGraph graph, TextureHandle depth, ref TextureHandle picture)
        {
            TextureHandle halfDepth = RecordGeometry(graph, depth, out TextureHandle normal);
            RecordRayTracing(graph, picture, halfDepth, normal, out TextureHandle light, out TextureHandle shadow, out TextureHandle reflection);
            TextureHandle glow = Rooms ? RecordGlowAround(graph, picture) : TextureHandle.nullHandle;
            TextureHandle rays = CastsRays ? RecordRays(graph, picture, halfDepth) : TextureHandle.nullHandle;
            TextureHandle shafts = CastsShafts ? RecordShafts(graph, halfDepth) : TextureHandle.nullHandle;
            var shading = new Shading
            {
                Depth = halfDepth,
                Filter = Create(graph, halfSize, GraphicsFormat.B10G11R11_UFloatPack32, "_Zfx Filter"),
                Gain = Create(graph, halfSize, GraphicsFormat.B10G11R11_UFloatPack32, "_Zfx Gain"),
                Veil = Create(graph, halfSize, GraphicsFormat.B10G11R11_UFloatPack32, "_Zfx Veil")
            };
            TextureHandle shaded = Create(graph, halfSize, GraphicsFormat.B10G11R11_UFloatPack32, "_Zfx Shaded Picture");
            Read(ZfxShaderIds.Source, picture);
            Read(ZfxShaderIds.Depth, depth);
            Read(ZfxShaderIds.HalfDepth, halfDepth);
            Read(ZfxShaderIds.HalfNormal, normal);
            Read(ZfxShaderIds.Light, light);
            Read(ZfxShaderIds.Shadow, shadow);
            Read(ZfxShaderIds.GlowAround, glow);
            Read(ZfxShaderIds.Reflection, reflection);
            Read(ZfxShaderIds.Rays, rays);
            Read(ZfxShaderIds.Shafts, shafts);
            Draw(graph, ZfxStep.Shade, shading.Filter, shading.Gain, fullSize, halfSize, shading.Veil, shaded);
            picture = shaded;
            return shading;
        }

        private struct Shading
        {
            internal TextureHandle Depth;
            internal TextureHandle Filter;
            internal TextureHandle Gain;
            internal TextureHandle Veil;
        }
    }
}
