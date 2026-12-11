// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Hud.Layout;

namespace Zetori.Hud.Looks
{
    internal static class HudLooks
    {
        internal static readonly HudLook Clean = new HudLook(
            "Clean",
            "A compact scoreboard at the top centre and nothing else.",
            OverlayLook.Show(HudStyle.Classic, HudPosition.TopCenter, 0.85f),
            OverlayLook.Off,
            OverlayLook.Off,
            OverlayLook.Off);

        internal static readonly HudLook Tournament = new HudLook(
            "Tournament",
            "A League scoreboard at the top centre, the leaderboard bottom left and the kill feed top right.",
            OverlayLook.Show(HudStyle.League, HudPosition.TopCenter, 1.1f),
            OverlayLook.Show(HudStyle.Broadcast, HudPosition.BottomLeft, 0.9f),
            OverlayLook.Show(HudStyle.Broadcast, HudPosition.TopRight, 0.9f),
            OverlayLook.Off);

        internal static readonly HudLook Creator = new HudLook(
            "Creator",
            "A small score near the top centre that survives a vertical crop of the recording.",
            OverlayLook.Show(HudStyle.Classic, HudPosition.TopCenter, 0.65f, 0f, -64f),
            OverlayLook.Off,
            OverlayLook.Off,
            OverlayLook.Off);

        internal static readonly IReadOnlyList<HudLook> All = new[] { Clean, Tournament, Creator };

        internal static bool Supports(LookOverlay overlay, HudStyle style) =>
            (overlay == LookOverlay.Scoreboard ? HudStyles.ForScoreboard : HudStyles.Shared).Contains(style);

        internal static bool HasPosition(LookOverlay overlay) => overlay != LookOverlay.ClosestLava;

        internal static HudSlot? SlotOf(LookOverlay overlay) => overlay switch
        {
            LookOverlay.Scoreboard => HudSlot.Scoreboard,
            LookOverlay.Leaderboard => HudSlot.Leaderboard,
            LookOverlay.KillFeed => HudSlot.KillFeed,
            LookOverlay.MiniMap => HudSlot.MiniMap,
            _ => null
        };
    }
}
