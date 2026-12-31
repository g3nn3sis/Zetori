// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Hud.Styles.Glass
{
    internal static class GlassGrain
    {
        internal const int Size = 128;
        private const int Seed = 7;
        private const int LeastAlpha = 236;
        private const int LeastShade = 205;

        private static Texture2D? texture;

        internal static Texture2D Texture => texture != null ? texture : texture = Create();

        private static Texture2D Create()
        {
            var dice = new System.Random(Seed);
            var pixels = new Color32[Size * Size];
            for (int i = 0; i < pixels.Length; i++)
            {
                byte shade = (byte)dice.Next(LeastShade, 256);
                pixels[i] = new Color32(shade, shade, shade, (byte)dice.Next(LeastAlpha, 256));
            }
            var grain = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Repeat
            };
            grain.SetPixels32(pixels);
            grain.Apply(false, true);
            return grain;
        }
    }
}
