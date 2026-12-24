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
        private const string SpectatorSection = "Camera";

        private static readonly HashSet<string> Captured = new HashSet<string>(StringComparer.Ordinal)
        {
            "Camera Path", "ClosestLava", "Framing", "HUD", "KillFeed", "Leaderboard", "Letterbox", "MiniMap",
            "Nametags", "Scoreboard", "Sky", "Streamer", "Time", "Transitions", "Web", "ZFX", "ZFX Effects"
        };

        private static readonly HashSet<string> SpectatorKeys = new HashSet<string>(StringComparer.Ordinal)
        {
            "Head Distance", "Near Clip", "Orbit Follows", "Position Smoothing", "Rotation Smoothing"
        };

        internal static string Capture(IEnumerable<ConfigEntryBase> entries) => ConfigFormat.Serialize(entries.Where(Captures));

        private static bool Captures(ConfigEntryBase entry)
        {
            string section = entry.Definition.Section, key = entry.Definition.Key;
            return section == SpectatorSection ? SpectatorKeys.Contains(key) : Captured.Contains(section) && key != FontNameKey;
        }
    }
}
