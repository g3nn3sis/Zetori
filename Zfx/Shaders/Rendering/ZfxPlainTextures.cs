// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Shaders.Rendering
{
    internal static class ZfxPlainTextures
    {
        private static readonly Color Unlit = Color.black;

        private static Texture2D? unlit;
        private static Texture2DArray? unlitEyes;
        private static Texture2DArray? whiteEyes;
        private static Texture2DArray? blackEyes;

        internal static Texture For(int id, bool bothEyes)
        {
            if (id == ZfxShaderIds.Light) return bothEyes ? Eyes(ref unlitEyes, Unlit) : Single(ref unlit, Unlit);
            bool white = id == ZfxShaderIds.Shadow || id == ZfxShaderIds.Uncovered;
            if (!bothEyes) return white ? Texture2D.whiteTexture : Texture2D.blackTexture;
            return white ? Eyes(ref whiteEyes, Color.white) : Eyes(ref blackEyes, Color.clear);
        }

        private static Texture2D Single(ref Texture2D? texture, Color color)
        {
            if (texture != null) return texture;
            texture = new Texture2D(1, 1, TextureFormat.RGBA32, false) { name = "_Zetori Plain", hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixel(0, 0, color);
            texture.Apply(false);
            return texture;
        }

        private static Texture2DArray Eyes(ref Texture2DArray? texture, Color color)
        {
            if (texture != null) return texture;
            texture = new Texture2DArray(1, 1, 2, TextureFormat.RGBA32, false) { name = "_Zetori Plain", hideFlags = HideFlags.HideAndDontSave };
            for (int eye = 0; eye < texture.depth; eye++) texture.SetPixels(new[] { color }, eye);
            texture.Apply(false);
            return texture;
        }
    }
}
