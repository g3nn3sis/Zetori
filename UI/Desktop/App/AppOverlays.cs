// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Base.Config;
using Zetori.UI.Sections;

namespace Zetori.UI.Desktop.App
{
    internal static class AppOverlays
    {
        internal static readonly SectionId[] All =
        {
            SectionId.Nametag, SectionId.Leaderboard, SectionId.Scoreboard, SectionId.KillFeed, SectionId.ClosestLava, SectionId.MiniMap
        };

        internal static ConfigEntry<bool> Switch(SectionId id) => id switch
        {
            SectionId.Nametag => CasterConfig.NameTags,
            SectionId.Leaderboard => CasterConfig.LeaderboardEnabled,
            SectionId.Scoreboard => CasterConfig.ScoreboardEnabled,
            SectionId.KillFeed => CasterConfig.KillFeedEnabled,
            SectionId.ClosestLava => CasterConfig.ClosestLavaEnabled,
            _ => CasterConfig.MiniMapEnabled
        };
    }
}
