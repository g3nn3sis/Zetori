// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Sections;

namespace Zetori.UI.Desktop.App
{
    internal static class AppMap
    {
        private static readonly AppPageId[] all = (AppPageId[])Enum.GetValues(typeof(AppPageId));
        private static readonly AppView[] allViews = (AppView[])Enum.GetValues(typeof(AppView));

        internal static readonly AppPageId[] Pages = Array.FindAll(all, page => page != AppPageId.Search);

        private static readonly AppView[][] views =
        {
            new[] { AppView.Home },
            new[] { AppView.Players, AppView.CheatAlerts },
            new[] { AppView.Live },
            new[] { AppView.Lens, AppView.Spectator, AppView.Freecam, AppView.Web, AppView.Framing },
            new[] { AppView.Score, AppView.Teams, AppView.Rules, AppView.Flags },
            new[] { AppView.Sound },
            new[] { AppView.Library, AppView.Studio, AppView.Paths, AppView.Mixer, AppView.Export },
            new[] { AppView.Streaming },
            new[] { AppView.Shaders, AppView.Effects },
            new[] { AppView.Sky },
            new[] { AppView.Overlays },
            new[] { AppView.Wardrobe },
            new[] { AppView.Movement },
            new[] { AppView.Presets },
            new[] { AppView.General, AppView.Appearance, AppView.Headset, AppView.Notifications, AppView.Keys, AppView.Performance },
            new[] { AppView.Search }
        };

        private static readonly AppPageId[] pageOf = Array.ConvertAll(allViews, FindPage);
        private static readonly string[] pageTitles = Array.ConvertAll(all, page => page == AppPageId.Sky ? "Sky And Time" : page.ToString());
        private static readonly string[] titles = Array.ConvertAll(allViews, Name);

        internal static int PageCount => all.Length;

        internal static IReadOnlyList<AppView> Views(AppPageId page) => views[(int)page];

        internal static AppPageId PageOf(AppView view) => pageOf[(int)view];

        internal static string Title(AppView view) => titles[(int)view];

        internal static string Title(AppPageId page) => pageTitles[(int)page];

        internal static string Sought(AppView view)
        {
            AppPageId page = PageOf(view);
            return Views(page)[0] == view ? Title(page) : Title(view);
        }

        internal static string Where(AppView view)
        {
            AppPageId page = PageOf(view);
            return Title(page) == Title(view) ? Title(page) : $"{Title(page)}, {Title(view)}";
        }

        internal static bool StartsGroup(AppPageId page) => Caption(page).Length > 0;

        internal static string Caption(AppPageId page) => page switch
        {
            AppPageId.Live => "Casting",
            AppPageId.Replays => "Recording",
            AppPageId.Graphics => "Picture",
            AppPageId.Wardrobe => "Yours",
            _ => string.Empty
        };

        internal static string About(AppPageId page) => page switch
        {
            AppPageId.Home => "Your room, public lobbies, maps and teleports",
            AppPageId.Players => "Everyone in the room: volume, mute, frame rate, what they wear and cheat signals",
            AppPageId.Live => "Your picture, large, with the watched player, overlays and saved views beside it",
            AppPageId.Camera => "Field of view, spectating, freecam, camera webs, smoothing, transitions and vertical framing",
            AppPageId.Match => "Score, timer, teams, AutoRef and tag control",
            AppPageId.Sound => "Microphone, soundboard, text to speech, player volumes and ducking",
            AppPageId.Replays => "Record, watch, cut and export your matches",
            AppPageId.Streaming => "OBS recording, streams and scenes, Discord, and hiding room codes",
            AppPageId.Graphics => "ZFX shaders, looks, light, bloom, reflections, and effects such as fire and snow",
            AppPageId.Sky => "Skies, time of day, rain, stars and clouds",
            AppPageId.Overlays => "Nametags, leaderboard, scoreboard, kill feed, closest lava and minimap",
            AppPageId.Wardrobe => "Your name, colour, cosmetics and outfits",
            AppPageId.Movement => "Fly your own gorilla with WASD, teleport and stay in the room while idle",
            AppPageId.Presets => "Save every setting under a name and switch between setups",
            AppPageId.Settings => "How Zetori looks and behaves: window, headset, notifications, keys and performance",
            _ => string.Empty
        };

