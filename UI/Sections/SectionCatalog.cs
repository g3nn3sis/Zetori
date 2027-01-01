// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Functions;
using Zetori.UI.Icons;

namespace Zetori.UI.Sections
{
    internal static class SectionCatalog
    {
        internal static readonly SectionId[] AutoRefParts = { SectionId.AutoRefMatch, SectionId.AutoRefTeams, SectionId.AutoRefRules, SectionId.AutoRefFlags };

        internal static string Title(SectionId id) => id switch
        {
            SectionId.Main => "Zetori Home",
            SectionId.Wasd => "WASD",
            SectionId.FreecamCamera => "Freecam",
            SectionId.Replay => "Replay Studio",
            SectionId.Camera => "Camera",
            SectionId.Web => "Camera Web",
            SectionId.MiniMap => "MiniMap",
            SectionId.Nametag => "NameTags",
            SectionId.Leaderboard => "Leaderboard",
            SectionId.Scoreboard => "Scoreboard",
            SectionId.ClosestLava => "Closest Lava",
            SectionId.KillFeed => "Kill Feed",
            SectionId.Time => "Time",
            SectionId.MapLoader => "Maps",
            SectionId.TagManager => "Tag Manager",
            SectionId.Player => "Your Player",
            SectionId.Wardrobe => "Wardrobe",
            SectionId.PlayerSettings => "General",
            SectionId.Theme => "Interface",
            SectionId.Notifications => "Notifications",
            SectionId.Presets => "Presets",
            SectionId.Keybinds => "Keybinds",
            SectionId.Performance => "Performance",
            SectionId.Zfx => "ZFX Shaders",
            SectionId.ZfxEffects => "ZFX Effects",
            SectionId.Sky => "Skies",
            SectionId.LookPresets => "Look Presets",
            SectionId.CheatAlerts => "Cheat Alerts",
            SectionId.AutoRef => "AutoRef",
            SectionId.AutoRefMatch => "AutoRef Match",
            SectionId.AutoRefTeams => "AutoRef Teams",
            SectionId.AutoRefRules => "AutoRef Rules",
            SectionId.AutoRefFlags => "AutoRef Flags & Warnings",
            SectionId.Voice => "Voice",
            SectionId.Soundboard => "Soundboard",
            SectionId.Framing => "Framing",
            SectionId.Mixer => "Audio Mixer",
            SectionId.CameraPath => "Camera Path",
            SectionId.ReplayLibrary => "Replay Library",
            SectionId.Export => "Export Video",
            SectionId.Obs => "OBS",
            SectionId.App => "App",
            _ => id.ToString()
        };

        internal static string Description(SectionId id) => id switch
        {
            SectionId.Main => "Join or hop public lobbies on the loaded map, or join and save a room code.",
            SectionId.Replay => "Record a match, edit clips and review highlights.",
            SectionId.Camera => "Camera mode, field of view, orbit distance and smoothing.",
            SectionId.FreecamCamera => "Freecam speed and sensitivity, and Teleport Here.",
            SectionId.Web => "Fixed camera spots that turn to watch the best action.",
            SectionId.Wasd => "Fly your own player with WASD and the mouse.",
            SectionId.Nametag => "Names above players, with FPS and platform icons.",
            SectionId.Leaderboard => "On-screen player list with the number key that spectates each.",
            SectionId.Scoreboard => "Two-team scores and a match timer on screen.",
            SectionId.KillFeed => "Announces each player the moment they are tagged.",
            SectionId.ClosestLava => "How far the spectated player is from the nearest tagger.",
            SectionId.MiniMap => "Top-down map in a corner of the screen.",
            SectionId.CheatAlerts => "Warns you when a player shows signs of cheating.",
            SectionId.TagManager => "Run the tag game yourself in a private infection room you are master of.",
            SectionId.AutoRef => "Referee a scrim by voice: teams, positions, timing and score.",
            SectionId.AutoRefMatch => "The live AutoRef match: status, controls, corrections and warnings.",
            SectionId.AutoRefTeams => "How AutoRef picks teams: by colour, by conditions or by hand, with team names.",
            SectionId.AutoRefRules => "Match timing, bounds and AutoRef's voice.",
            SectionId.AutoRefFlags => "Warnings, penalties and the rules that flag players.",
            SectionId.Time => "Time of day, rain, Stick Time and time presets.",
            SectionId.MapLoader => "Load any map.",
            SectionId.Player => "Your wardrobe, name, colour, microphone mode and desktop teleports.",
            SectionId.Wardrobe => "Browse owned cosmetics, change outfits and edit your player.",
            SectionId.PlayerSettings => "Camera audio, Discord, hidden room codes, frame rate and AFK kick.",
            SectionId.Keybinds => "Change any key Zetori uses.",
            SectionId.Theme => "Sizes, help and the colours of the headset menus.",
            SectionId.Notifications => "Short pop-ups on the game window or in your headset: where they sit and what they tell you about.",
            SectionId.Presets => "Save whole setups and pick which one loads at startup.",
            SectionId.Performance => "Check frame rate, slow frames and stutters.",
            SectionId.Zfx => "Real sun, moon and lamp light, reflections, glow and colour. Pick a preset or tune every part.",
            SectionId.ZfxEffects => "Realistic fire, snow, water, lava, sparks and smoke in place of the game's effects, on your screen only.",
            SectionId.Sky => "A live sun, moon and stars that follow the game's clock, or a painted sky you pick.",
            SectionId.LookPresets => "Save your ZFX and Skies settings together and switch between them.",
            SectionId.Voice => "Type something and have it spoken to the room through your mic.",
            SectionId.Soundboard => "Play soundboard files through your mic.",
            SectionId.Framing => "Vertical and square frames, safe zones, guides and cinematic letterbox bars.",
            SectionId.Mixer => "Mix each voice in a replay, and turn other audio down while you speak.",
            SectionId.CameraPath => "Keyframe camera moves through a replay.",
            SectionId.ReplayLibrary => "Browse, tag, rename, export and delete your saved replays.",
            SectionId.Export => "Render a replay to a video with the camera you choose.",
            SectionId.Obs => "Record, stream and switch scenes in OBS Studio.",
            SectionId.App => "The app window: its colours, gloss, glass, text and sidebar.",
            _ => string.Empty
        };

