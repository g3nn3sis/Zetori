// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Sky.Live
{
    internal readonly struct NightPlan
    {
        private const int MoonCycle = 8;
        private const int MoonStride = 3;
        private const float LeastClouds = 0.2f;
        private const float MostClouds = 0.5f;

        internal readonly long Night;
        internal readonly float MoonPhase;
        internal readonly float Clouds;
        internal readonly float Seed;
        internal readonly float GalaxyTilt;
        internal readonly float GalaxyTurn;

        private NightPlan(long night)
        {
            Night = night;
            MoonPhase = (float)((night % MoonCycle + MoonCycle) * MoonStride % MoonCycle) / MoonCycle;
            Clouds = Between(night, 1, LeastClouds, MostClouds);
            Seed = Between(night, 2, 1f, 200f);
            GalaxyTilt = Between(night, 3, 20f, 65f);
            GalaxyTurn = Between(night, 4, 0f, 360f);
        }

        internal float MoonLight => 0.5f - 0.5f * (float)Math.Cos(2.0 * Math.PI * MoonPhase);

        internal static NightPlan For(long night) => new NightPlan(night);

        internal static long NightAt(long day, float slot) => slot < 1f ? day - 1 : day;

        private static float Between(long night, int purpose, float least, float most)
        {
            unchecked
            {
                ulong value = (ulong)night * 0x9E3779B97F4A7C15UL + (ulong)purpose * 0xBF58476D1CE4E5B9UL;
                value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
                value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
                value ^= value >> 31;
                return least + (most - least) * ((value >> 40) / (float)(1 << 24));
            }
        }
    }
}
