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
            new PanelGroup("Play", IconGlyph.Zetori, PanelId.Main, PanelId.MapLoader, PanelId.Functions),
            new PanelGroup("Look", IconGlyph.Sparkles, PanelId.Zfx, PanelId.Sky, PanelId.Time, PanelId.Nametag),
            new PanelGroup("Camera", IconGlyph.Camcorder, PanelId.Camera, PanelId.Capture, PanelId.Replay, PanelId.Web),
            new PanelGroup("You", IconGlyph.Person, PanelId.Player, PanelId.Wardrobe, PanelId.Stats, PanelId.Community),
            new PanelGroup("Sound", IconGlyph.Speaker, PanelId.Voice, PanelId.Soundboard, PanelId.Notifications),
            new PanelGroup("Match", IconGlyph.Whistle, PanelId.TagManager, PanelId.AutoRef, PanelId.Scoreboard, PanelId.CheatAlerts),
            new PanelGroup("Cast", IconGlyph.Trophy, PanelId.Leaderboard, PanelId.KillFeed, PanelId.ClosestLava, PanelId.MiniMap),
            new PanelGroup("Settings", IconGlyph.Gear, PanelId.PlayerSettings, PanelId.Theme, PanelId.Presets, PanelId.Performance)
        };
    }
}