        internal static IconGlyph Icon(SectionId id) => id switch
        {
            SectionId.Main => IconGlyph.Zetori,
            SectionId.Wasd => IconGlyph.Keycap,
            SectionId.FreecamCamera => IconGlyph.Move,
            SectionId.Replay => IconGlyph.Replay,
            SectionId.Camera => IconGlyph.Camera,
            SectionId.Web => IconGlyph.Web,
            SectionId.MiniMap => IconGlyph.Map,
            SectionId.Nametag => IconGlyph.Badge,
            SectionId.Leaderboard => IconGlyph.Trophy,
            SectionId.Scoreboard => IconGlyph.Scoreboard,
            SectionId.ClosestLava => IconGlyph.Flame,
            SectionId.KillFeed => IconGlyph.Crosshair,
            SectionId.Time => IconGlyph.Clock,
            SectionId.MapLoader => IconGlyph.Mountains,
            SectionId.TagManager => IconGlyph.Flag,
            SectionId.AutoRef => IconGlyph.Whistle,
            SectionId.AutoRefMatch => IconGlyph.Stopwatch,
            SectionId.AutoRefTeams => IconGlyph.People,
            SectionId.AutoRefRules => IconGlyph.Checklist,
            SectionId.AutoRefFlags => IconGlyph.Alert,
            SectionId.Player => IconGlyph.Person,
            SectionId.Wardrobe => IconGlyph.Shirt,
            SectionId.PlayerSettings => IconGlyph.Gear,
            SectionId.Theme => IconGlyph.Sliders,
            SectionId.Notifications => IconGlyph.Bell,
            SectionId.Presets => IconGlyph.Layers,
            SectionId.Keybinds => IconGlyph.Keyboard,
            SectionId.Performance => IconGlyph.Gauge,
            SectionId.Zfx => IconGlyph.Sparkles,
            SectionId.ZfxEffects => IconGlyph.Burst,
            SectionId.Sky => IconGlyph.Cloud,
            SectionId.LookPresets => IconGlyph.Palette,
            SectionId.CheatAlerts => IconGlyph.Shield,
            SectionId.Voice => IconGlyph.Megaphone,
            SectionId.Soundboard => IconGlyph.Speaker,
            SectionId.Framing => IconGlyph.Crop,
            SectionId.Mixer => IconGlyph.Mixer,
            SectionId.CameraPath => IconGlyph.Route,
            SectionId.ReplayLibrary => IconGlyph.Library,
            SectionId.Export => IconGlyph.Export,
            SectionId.Obs => IconGlyph.Broadcast,
            SectionId.App => IconGlyph.Panel,
            _ => IconGlyph.Zetori
        };

        internal static bool Unmarked(SectionId id) => id is SectionId.Wardrobe or SectionId.App || IsAutoRefPart(id);

        internal static FunctionReach Reach(SectionId id) => id switch
        {
            SectionId.FreecamCamera or SectionId.Wasd => FunctionReach.Desktop,
            SectionId.CheatAlerts => FunctionReach.Headset,
            _ => FunctionReach.Both
        };

        internal static bool DesktopOnly(SectionId id) => id
            is SectionId.FreecamCamera or SectionId.Wasd or SectionId.Keybinds or SectionId.Web or SectionId.TagManager
            or SectionId.Leaderboard or SectionId.Scoreboard or SectionId.KillFeed or SectionId.ClosestLava or SectionId.MiniMap or SectionId.App;

        internal static bool IsAutoRefPart(SectionId id) => Array.IndexOf(AutoRefParts, id) >= 0;
    }
}