        internal static string About(AppView view) => view switch
        {
            AppView.CheatAlerts => "Warnings about cheats, hacks and mods other players use",
            AppView.Lens => "FOV, field of view, zoom, near clip, rig interpolation, camera transitions and the audio listener",
            AppView.Spectator => "Follow a player: first person, third person, orbit, distance, smoothing and walls",
            AppView.Freecam => "Free camera speed and sensitivity",
            AppView.Web => "Fixed camera spots, nodes and automatic switching",
            AppView.Framing => "Vertical video, aspect ratio, crop, letterbox bars, safe zones and rule of thirds",
            AppView.Score => "Scoreboard points, timer, halves, AutoRef and tag control",
            AppView.Export => "Render a replay to a video file, MP4 or PNG",
            AppView.Shaders => "ZFX shaders, looks, light, shadows, reflections, mist, bloom, colour and lens",
            AppView.Effects => "Fire, tagged players, tags, hand taps, throwables, water and weather particles",
            AppView.General => "Simple or Advanced, autosave, defaults, help and interface sounds",
            AppView.Appearance => "Theme, surface, accent, opacity, glass, size, text size, corners, sidebar and animations",
            AppView.Headset => "VR preview, camera tablet and the colours of the headset menus",
            AppView.Keys => "Keybinds, shortcuts and hotkeys",
            AppView.Performance => "FPS, VSync, frame time and stutters",
            AppView.Notifications => "Toasts and messages on screen",
            _ => About(PageOf(view))
        };

        internal static AppView ViewOf(SectionId section) => section switch
        {
            SectionId.Main or SectionId.MapLoader => AppView.Home,
            SectionId.Camera => AppView.Spectator,
            SectionId.FreecamCamera => AppView.Freecam,
            SectionId.Web => AppView.Web,
            SectionId.Framing => AppView.Framing,
            SectionId.Wasd => AppView.Movement,
            SectionId.Zfx or SectionId.LookPresets => AppView.Shaders,
            SectionId.Sky or SectionId.Time => AppView.Sky,
            SectionId.ZfxEffects => AppView.Effects,
            SectionId.Nametag or SectionId.Leaderboard or SectionId.Scoreboard or SectionId.KillFeed or SectionId.ClosestLava or SectionId.MiniMap => AppView.Overlays,
            SectionId.ReplayLibrary => AppView.Library,
            SectionId.Replay => AppView.Studio,
            SectionId.CameraPath => AppView.Paths,
            SectionId.Mixer => AppView.Mixer,
            SectionId.Export => AppView.Export,
            SectionId.Obs => AppView.Streaming,
            SectionId.AutoRef or SectionId.AutoRefMatch or SectionId.TagManager => AppView.Score,
            SectionId.AutoRefTeams => AppView.Teams,
            SectionId.AutoRefRules => AppView.Rules,
            SectionId.AutoRefFlags => AppView.Flags,
            SectionId.Voice or SectionId.Soundboard => AppView.Sound,
            SectionId.Wardrobe or SectionId.Player => AppView.Wardrobe,
            SectionId.PlayerSettings => AppView.General,
            SectionId.Presets => AppView.Presets,
            SectionId.App => AppView.Appearance,
            SectionId.Theme => AppView.Headset,
            SectionId.Notifications => AppView.Notifications,
            SectionId.Keybinds => AppView.Keys,
            SectionId.Performance => AppView.Performance,
            SectionId.CheatAlerts => AppView.CheatAlerts,
            _ => AppView.Home
        };

        internal static SectionId? FormOf(AppView view) => view switch
        {
            AppView.Studio => SectionId.Replay,
            AppView.Paths => SectionId.CameraPath,
            AppView.Teams => SectionId.AutoRefTeams,
            AppView.Rules => SectionId.AutoRefRules,
            AppView.Flags => SectionId.AutoRefFlags,
            AppView.Wardrobe => SectionId.Wardrobe,
            AppView.Notifications => SectionId.Notifications,
            _ => null
        };

        internal static SectionId? ResetOf(AppView view) => view switch
        {
            AppView.Lens or AppView.Spectator => SectionId.Camera,
            AppView.Freecam => SectionId.FreecamCamera,
            AppView.Web => SectionId.Web,
            AppView.Framing => SectionId.Framing,
            AppView.CheatAlerts => SectionId.CheatAlerts,
            AppView.Export => SectionId.Export,
            AppView.Movement => SectionId.Wasd,
            AppView.Shaders => SectionId.Zfx,
            AppView.Effects => SectionId.ZfxEffects,
            AppView.Sky => SectionId.Sky,
            AppView.Mixer => SectionId.Mixer,
            AppView.Streaming => SectionId.Obs,
            AppView.General => SectionId.PlayerSettings,
            AppView.Appearance => SectionId.App,
            AppView.Performance => SectionId.Performance,
            _ => FormOf(view)
        };

        private static AppPageId FindPage(AppView view) => (AppPageId)Array.FindIndex(views, group => Array.IndexOf(group, view) >= 0);

        private static string Name(AppView view) => view switch
        {
            AppView.Lens => "General",
            AppView.Paths => "Camera Paths",
            AppView.CheatAlerts => "Cheat Alerts",
            AppView.Sky => "Sky And Time",
            _ => view.ToString()
        };
    }
}
