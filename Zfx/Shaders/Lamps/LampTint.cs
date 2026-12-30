// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Shaders.Lamps
{
    internal static class LampTint
    {
        private const float NaturalSplit = 0.72f;
        private const float StrongSplit = 0.93f;
        private const float WarmRed = 1.379f;
        private const float WarmGreen = 0.938f;
        private const float WarmBlue = 0.498f;

        internal static (float R, float G, float B) Soften((float R, float G, float B) color, float kept)
        {
            float amount = (1f - kept) * Strength(color);
            float luma = color.R * 0.2126f + color.G * 0.7152f + color.B * 0.0722f;
            return (Blend(color.R, luma * WarmRed, amount), Blend(color.G, luma * WarmGreen, amount), Blend(color.B, luma * WarmBlue, amount));
        }

        private static float Strength((float R, float G, float B) color)
        {
            float warmest = Math.Max(color.R, color.G);
            float peak = Math.Max(warmest, color.B);
            if (peak <= 0f) return 0f;
            float split = Math.Max((warmest - Math.Min(color.R, color.G)) / Math.Max(warmest, peak * 0.05f), (color.B - warmest) / peak);
            float share = Math.Max(0f, Math.Min(1f, (split - NaturalSplit) / (StrongSplit - NaturalSplit)));
            return share * share * (3f - 2f * share);
        }

        private static float Blend(float from, float to, float amount) => from + (to - from) * amount;
    }
}
