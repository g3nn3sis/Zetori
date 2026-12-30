// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Base.Config;

namespace Zetori.UI.Desktop.App
{
    internal static class AppOverlays
    {
        internal static readonly PanelId[] All =
        {
            PanelId.Nametag, PanelId.Leaderboard, PanelId.Scoreboard, PanelId.KillFeed, PanelId.ClosestLava, PanelId.MiniMap
        };

        internal static ConfigEntry<bool> Switch(PanelId id) => id switch
        {
            PanelId.Nametag => CasterConfig.NameTags,
            PanelId.Leaderboard => CasterConfig.LeaderboardEnabled,
            PanelId.Scoreboard => CasterConfig.ScoreboardEnabled,
            PanelId.KillFeed => CasterConfig.KillFeedEnabled,
            PanelId.ClosestLava => CasterConfig.ClosestLavaEnabled,
            _ => CasterConfig.MiniMapEnabled
        };
    }
}
