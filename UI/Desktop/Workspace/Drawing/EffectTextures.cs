// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace.Drawing
{
    internal static class EffectTextures
    {
        internal static (byte, byte, byte, byte)[] GlowPixels(int size, int radius, int blur) =>
            Shade(size, (x, y) =>
            {
                float distance = Textures.RoundedDistance(x - blur, y - blur, size - blur * 2, size - blur * 2, radius);
                if (distance <= 0) return Math.Max(0, 1 + distance);
                float fade = Math.Max(0, 1 - distance / blur);
                return fade * fade * fade;
            });

        internal static (byte, byte, byte, byte)[] RadialPixels(int size) =>
            Shade(size, (x, y) =>
            {
                float dx = x * 2 / size - 1, dy = y * 2 / size - 1;
                float fade = Math.Max(0, 1 - (float)Math.Sqrt(dx * dx + dy * dy));
                return fade * fade * (3 - 2 * fade);
            });

        internal static (byte, byte, byte, byte)[] NoisePixels(int size, uint seed)
        {
            var pixels = new (byte, byte, byte, byte)[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                seed = seed * 1664525 + 1013904223;
                byte tone = (seed >> 31) == 0 ? (byte)0 : (byte)255;
                pixels[i] = (tone, tone, tone, (byte)(seed >> 16));
            }
            return pixels;
        }

        private static (byte, byte, byte, byte)[] Shade(int size, Func<float, float, float> alpha)
        {
            var pixels = new (byte, byte, byte, byte)[size * size];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = (255, 255, 255, (byte)Math.Round(255 * Math.Max(0, Math.Min(1, alpha(i % size + 0.5f, i / size + 0.5f)))));
            return pixels;
        }
    }
}
