// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Icons;

namespace Zetori.UI
{
    internal static class PanelCatalog
    {
        internal static readonly PanelGroup[] Groups =
        {
            new PanelGroup("Zetori", PanelId.Main, PanelId.Functions, PanelId.Presets, PanelId.PlayerSettings, PanelId.Theme, PanelId.Notifications, PanelId.Keybinds),
            new PanelGroup("Look", PanelId.Zfx, PanelId.Sky, PanelId.Time, PanelId.MapLoader),
            new PanelGroup("Camera", PanelId.Camera, PanelId.FreecamCamera, PanelId.Web, PanelId.Capture, PanelId.Replay, PanelId.Wasd),
            new PanelGroup("Overlays", PanelId.Nametag, PanelId.Leaderboard, PanelId.Scoreboard, PanelId.KillFeed, PanelId.ClosestLava, PanelId.MiniMap),
            new PanelGroup("Match", PanelId.TagManager, PanelId.AutoRef, PanelId.AutoRefMatch, PanelId.AutoRefTeams, PanelId.AutoRefRules, PanelId.AutoRefFlags, PanelId.CheatAlerts),
            new PanelGroup("You", PanelId.Player, PanelId.Voice, PanelId.Soundboard, PanelId.Stats, PanelId.Performance, PanelId.Community, PanelId.Wardrobe)
        };

        internal static readonly PanelId[][] Columns = Array.ConvertAll(Groups, group => group.Panels);

        internal static readonly PanelId[] AutoRefParts = { PanelId.AutoRefMatch, PanelId.AutoRefTeams, PanelId.AutoRefRules, PanelId.AutoRefFlags };

        internal static string Title(PanelId id) => id switch
        {
            PanelId.Main => "Zetori Home",
            PanelId.Wasd => "WASD",
            PanelId.FreecamCamera => "Freecam",
            PanelId.Replay => "Replay Studio",
            PanelId.Camera => "Camera",
            PanelId.Web => "Camera Web",
            PanelId.MiniMap => "MiniMap",
            PanelId.Nametag => "NameTags",
            PanelId.Leaderboard => "Leaderboard",
            PanelId.Scoreboard => "Scoreboard",
            PanelId.ClosestLava => "Closest Lava",
            PanelId.KillFeed => "Kill Feed",
            PanelId.Time => "Time",
            PanelId.MapLoader => "Maps",
            PanelId.TagManager => "Tag Manager",
            PanelId.Player => "Your Player",
            PanelId.Wardrobe => "Wardrobe",
            PanelId.PlayerSettings => "General",
            PanelId.Theme => "Interface",
            PanelId.Notifications => "Notifications",
            PanelId.Presets => "Presets",
            PanelId.Keybinds => "Keybinds",
            PanelId.Capture => "Capture",
            PanelId.Stats => "My Profile",
            PanelId.Performance => "Performance",
            PanelId.Functions => "Functions",
            PanelId.Zfx => "ZFX",
            PanelId.Sky => "Skies",
            PanelId.Community => "Community",
            PanelId.CheatAlerts => "Cheat Alerts",
            PanelId.AutoRef => "AutoRef",
            PanelId.AutoRefMatch => "AutoRef Match",
            PanelId.AutoRefTeams => "AutoRef Teams",
            PanelId.AutoRefRules => "AutoRef Rules",
            PanelId.AutoRefFlags => "AutoRef Flags & Warnings",
            PanelId.Voice => "Voice",
            PanelId.Soundboard => "Soundboard",
            _ => id.ToString()
        };

