// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;

namespace Zetori.Hud
{
    internal static class FormerHudStyles
    {
        private const string Broadcast = "Broadcast";

        private static readonly HashSet<(string Section, string Key)> Settings = new HashSet<(string Section, string Key)>
        {
            ("Leaderboard", "Style"), ("Scoreboard", "Style"), ("KillFeed", "Style"), ("ClosestLava", "Style")
        };

        internal static string Renew(string settings, HudStyle replacement) =>
            ConfigFormat.ReplaceValue(settings, Settings, Broadcast, replacement.ToString());
    }
}
