// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Obs
{
    internal sealed class ObsBackoff
    {
        private static readonly int[] seconds = { 1, 2, 4, 8, 15, 30 };

        private int step;

        internal TimeSpan Next()
        {
            TimeSpan wait = TimeSpan.FromSeconds(seconds[step]);
            if (step < seconds.Length - 1) step++;
            return wait;
        }

        internal void Reset() => step = 0;
    }
}
