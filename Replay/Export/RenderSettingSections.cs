// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Base.Config;

namespace Zetori.Replay.Export
{
    internal static class RenderSettingSections
    {
        private const string FontNameKey = "Font Name";

        private static readonly HashSet<string> Captured = new HashSet<string>(StringComparer.Ordinal)
        {
            "Camera Path", "ClosestLava", "Framing", "HUD", "KillFeed", "Leaderboard", "Letterbox", "MiniMap",
            "Nametags", "Scoreboard", "Sky", "Streamer", "Time", "Transitions", "Web", "ZFX", "ZFX Effects"
        };

        internal static string Capture(IEnumerable<ConfigEntryBase> entries) =>
            ConfigFormat.Serialize(entries.Where(entry => Captured.Contains(entry.Definition.Section) && entry.Definition.Key != FontNameKey));
    }
}
