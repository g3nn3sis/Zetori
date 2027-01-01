// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Sections.Controls
{
    internal static class SteppedValue
    {
        private const int Decimals = 5;

        internal static float Stored(float shown, float step, float scale) =>
            (float)Math.Round(Math.Round(shown / (double)step) * step * scale, Decimals);
    }
}
