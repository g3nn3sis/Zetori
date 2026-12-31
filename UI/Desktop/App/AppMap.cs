// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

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
            new[] { AppView.Stage, AppView.Camera, AppView.Framing },
            new[] { AppView.Score, AppView.Teams, AppView.Rules, AppView.Flags },
            new[] { AppView.Sound },
            new[] { AppView.Broadcast },
            new[] { AppView.Library, AppView.Studio, AppView.Paths, AppView.Mixer, AppView.Export },
            new[] { AppView.Scene, AppView.FineTune, AppView.Effects },
            new[] { AppView.Overlays },
            new[] { AppView.Wardrobe, AppView.Movement },
            new[] { AppView.Presets },
            new[]
            {
                AppView.General, AppView.Appearance, AppView.Headset, AppView.Notifications, AppView.Keys, AppView.Performance
            },
            new[] { AppView.Search }
        };

        private static readonly AppPageId[] pageOf = Array.ConvertAll(allViews, FindPage);
        private static readonly string[] pageTitles = Array.ConvertAll(all, page => page.ToString());
        private static readonly string[] titles = Array.ConvertAll(allViews, Name);

        internal static int PageCount => all.Length;

        internal static IReadOnlyList<AppView> Views(AppPageId page) => views[(int)page];

        internal static AppPageId PageOf(AppView view) => pageOf[(int)view];

        internal static string Title(AppView view) => titles[(int)view];

        internal static string Title(AppPageId page) => pageTitles[(int)page];

        internal static string Where(AppView view)
        {
            AppPageId page = PageOf(view);
            return Title(page) == Title(view) ? Title(page) : $"{Title(page)}, {Title(view)}";
        }

        internal static bool StartsGroup(AppPageId page) => page is AppPageId.Live or AppPageId.Looks or AppPageId.You;

        internal static AppView ViewOf(PanelId panel) => panel switch
        {
            PanelId.Main or PanelId.MapLoader => AppView.Home,
            PanelId.Camera or PanelId.FreecamCamera or PanelId.Web => AppView.Camera,
            PanelId.Framing => AppView.Framing,
            PanelId.Wasd => AppView.Movement,
            PanelId.Zfx or PanelId.LookPresets or PanelId.Sky or PanelId.Time => AppView.Scene,
            PanelId.ZfxEffects => AppView.Effects,
            PanelId.Nametag or PanelId.Leaderboard or PanelId.Scoreboard or PanelId.KillFeed or PanelId.ClosestLava or PanelId.MiniMap => AppView.Overlays,
            PanelId.ReplayLibrary => AppView.Library,
            PanelId.Replay => AppView.Studio,
            PanelId.CameraPath => AppView.Paths,
            PanelId.Mixer => AppView.Mixer,
            PanelId.Export => AppView.Export,
            PanelId.Obs => AppView.Broadcast,
            PanelId.AutoRef or PanelId.AutoRefMatch or PanelId.TagManager => AppView.Score,
            PanelId.AutoRefTeams => AppView.Teams,
            PanelId.AutoRefRules => AppView.Rules,
            PanelId.AutoRefFlags => AppView.Flags,
            PanelId.Voice or PanelId.Soundboard => AppView.Sound,
            PanelId.Wardrobe or PanelId.Player => AppView.Wardrobe,
            PanelId.PlayerSettings => AppView.General,
            PanelId.Presets => AppView.Presets,
            PanelId.App => AppView.Appearance,
            PanelId.Theme => AppView.Headset,
            PanelId.Notifications => AppView.Notifications,
            PanelId.Keybinds => AppView.Keys,
            PanelId.Performance => AppView.Performance,
            PanelId.CheatAlerts => AppView.CheatAlerts,
            _ => AppView.Home
        };

        internal static PanelId? FormOf(AppView view) => view switch
        {
            AppView.FineTune => PanelId.Zfx,
            AppView.Effects => PanelId.ZfxEffects,
            AppView.Studio => PanelId.Replay,
            AppView.Paths => PanelId.CameraPath,
            AppView.Teams => PanelId.AutoRefTeams,
            AppView.Rules => PanelId.AutoRefRules,
            AppView.Flags => PanelId.AutoRefFlags,
            AppView.Wardrobe => PanelId.Wardrobe,
            AppView.Notifications => PanelId.Notifications,
            _ => null
        };

        internal static PanelId? ResetOf(AppView view) => view switch
        {
            AppView.Camera => PanelId.Camera,
            AppView.Framing => PanelId.Framing,
            AppView.CheatAlerts => PanelId.CheatAlerts,
            AppView.Export => PanelId.Export,
            AppView.Movement => PanelId.Wasd,
            AppView.FineTune => PanelId.Zfx,
            AppView.Mixer => PanelId.Mixer,
            AppView.Broadcast => PanelId.Obs,
            AppView.General => PanelId.PlayerSettings,
            AppView.Appearance => PanelId.App,
            AppView.Performance => PanelId.Performance,
            _ => FormOf(view)
        };

        private static AppPageId FindPage(AppView view) => (AppPageId)Array.FindIndex(views, group => Array.IndexOf(group, view) >= 0);

        private static string Name(AppView view) => view switch
        {
            AppView.FineTune => "Fine Tune",
            AppView.Paths => "Camera Paths",
            AppView.CheatAlerts => "Cheat Alerts",
            _ => view.ToString()
        };
    }
}
