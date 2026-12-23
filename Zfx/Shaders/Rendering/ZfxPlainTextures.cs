// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Shaders.Rendering
{
    internal static class ZfxPlainTextures
    {
        private static Texture2DArray? whiteEyes;
        private static Texture2DArray? blackEyes;

        internal static Texture For(int id, bool bothEyes)
        {
            bool white = id == ZfxShaderIds.Light || id == ZfxShaderIds.Shadow;
            if (!bothEyes) return white ? Texture2D.whiteTexture : Texture2D.blackTexture;
            if (white) return whiteEyes != null ? whiteEyes : whiteEyes = Create(Color.white);
            return blackEyes != null ? blackEyes : blackEyes = Create(Color.clear);
        }

        private static Texture2DArray Create(Color color)
        {
            var texture = new Texture2DArray(1, 1, 2, TextureFormat.RGBA32, false) { name = "_Zetori Plain", hideFlags = HideFlags.HideAndDontSave };
            for (int eye = 0; eye < texture.depth; eye++) texture.SetPixels(new[] { color }, eye);
            texture.Apply(false);
            return texture;
        }
    }
}
