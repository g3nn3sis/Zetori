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
            new PanelGroup("Play", IconGlyph.Zetori, PanelId.Main, PanelId.Nametag, PanelId.MapLoader),
            new PanelGroup("Look", IconGlyph.Sparkles, PanelId.Zfx, PanelId.ZfxEffects, PanelId.Sky, PanelId.LookPresets, PanelId.Time),
            new PanelGroup("Camera", IconGlyph.Camcorder, PanelId.Camera, PanelId.Framing),
            new PanelGroup("Replay", IconGlyph.Replay, PanelId.Replay, PanelId.ReplayLibrary, PanelId.Export, PanelId.CameraPath),
            new PanelGroup("You", IconGlyph.Person, PanelId.Player, PanelId.Wardrobe),
            new PanelGroup("Sound", IconGlyph.Speaker, PanelId.Voice, PanelId.Soundboard, PanelId.Mixer, PanelId.Notifications),
            new PanelGroup("Match", IconGlyph.Whistle, PanelId.AutoRef, PanelId.Obs, PanelId.CheatAlerts),
            new PanelGroup("Settings", IconGlyph.Gear, PanelId.PlayerSettings, PanelId.Theme, PanelId.Presets, PanelId.Performance)
        };
    }
}
