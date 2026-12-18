// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Icons;

namespace Zetori.UI.InGame.Pages
{
    internal static class InGameHomeTabs
    {
        internal static readonly PanelGroup[] All =
        {
            new PanelGroup("Room", IconGlyph.Zetori, PanelId.Main, PanelId.MapLoader, PanelId.Time),
            new PanelGroup("Camera", IconGlyph.Camcorder, PanelId.Camera, PanelId.Web, PanelId.Capture),
            new PanelGroup("Match", IconGlyph.Whistle, PanelId.TagManager, PanelId.AutoRef, PanelId.Replay),
            new PanelGroup("Overlays", IconGlyph.Badge, PanelId.Nametag, PanelId.Leaderboard, PanelId.Scoreboard, PanelId.MiniMap),
            new PanelGroup("Alerts", IconGlyph.Bell, PanelId.KillFeed, PanelId.ClosestLava, PanelId.CheatAlerts, PanelId.Notifications),
            new PanelGroup("Audio", IconGlyph.Speaker, PanelId.Voice, PanelId.Soundboard, PanelId.Watch),
            new PanelGroup("You", IconGlyph.Person, PanelId.Player, PanelId.Wardrobe, PanelId.Stats, PanelId.Community),
            new PanelGroup("Settings", IconGlyph.Gear, PanelId.PlayerSettings, PanelId.Theme, PanelId.Presets, PanelId.Performance)
        };
    }
}
