// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Hud
{
    internal static class HudStyles
    {
        internal static readonly IReadOnlyList<HudStyle> Shared = new[] { HudStyle.Glass, HudStyle.Classic };

        internal static readonly IReadOnlyList<HudStyle> ForScoreboard = new[] { HudStyle.Glass, HudStyle.Classic, HudStyle.League };

        internal static string Name(HudStyle style) => style.ToString();
    }
}
