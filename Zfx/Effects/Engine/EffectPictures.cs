// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Engine
{
    internal static class EffectPictures
    {
        private static readonly int ColorSource = Shader.PropertyToID("_ColorSource");
        private static readonly int[] Pictures = { Shader.PropertyToID("_MainTex"), Shader.PropertyToID("_BaseMap"), Shader.PropertyToID("_BaseMap_Atlas") };

        internal static bool IsPictured(Material material)
        {
            if (material.HasInteger(ColorSource) && material.GetInteger(ColorSource) == 0) return false;
            foreach (int picture in Pictures)
                if (material.HasTexture(picture) && material.GetTexture(picture) != null) return true;
            return false;
        }
    }
}
