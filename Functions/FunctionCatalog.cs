// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI;
using Zetori.UI.Icons;

namespace Zetori.Functions
{
    internal static class FunctionCatalog
    {
        private static readonly FunctionInfo[] all =
        {
            new FunctionInfo(FunctionId.Camera, "Camera", IconGlyph.Camera, FunctionReach.Both,
                "The game window's camera: first person, spectate, orbit and freecam. Unload it to get the game's own camera back.",
                PanelId.Camera, PanelId.FreecamCamera, PanelId.Capture),
            new FunctionInfo(FunctionId.VrCamera, "VR Camera", IconGlyph.Camcorder, FunctionReach.Headset,
                "A camera tablet you hold in the headset, with first person, third person, follow and handheld shots.",
                PanelId.Capture),
            new FunctionInfo(FunctionId.Zfx, "ZFX", IconGlyph.Sparkles, FunctionReach.Both,
                "Ray-traced light, reflections, glow and colour, with presets that are ready to use.",
                PanelId.Zfx),
            new FunctionInfo(FunctionId.Sky, "Skies", IconGlyph.Cloud, FunctionReach.Both,
                "Painted skies with moving clouds, stars and aurora, over every map.",
                PanelId.Sky),
            new FunctionInfo(FunctionId.World, "World", IconGlyph.Clock, FunctionReach.Both,
                "Time of day, rain and map loading, on your screen only.",
                PanelId.Time, PanelId.MapLoader),
            new FunctionInfo(FunctionId.Replay, "Replays", IconGlyph.Replay, FunctionReach.Both,
                "Record matches, keep the last moments and edit clips.",
                PanelId.Replay, PanelId.Capture),
            new FunctionInfo(FunctionId.Player, "Your Player", IconGlyph.Person, FunctionReach.Both,
                "Name, colour, outfits and microphone mode.",
                PanelId.Player, PanelId.Wardrobe),
            new FunctionInfo(FunctionId.NameTags, "NameTags", IconGlyph.Badge, FunctionReach.Both,
                "Names above players, with frame rate and platform.",
                PanelId.Nametag),
            new FunctionInfo(FunctionId.Voice, "Voice & Sounds", IconGlyph.Megaphone, FunctionReach.Both,
                "Typed speech and a soundboard through your microphone.",
                PanelId.Voice, PanelId.Soundboard),
            new FunctionInfo(FunctionId.Flight, "WASD", IconGlyph.Keycap, FunctionReach.Desktop,
                "Play without a headset: move with the keyboard and press buttons with the mouse.",
                PanelId.Wasd),
            new FunctionInfo(FunctionId.Casting, "Casting", IconGlyph.Trophy, FunctionReach.Both,
                "Everything a broadcast needs: leaderboard, scoreboard, kill feed, closest lava, minimap and camera webs.",
                PanelId.Leaderboard, PanelId.Scoreboard, PanelId.KillFeed, PanelId.ClosestLava, PanelId.MiniMap, PanelId.Web),
            new FunctionInfo(FunctionId.Referee, "Referee", IconGlyph.Whistle, FunctionReach.Both,
                "AutoRef and Tag Manager for private matches you host.",
                PanelId.TagManager, PanelId.AutoRef, PanelId.AutoRefMatch, PanelId.AutoRefTeams, PanelId.AutoRefRules, PanelId.AutoRefFlags),
            new FunctionInfo(FunctionId.Safety, "Cheat Alerts", IconGlyph.Shield, FunctionReach.Both,
                "Tells you when a player shows signs of cheating.",
                PanelId.CheatAlerts),
            new FunctionInfo(FunctionId.Profile, "Profile", IconGlyph.Chart, FunctionReach.Both,
                "Your stats, badges, frame times, pins and shared looks.",
                PanelId.Stats, PanelId.Performance, PanelId.Community)
        };

        internal static IReadOnlyList<FunctionInfo> All => all;

        internal static FunctionInfo Of(FunctionId id) => all[(int)id];

        internal static bool Shows(PanelId panel, Func<FunctionId, bool> loaded)
        {
            bool owned = false;
            foreach (FunctionInfo function in all)
            {
                if (Array.IndexOf(function.Panels, panel) < 0) continue;
                if (loaded(function.Id)) return true;
                owned = true;
            }
            return !owned;
        }
    }
}
