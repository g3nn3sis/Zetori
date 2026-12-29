// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Effects.Engine.Ground
{
    internal static class SnowGround
    {
        private const float LeastBrightness = 0.78f;
        private const float MostColor = 0.16f;
        private const float LongestPrint = 32f;
        private const float ShortestPrint = 6f;

        internal static bool Is(float red, float green, float blue)
        {
            float low = Math.Min(red, Math.Min(green, blue));
            float high = Math.Max(red, Math.Max(green, blue));
            return low >= LeastBrightness && high - low <= MostColor && blue >= red - 0.04f;
        }

        internal static float PrintSeconds(float fullness) => LongestPrint + (ShortestPrint - LongestPrint) * Math.Min(1f, Math.Max(0f, fullness * 1.25f));
    }
}
