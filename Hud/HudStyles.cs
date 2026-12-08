// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Hud
{
    internal static class HudStyles
    {
        private static readonly HudStyle[] All = (HudStyle[])Enum.GetValues(typeof(HudStyle));

        internal static HudStyle Next(HudStyle style, int step)
        {
            int index = Array.IndexOf(All, style);
            int count = All.Length;
            return All[((index + step) % count + count) % count];
        }

        internal static string Name(HudStyle style) => style.ToString();
    }
}
