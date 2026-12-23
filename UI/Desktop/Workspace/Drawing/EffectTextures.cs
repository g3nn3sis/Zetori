// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Workspace.Drawing
{
    internal static class EffectTextures
    {
        internal const int AuroraSize = 32;
        private const float LightX = -0.5f, LightY = 0.866f;

        internal static (byte, byte, byte, byte)[] GlowPixels(int size, int radius, int blur) =>
            Shade(size, (x, y) =>
            {
                float distance = Textures.RoundedDistance(x - blur, y - blur, size - blur * 2, size - blur * 2, radius);
                if (distance <= 0) return Math.Max(0, 1 + distance);
                float fade = Math.Max(0, 1 - distance / blur);
                return fade * fade * fade;
            });

        internal static (byte, byte, byte, byte)[] RimPixels(int size, int radius, float thickness, float depth) =>
            Shade(size, (x, y) =>
            {
                float inside = -Textures.RoundedDistance(x, y, size, size, radius);
                float coverage = Math.Min(1, inside + 0.5f);
                if (coverage <= 0) return 0;
                float light = Light(x, y, size, Math.Max(radius, depth));
                float line = Math.Max(0, Math.Min(1, thickness - inside + 0.5f)) * (0.16f + 0.84f * light);
                float bevel = Math.Max(0, 1 - inside / depth);
                return coverage * Math.Min(1, line + bevel * bevel * (0.05f + 0.2f * light));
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

        internal static (byte, byte, byte, byte)[] ScanlinePixels() =>
            new (byte, byte, byte, byte)[] { (255, 255, 255, 0), (255, 255, 255, 60), (255, 255, 255, 255), (255, 255, 255, 60) };

        internal static void Aurora(Color32[] pixels, int size, float time, Color first, Color second)
        {
            for (int i = 0; i < pixels.Length; i++)
            {
                var (mix, alpha) = EffectMath.Aurora((i % size + 0.5f) / size, (i / size + 0.5f) / size, time);
                Color color = Color.Lerp(first, second, mix);
                color.a = alpha;
                pixels[i] = color;
            }
        }

        private static float Light(float x, float y, int size, float radius)
        {
            float half = size * 0.5f, dx = x - half, dy = y - half;
            float ox = Math.Max(Math.Abs(dx) - (half - radius), 0), oy = Math.Max(Math.Abs(dy) - (half - radius), 0);
            float length = (float)Math.Sqrt(ox * ox + oy * oy);
            if (length <= 0) return 0;
            float facing = (Math.Sign(dx) * ox * LightX + Math.Sign(dy) * oy * LightY) / length;
            return facing > 0 ? facing * facing : 0.55f * facing * facing;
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
