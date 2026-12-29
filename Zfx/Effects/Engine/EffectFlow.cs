// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Effects.Engine
{
    internal struct EffectFlow
    {
        private const float MostOwed = 4f;

        private float owed;

        internal int Take(float amount)
        {
            if (amount <= 0f) return 0;
            owed = Math.Min(owed + amount, MostOwed);
            int whole = (int)owed;
            owed -= whole;
            return whole;
        }
    }
}
