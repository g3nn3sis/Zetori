// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Cheats.Signals
{
    internal sealed class RawStatsWatch
    {
        internal const float IntervalSeconds = 1f;

        private RawStats? last;
        private float nextAllowed = float.NegativeInfinity;

        internal bool IsNew(float now, RawStats stats)
        {
            if (now < nextAllowed || (last is RawStats previous && previous.SameSettings(stats))) return false;
            last = stats;
            nextAllowed = now + IntervalSeconds;
            return true;
        }

        internal void Reset()
        {
            last = null;
            nextAllowed = float.NegativeInfinity;
        }
    }
}
