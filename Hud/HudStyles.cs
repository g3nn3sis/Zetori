// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Hud
{
    internal static class HudStyles
    {
        internal static readonly IReadOnlyList<HudStyle> Shared = new[] { HudStyle.Classic, HudStyle.Broadcast, HudStyle.Glass };

        internal static readonly IReadOnlyList<HudStyle> ForScoreboard = new[] { HudStyle.Classic, HudStyle.Broadcast, HudStyle.League, HudStyle.Glass };

        internal static HudStyle Next(HudStyle style, int step) => Next(style, step, Shared);

        internal static HudStyle Next(HudStyle style, int step, IReadOnlyList<HudStyle> styles)
        {
            int count = styles.Count;
            int index = IndexOf(styles, style);
            if (index < 0) return styles[0];
            return styles[((index + step) % count + count) % count];
        }

        internal static string Name(HudStyle style) => style.ToString();

        private static int IndexOf(IReadOnlyList<HudStyle> styles, HudStyle style)
        {
            for (int i = 0; i < styles.Count; i++)
                if (styles[i] == style) return i;
            return -1;
        }
    }
}
