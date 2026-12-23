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
        internal readonly float GalaxyHeight;
        internal readonly float GalaxyTurn;
        internal readonly float GalaxyRoll;

        private NightPlan(long night)
        {
            Night = night;
            MoonPhase = (float)((night % MoonCycle + MoonCycle) * MoonStride % MoonCycle) / MoonCycle;
            Clouds = Between(night, 1, LeastClouds, MostClouds);
            Seed = Between(night, 2, 1f, 200f);
            GalaxyHeight = Between(night, 3, 22f, 48f);
            GalaxyTurn = Between(night, 4, 0f, 360f);
            GalaxyRoll = Between(night, 5, 25f, 65f) * (Between(night, 6, 0f, 1f) < 0.5f ? -1f : 1f);
        }

        internal static float LightOf(float phase) => 0.5f - 0.5f * (float)Math.Cos(2.0 * Math.PI * phase);

        internal float PhaseFor(MoonChoice choice) => choice switch
        {
            MoonChoice.None => 0f,
            MoonChoice.Crescent => 0.14f,
            MoonChoice.Half => 0.27f,
            MoonChoice.Full => 0.5f,
            _ => MoonPhase
        };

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