        internal static string Description(PanelId id) => id switch
        {
            PanelId.Main => "Hop public lobbies, choose a map and mode, or join and save a room code.",
            PanelId.Replay => "Record a match, edit clips and review highlights.",
            PanelId.Capture => "Clip the last moments, record, and take 4K photos.",
            PanelId.Camera => "Camera mode, field of view, orbit distance and smoothing.",
            PanelId.FreecamCamera => "Freecam speed and sensitivity, and Teleport Here.",
            PanelId.Web => "Fixed camera spots that turn to watch the best action.",
            PanelId.Wasd => "Fly your own player with WASD and the mouse.",
            PanelId.Nametag => "Names above players, with FPS and platform icons.",
            PanelId.Leaderboard => "On-screen player list with the number key that spectates each.",
            PanelId.Scoreboard => "Two-team scores and a match timer on screen.",
            PanelId.KillFeed => "Announces each player the moment they are tagged.",
            PanelId.ClosestLava => "How far the spectated player is from the nearest tagger.",
            PanelId.MiniMap => "Top-down map in a corner of the screen.",
            PanelId.CheatAlerts => "Warns you when a player shows signs of cheating.",
            PanelId.TagManager => "Run the tag game yourself in a private infection room you are master of.",
            PanelId.AutoRef => "Referee a scrim by voice: teams, positions, timing and score.",
            PanelId.AutoRefMatch => "The live AutoRef match: status, controls, corrections and warnings.",
            PanelId.AutoRefTeams => "How AutoRef picks teams: by colour, by conditions or by hand, with team names.",
            PanelId.AutoRefRules => "Match timing, bounds and AutoRef's voice.",
            PanelId.AutoRefFlags => "Warnings, penalties and the rules that flag players.",
            PanelId.Time => "Time of day, rain, Stick Time and time presets.",
            PanelId.MapLoader => "Load any map.",
            PanelId.Player => "Your wardrobe, name, colour, microphone mode and desktop teleports.",
            PanelId.Wardrobe => "Browse owned cosmetics, change outfits and edit your player.",
            PanelId.PlayerSettings => "Camera audio, Discord, hidden room codes, frame rate and AFK kick.",
            PanelId.Keybinds => "Change any key Zetori uses.",
            PanelId.Theme => "Panel size, snapping and colour theme.",
            PanelId.Notifications => "Short pop-ups on the game window or in your headset: where they sit and what they tell you about.",
            PanelId.Presets => "Save whole setups and pick which one loads at startup.",
            PanelId.Stats => "Session stats, recent results and personal records on this PC.",
            PanelId.Performance => "Check frame rate, slow frames and stutters.",
            PanelId.Functions => "Choose what Zetori loads: pick how you play or switch single functions.",
            PanelId.Zfx => "Ray-traced light, reflections, glow and colour. Pick a preset or tune every part.",
            PanelId.Sky => "Painted skies with moving clouds, stars and aurora.",
            PanelId.Community => "Inspect cosmetics, save player colours, pin players and share overlay styles.",
            PanelId.Voice => "Type something and have it spoken to the room through your mic.",
            PanelId.Soundboard => "Play soundboard files through your mic.",
            _ => string.Empty
        };

        internal static IconGlyph Icon(PanelId id) => id switch
        {
            PanelId.Main => IconGlyph.Zetori,
            PanelId.Wasd => IconGlyph.Keycap,
            PanelId.FreecamCamera => IconGlyph.Move,
            PanelId.Replay => IconGlyph.Replay,
            PanelId.Camera => IconGlyph.Camera,
            PanelId.Web => IconGlyph.Web,
            PanelId.MiniMap => IconGlyph.Map,
            PanelId.Nametag => IconGlyph.Badge,
            PanelId.Leaderboard => IconGlyph.Trophy,
            PanelId.Scoreboard => IconGlyph.Scoreboard,
            PanelId.ClosestLava => IconGlyph.Flame,
            PanelId.KillFeed => IconGlyph.Crosshair,
            PanelId.Time => IconGlyph.Clock,
            PanelId.MapLoader => IconGlyph.Mountains,
            PanelId.TagManager => IconGlyph.Flag,
            PanelId.AutoRef => IconGlyph.Whistle,
            PanelId.AutoRefMatch => IconGlyph.Stopwatch,
            PanelId.AutoRefTeams => IconGlyph.People,
            PanelId.AutoRefRules => IconGlyph.Checklist,
            PanelId.AutoRefFlags => IconGlyph.Alert,
            PanelId.Player => IconGlyph.Person,
            PanelId.Wardrobe => IconGlyph.Shirt,
            PanelId.PlayerSettings => IconGlyph.Gear,
            PanelId.Theme => IconGlyph.Sliders,
            PanelId.Notifications => IconGlyph.Bell,
            PanelId.Presets => IconGlyph.Layers,
            PanelId.Keybinds => IconGlyph.Keyboard,
            PanelId.Capture => IconGlyph.Record,
            PanelId.Stats => IconGlyph.Chart,
            PanelId.Performance => IconGlyph.Gauge,
            PanelId.Functions => IconGlyph.Blocks,
            PanelId.Zfx => IconGlyph.Sparkles,
            PanelId.Sky => IconGlyph.Cloud,
            PanelId.Community => IconGlyph.People,
            PanelId.CheatAlerts => IconGlyph.Shield,
            PanelId.Voice => IconGlyph.Megaphone,
            PanelId.Soundboard => IconGlyph.Speaker,
            _ => IconGlyph.Zetori
        };

        internal static bool IsWide(PanelId id) => id switch
        {
            PanelId.AutoRefMatch => true,
            PanelId.AutoRefTeams => true,
            PanelId.AutoRefFlags => true,
            _ => false
        };

        internal static int? BottomColumn(PanelId id) => id switch
        {
            PanelId.AutoRefMatch => 0,
            PanelId.AutoRefTeams => 2,
            PanelId.AutoRefRules => 4,
            PanelId.AutoRefFlags => 5,
            _ => null
        };

        internal static bool OpensHidden(PanelId id) => id == PanelId.Wardrobe || IsAutoRefPart(id);

        internal static bool DesktopOnly(PanelId id) => id is PanelId.FreecamCamera or PanelId.Wasd or PanelId.Keybinds;

        internal static bool IsAutoRefPart(PanelId id) => Array.IndexOf(AutoRefParts, id) >= 0;

        internal static string PositionKey(PanelId id) => id == PanelId.Wasd ? "Freecam" : id.ToString();
    }
}
