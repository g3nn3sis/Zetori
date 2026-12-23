// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Looks
{
    internal readonly struct ZfxBudget
    {
        private const float ReferencePixels = 1920f * 1080f;
        private const float SmallestScale = 0.25f;

        internal readonly float TraceScale;
        internal readonly int Rays;
        internal readonly int RaySteps;
        internal readonly int ShadowSteps;
        internal readonly int ReflectionSteps;
        internal readonly int DenoisePasses;
        internal readonly int BloomLevels;
        internal readonly int SunRaySamples;

        private ZfxBudget(float traceScale, int rays, int raySteps, int shadowSteps, int reflectionSteps, int denoisePasses, int bloomLevels, int sunRaySamples)
        {
            TraceScale = traceScale;
            Rays = rays;
            RaySteps = raySteps;
            ShadowSteps = shadowSteps;
            ReflectionSteps = reflectionSteps;
            DenoisePasses = denoisePasses;
            BloomLevels = bloomLevels;
            SunRaySamples = sunRaySamples;
        }

        internal float ScaleFor(int width, int height)
        {
            float share = (float)Math.Sqrt(ReferencePixels / Math.Max(1f, (float)width * height));
            return Math.Max(SmallestScale, TraceScale * Math.Min(1f, share));
        }

        internal static ZfxBudget For(ZfxQuality quality) => quality switch
        {
            ZfxQuality.Performance => new ZfxBudget(1f / 3f, 1, 6, 6, 10, 2, 4, 12),
            ZfxQuality.Balanced => new ZfxBudget(0.5f, 1, 9, 10, 18, 3, 5, 18),
            ZfxQuality.Quality => new ZfxBudget(0.5f, 2, 12, 14, 28, 3, 6, 26),
            _ => new ZfxBudget(2f / 3f, 3, 16, 20, 44, 3, 6, 36)
        };
    }
}
