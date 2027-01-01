// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Icons;
using Zetori.UI.Sections;

namespace Zetori.UI.InGame.Pages
{
    internal static class InGameHomeTabs
    {
        internal static readonly SectionGroup[] All =
        {
            new SectionGroup("Play", IconGlyph.Zetori, SectionId.Main, SectionId.Nametag, SectionId.MapLoader),
            new SectionGroup("Look", IconGlyph.Sparkles, SectionId.Zfx, SectionId.ZfxEffects, SectionId.Sky, SectionId.LookPresets, SectionId.Time),
            new SectionGroup("Camera", IconGlyph.Camcorder, SectionId.Camera, SectionId.Framing),
            new SectionGroup("Replay", IconGlyph.Replay, SectionId.Replay, SectionId.ReplayLibrary, SectionId.Export, SectionId.CameraPath),
            new SectionGroup("You", IconGlyph.Person, SectionId.Player, SectionId.Wardrobe),
            new SectionGroup("Sound", IconGlyph.Speaker, SectionId.Voice, SectionId.Soundboard, SectionId.Mixer, SectionId.Notifications),
            new SectionGroup("Match", IconGlyph.Whistle, SectionId.AutoRef, SectionId.Obs, SectionId.CheatAlerts),
            new SectionGroup("Settings", IconGlyph.Gear, SectionId.PlayerSettings, SectionId.Theme, SectionId.Presets, SectionId.Performance)
        };
    }
}
