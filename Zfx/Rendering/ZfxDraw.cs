// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Rendering.RenderGraphModule;

namespace Zetori.Zfx.Rendering
{
    internal sealed class ZfxDraw
    {
        private const int MaximumInputs = 9;

        private static readonly MaterialPropertyBlock Properties = new MaterialPropertyBlock();

        private readonly int[] ids = new int[MaximumInputs];
        private readonly TextureHandle[] textures = new TextureHandle[MaximumInputs];
        private Material material = null!;
        private int step;
        private int count;
        private Vector4 size;
        private Vector4 targetSize;

        internal void Begin(Material source, ZfxStep pass, Vector4 sourceSize, Vector4 target)
        {
            material = source;
            step = (int)pass;
            count = 0;
            size = sourceSize;
            targetSize = target;
        }

        internal void Bind(int id, TextureHandle texture)
        {
            ids[count] = id;
            textures[count] = texture;
            count++;
        }

        internal static void Execute(ZfxDraw draw, RasterGraphContext context)
        {
            Properties.Clear();
            for (int i = 0; i < draw.count; i++) Properties.SetTexture(draw.ids[i], draw.textures[i]);
            Properties.SetVector(ZfxShaderIds.Size, draw.size);
            Properties.SetVector(ZfxShaderIds.TargetSize, draw.targetSize);
            context.cmd.DrawProcedural(Matrix4x4.identity, draw.material, draw.step, MeshTopology.Triangles, 3, 1, Properties);
        }
    }
}
