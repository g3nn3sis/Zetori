// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Effects.Engine.Ground
{
    internal static class SnowGround
    {
        private const string SnowStep = "snowstep";
        private const float LongestPrint = 32f;
        private const float ShortestPrint = 6f;

        internal static bool Is(string? tapSound) => tapSound != null && tapSound.StartsWith(SnowStep, StringComparison.OrdinalIgnoreCase);

        internal static float PrintSeconds(float fullness) => LongestPrint + (ShortestPrint - LongestPrint) * Math.Min(1f, Math.Max(0f, fullness * 1.25f));
    }
}
