// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Mic.Ducking
{
    internal readonly struct DuckingProfile
    {
        internal DuckingProfile(float threshold, float hysteresis, float reduction, float attack, float hold, float release)
        {
            Threshold = Within(threshold, -80f, 0f);
            Hysteresis = Within(hysteresis, 0f, 24f);
            Reduction = Within(reduction, 0f, 60f);
            Attack = Within(attack, 0f, 2f);
            Hold = Within(hold, 0f, 5f);
            Release = Within(release, 0f, 5f);
        }

        internal float Threshold { get; }
        internal float Hysteresis { get; }
        internal float Reduction { get; }
        internal float Attack { get; }
        internal float Hold { get; }
        internal float Release { get; }

        private static float Within(float value, float minimum, float maximum) =>
            float.IsNaN(value) ? minimum : Math.Max(minimum, Math.Min(maximum, value));
    }
}
