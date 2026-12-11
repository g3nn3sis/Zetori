// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Hud.Looks
{
    internal sealed class HudLook
    {
        private readonly OverlayLook[] overlays = new OverlayLook[(int)LookOverlay.Count];

        internal HudLook(string name, string description, OverlayLook scoreboard, OverlayLook leaderboard, OverlayLook killFeed, OverlayLook closestLava)
        {
            Name = name;
            Description = description;
            overlays[(int)LookOverlay.Scoreboard] = scoreboard;
            overlays[(int)LookOverlay.Leaderboard] = leaderboard;
            overlays[(int)LookOverlay.KillFeed] = killFeed;
            overlays[(int)LookOverlay.ClosestLava] = closestLava;
        }

        internal string Name { get; }

        internal string Description { get; }

        internal OverlayLook this[LookOverlay overlay] => overlays[(int)overlay];
    }
}
