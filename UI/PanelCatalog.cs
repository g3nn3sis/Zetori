// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Functions;
using Zetori.UI.Icons;

namespace Zetori.UI
{
    internal static class PanelCatalog
    {
        internal static readonly PanelGroup[] Groups =
        {
            new PanelGroup("Play", PanelId.Main, PanelId.Player, PanelId.Wasd, PanelId.MapLoader, PanelId.Wardrobe),
            new PanelGroup("Look", PanelId.Zfx, PanelId.ZfxEffects, PanelId.Sky, PanelId.LookPresets, PanelId.Time),
            new PanelGroup("Camera", PanelId.Camera, PanelId.Framing, PanelId.FreecamCamera, PanelId.Web, PanelId.Replay, PanelId.ReplayLibrary,
                PanelId.Export, PanelId.CameraPath),
            new PanelGroup("Overlays", PanelId.Nametag, PanelId.Leaderboard, PanelId.Scoreboard, PanelId.KillFeed, PanelId.ClosestLava, PanelId.MiniMap),
            new PanelGroup("Match", PanelId.AutoRef, PanelId.TagManager, PanelId.Voice, PanelId.Soundboard, PanelId.Mixer, PanelId.Obs, PanelId.CheatAlerts,
                PanelId.AutoRefMatch, PanelId.AutoRefTeams, PanelId.AutoRefRules, PanelId.AutoRefFlags),
            new PanelGroup("Settings", PanelId.Presets, PanelId.PlayerSettings, PanelId.Theme, PanelId.Notifications, PanelId.Keybinds, PanelId.Performance)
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
            PanelId.Performance => "Performance",
            PanelId.Zfx => "ZFX Shaders",
            PanelId.ZfxEffects => "ZFX Effects",
            PanelId.Sky => "Skies",
            PanelId.LookPresets => "Look Presets",
            PanelId.CheatAlerts => "Cheat Alerts",
            PanelId.AutoRef => "AutoRef",
            PanelId.AutoRefMatch => "AutoRef Match",
            PanelId.AutoRefTeams => "AutoRef Teams",
            PanelId.AutoRefRules => "AutoRef Rules",
            PanelId.AutoRefFlags => "AutoRef Flags & Warnings",
            PanelId.Voice => "Voice",
            PanelId.Soundboard => "Soundboard",
            PanelId.Framing => "Framing",
            PanelId.Mixer => "Audio Mixer",
            PanelId.CameraPath => "Camera Path",
            PanelId.ReplayLibrary => "Replay Library",
            PanelId.Export => "Export Video",
            PanelId.Obs => "OBS",
            _ => id.ToString()
        };

        internal static string Description(PanelId id) => id switch
        {
            PanelId.Main => "Join or hop public lobbies on the loaded map, or join and save a room code.",
            PanelId.Replay => "Record a match, edit clips and review highlights.",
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
            PanelId.Performance => "Check frame rate, slow frames and stutters.",
            PanelId.Zfx => "Real sun, moon and lamp light, reflections, glow and colour. Pick a preset or tune every part.",
            PanelId.ZfxEffects => "Change how fire, tag bursts, cosmetics, splashes, rain and the game's other effects look on your screen.",
            PanelId.Sky => "A live sun, moon and stars that follow the game's clock, or a painted sky you pick.",
            PanelId.LookPresets => "Save your ZFX and Skies settings together and switch between them.",
            PanelId.Voice => "Type something and have it spoken to the room through your mic.",
            PanelId.Soundboard => "Play soundboard files through your mic.",
            PanelId.Framing => "Vertical and square frames, safe zones, guides and cinematic letterbox bars.",
            PanelId.Mixer => "Mix each voice in a replay, and turn other audio down while you speak.",
            PanelId.CameraPath => "Keyframe camera moves through a replay.",
            PanelId.ReplayLibrary => "Browse, tag, rename, export and delete your saved replays.",
            PanelId.Export => "Render a replay to a video with the camera you choose.",
            PanelId.Obs => "Record, stream and switch scenes in OBS Studio.",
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
            PanelId.Performance => IconGlyph.Gauge,
            PanelId.Zfx => IconGlyph.Sparkles,
            PanelId.ZfxEffects => IconGlyph.Burst,
            PanelId.Sky => IconGlyph.Cloud,
            PanelId.LookPresets => IconGlyph.Palette,
            PanelId.CheatAlerts => IconGlyph.Shield,
            PanelId.Voice => IconGlyph.Megaphone,
            PanelId.Soundboard => IconGlyph.Speaker,
            PanelId.Framing => IconGlyph.Crop,
            PanelId.Mixer => IconGlyph.Mixer,
            PanelId.CameraPath => IconGlyph.Route,
            PanelId.ReplayLibrary => IconGlyph.Library,
            PanelId.Export => IconGlyph.Export,
            PanelId.Obs => IconGlyph.Broadcast,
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

        internal static FunctionReach Reach(PanelId id) => id switch
        {
            PanelId.FreecamCamera or PanelId.Wasd => FunctionReach.Desktop,
            PanelId.CheatAlerts => FunctionReach.Headset,
            _ => FunctionReach.Both
        };

        internal static bool AdvancedOnly(PanelId id) => IsAutoRefPart(id) || id is PanelId.Wasd or PanelId.Web or PanelId.CameraPath
            or PanelId.ClosestLava or PanelId.ZfxEffects or PanelId.LookPresets or PanelId.AutoRef or PanelId.TagManager or PanelId.Voice
            or PanelId.Soundboard or PanelId.Mixer or PanelId.CheatAlerts or PanelId.Keybinds or PanelId.Performance or PanelId.Presets;

        internal static bool DesktopOnly(PanelId id) => id
            is PanelId.FreecamCamera or PanelId.Wasd or PanelId.Keybinds or PanelId.Web or PanelId.TagManager
            or PanelId.Leaderboard or PanelId.Scoreboard or PanelId.KillFeed or PanelId.ClosestLava or PanelId.MiniMap;

        internal static bool IsAutoRefPart(PanelId id) => Array.IndexOf(AutoRefParts, id) >= 0;

        internal static string PositionKey(PanelId id) => id == PanelId.Wasd ? "Freecam" : id.ToString();
    }
}
