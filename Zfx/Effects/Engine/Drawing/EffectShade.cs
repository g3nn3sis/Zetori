// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Zfx.Shaders.Cover;

namespace Zetori.Zfx.Effects.Engine.Drawing
{
    internal static class EffectShade
    {
        private static readonly int Cover = Shader.PropertyToID("_ZfxEffectCover");
        private static readonly int CoverMap = Shader.PropertyToID("_ZfxEffectCoverMap");
        private static readonly int CoverRange = Shader.PropertyToID("_ZfxEffectCoverRange");

        internal static void Apply(in SunShade shade)
        {
            bool known = shade.Map != null;
            Shader.SetGlobalTexture(Cover, known ? shade.Map : Texture2D.blackTexture);
            Shader.SetGlobalMatrix(CoverMap, shade.WorldToMap);
            Shader.SetGlobalFloat(CoverRange, known ? CoverSpan.Near.DepthRange : 0f);
        }
    }
}
