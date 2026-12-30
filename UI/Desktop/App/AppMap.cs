// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.App
{
    internal static class AppMap
    {
        internal static readonly AppPageId[] Pages = (AppPageId[])Enum.GetValues(typeof(AppPageId));

        private static readonly AppView[][] views =
        {
            new[] { AppView.Home },
            new[] { AppView.Players },
            new[] { AppView.Camera, AppView.Freecam, AppView.Web, AppView.Framing, AppView.Walk },
            new[] { AppView.Light, AppView.FineTune, AppView.Sky, AppView.Time, AppView.Effects, AppView.SavedLooks },
            new[] { AppView.Overlays },
            new[] { AppView.Library, AppView.Studio, AppView.Paths, AppView.Export, AppView.Mixer },
            new[] { AppView.Live, AppView.Teams, AppView.Rules, AppView.Flags, AppView.Tags },
            new[] { AppView.Sound },
            new[] { AppView.Wardrobe, AppView.You },
            new[]
            {
                AppView.General, AppView.Appearance, AppView.Interface, AppView.Notifications, AppView.Keys, AppView.Presets,
                AppView.Obs, AppView.Performance, AppView.CheatAlerts
            }
        };

        private static readonly AppView[] all = (AppView[])Enum.GetValues(typeof(AppView));
        private static readonly AppPageId[] pageOf = Array.ConvertAll(all, FindPage);
        private static readonly PanelId?[] panelOf = Array.ConvertAll(all, FindPanel);
        private static readonly string[] pageTitles = Array.ConvertAll(Pages, page => page.ToString());
        private static readonly string[] titles = Array.ConvertAll(all, Name);

        internal static IReadOnlyList<AppView> Views(AppPageId page) => views[(int)page];

        internal static AppPageId PageOf(AppView view) => pageOf[(int)view];

        internal static PanelId? PanelOf(AppView view) => panelOf[(int)view];

        internal static string Title(AppView view) => titles[(int)view];

        internal static string Title(AppPageId page) => pageTitles[(int)page];

        private static AppPageId FindPage(AppView view) => (AppPageId)Array.FindIndex(views, group => Array.IndexOf(group, view) >= 0);

        internal static AppView ViewOf(PanelId panel, bool detailed = false) => panel switch
        {
            PanelId.Main or PanelId.MapLoader => AppView.Home,
            PanelId.Camera => AppView.Camera,
            PanelId.FreecamCamera => AppView.Freecam,
            PanelId.Web => AppView.Web,
            PanelId.Framing => AppView.Framing,
            PanelId.Wasd => AppView.Walk,
            PanelId.Zfx => detailed ? AppView.FineTune : AppView.Light,
            PanelId.Sky => AppView.Sky,
            PanelId.Time => AppView.Time,
            PanelId.ZfxEffects => AppView.Effects,
            PanelId.LookPresets => AppView.SavedLooks,
            PanelId.Nametag or PanelId.Leaderboard or PanelId.Scoreboard or PanelId.KillFeed or PanelId.ClosestLava or PanelId.MiniMap => AppView.Overlays,
            PanelId.ReplayLibrary => AppView.Library,
            PanelId.Replay => AppView.Studio,
            PanelId.CameraPath => AppView.Paths,
            PanelId.Export => AppView.Export,
            PanelId.Mixer => AppView.Mixer,
            PanelId.AutoRef or PanelId.AutoRefMatch => AppView.Live,
            PanelId.AutoRefTeams => AppView.Teams,
            PanelId.AutoRefRules => AppView.Rules,
            PanelId.AutoRefFlags => AppView.Flags,
            PanelId.TagManager => AppView.Tags,
            PanelId.Voice or PanelId.Soundboard => AppView.Sound,
            PanelId.Wardrobe => AppView.Wardrobe,
            PanelId.Player => AppView.You,
            PanelId.PlayerSettings => AppView.General,
            PanelId.App => AppView.Appearance,
            PanelId.Theme => AppView.Interface,
            PanelId.Notifications => AppView.Notifications,
            PanelId.Keybinds => AppView.Keys,
            PanelId.Presets => AppView.Presets,
            PanelId.Obs => AppView.Obs,
            PanelId.Performance => AppView.Performance,
            PanelId.CheatAlerts => AppView.CheatAlerts,
            _ => AppView.Home
        };

        private static PanelId? FindPanel(AppView view) => view switch
        {
            AppView.Home or AppView.Players or AppView.Overlays or AppView.Sound => null,
            AppView.FineTune => PanelId.Zfx,
            AppView.Live => PanelId.AutoRefMatch,
            _ => FirstPanel(view)
        };

        private static PanelId? FirstPanel(AppView view)
        {
            for (var panel = (PanelId)0; panel < PanelId.Count; panel++)
                if (ViewOf(panel) == view) return panel;
            return null;
        }

        private static string Name(AppView view) => view switch
        {
            AppView.Walk => "WASD",
            AppView.FineTune => "Fine Tune",
            AppView.SavedLooks => "Saved",
            AppView.Paths => "Camera Paths",
            AppView.Tags => "Tag Control",
            AppView.You => "Name And Color",
            AppView.Obs => "OBS",
            AppView.CheatAlerts => "Cheat Alerts",
            _ => view.ToString()
        };
    }
}
