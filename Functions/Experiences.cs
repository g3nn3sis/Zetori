// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Icons;

namespace Zetori.Functions
{
    internal static class Experiences
    {
        private static readonly Experience[] all =
        {
            new Experience("Play in VR", IconGlyph.Person, "Headset first: the camera tablet, ZFX, skies, voice, clips and your outfits. No broadcast tools.",
                FunctionId.VrCamera, FunctionId.Zfx, FunctionId.Sky, FunctionId.World, FunctionId.Replay, FunctionId.Player, FunctionId.NameTags, FunctionId.Voice, FunctionId.Safety, FunctionId.Profile),
            new Experience("Play on Desktop", IconGlyph.Keyboard, "No headset needed: WASD, the window camera, ZFX, skies and clips.",
                FunctionId.Camera, FunctionId.Flight, FunctionId.Zfx, FunctionId.Sky, FunctionId.World, FunctionId.Replay, FunctionId.Player, FunctionId.NameTags, FunctionId.Voice, FunctionId.Profile),
            new Experience("Cast", IconGlyph.Trophy, "The full broadcast desk: cameras, overlays, replays and match tools.",
                FunctionId.Camera, FunctionId.Casting, FunctionId.NameTags, FunctionId.Replay, FunctionId.Zfx, FunctionId.Sky, FunctionId.World, FunctionId.Referee, FunctionId.Safety, FunctionId.Player, FunctionId.Voice),
            new Experience("Create", IconGlyph.Camcorder, "Video and photos: every camera, replays, ZFX, skies, time of day and outfits.",
                FunctionId.Camera, FunctionId.VrCamera, FunctionId.Zfx, FunctionId.Sky, FunctionId.World, FunctionId.Replay, FunctionId.Player, FunctionId.Flight),
            new Experience("Referee", IconGlyph.Whistle, "Run a scrim: AutoRef, Tag Manager, the scoreboard and cheat alerts.",
                FunctionId.Camera, FunctionId.Casting, FunctionId.Referee, FunctionId.NameTags, FunctionId.Safety, FunctionId.Voice),
            new Experience("Light", IconGlyph.Gauge, "ZFX and your player, nothing else running.",
                FunctionId.Zfx, FunctionId.Player),
            new Experience("Everything", IconGlyph.Layers, "Load every function.", EveryFunction())
        };

        internal static IReadOnlyList<Experience> All => all;

        private static FunctionId[] EveryFunction()
        {
            var functions = new FunctionId[(int)FunctionId.Count];
            for (int i = 0; i < functions.Length; i++) functions[i] = (FunctionId)i;
            return functions;
        }

        internal static Experience? Current(Func<FunctionId, bool> loaded)
        {
            foreach (Experience experience in all)
                if (experience.Matches(loaded)) return experience;
            return null;
        }
    }
}
