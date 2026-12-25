// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Shared
{
    internal static class Decibels
    {
        internal const float Silence = -96f;
        private const float MeterFloor = -60f;

        internal static float FromGain(float gain) =>
            gain > 0f ? Math.Max(Silence, (float)(20.0 * Math.Log10(gain))) : Silence;

        internal static float ToGain(float decibels) =>
            decibels <= Silence ? 0f : (float)Math.Pow(10.0, decibels / 20.0);

        internal static float Meter(float gain) => Math.Max(0f, 1f - FromGain(gain) / MeterFloor);
    }
}
