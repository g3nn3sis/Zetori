// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Rendering;
using Zetori.Zfx.Shaders.Rendering;

namespace Zetori.Zfx.Shaders.Surfaces
{
    internal readonly struct SurfaceDetail
    {
        private readonly Texture? kinds;
        private readonly Texture? masks;
        private readonly Texture? layers;
        private readonly Vector4[]? shapes;
        private readonly Vector4 settings;

        private SurfaceDetail(in ZfxEnvironment environment, int level, float strength)
        {
            Level = level;
            kinds = environment.Kinds;
            masks = environment.KindMasks;
            layers = environment.MaterialLayers;
            shapes = environment.KindShapes;
            settings = new Vector4(level, strength, environment.KindCount, 0f);
        }

        internal int Level { get; }

        internal static SurfaceDetail From(in ZfxEnvironment environment, int level, float strength) =>
            level > 0 && environment.KindCount > 0 && environment.Kinds != null && environment.KindMasks != null && environment.MaterialLayers != null
                ? new SurfaceDetail(environment, level, strength)
                : default;

        internal void Apply(RasterCommandBuffer commands)
        {
            commands.SetGlobalVector(ZfxShaderIds.Material, settings);
            if (Level == 0) return;
            Shader.SetGlobalTexture(ZfxShaderIds.Kinds, kinds);
            Shader.SetGlobalTexture(ZfxShaderIds.KindMasks, masks);
            Shader.SetGlobalTexture(ZfxShaderIds.Layers, layers);
            Shader.SetGlobalVectorArray(ZfxShaderIds.KindShapes, shapes);
        }
    }
}
