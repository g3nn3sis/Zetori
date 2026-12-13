// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Shared
{
    internal sealed class Cadence
    {
        private readonly float interval;
        private float next;

        internal Cadence(float timesPerSecond) => interval = 1f / timesPerSecond;

        internal bool Due(float now)
        {
            if (now < next) return false;
            next = now < next + interval ? next + interval : now + interval;
            return true;
        }

        internal void Reset() => next = 0f;
    }
}
