// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Base.Config;
using Zetori.UI.InGame;
using Zetori.UI.Panels.AutoRef;
using Zetori.UI.Panels.Controls;
using Zetori.UI.Panels.Export;
using Zetori.UI.Panels.Library;

namespace Zetori.UI.Panels
{
    internal sealed class PanelContent
    {
        private readonly PanelOrchestrator owner;
        private readonly MainPanel main;
        private readonly SetupPanels setup;
        private readonly WorldPanels world = new WorldPanels();
        private readonly ReplayPanel replay = new ReplayPanel();
        private readonly KeybindPanel keybinds = new KeybindPanel();
        private readonly WebPanel web = new WebPanel();
        private readonly TagManagerPanel tagManager = new TagManagerPanel();
        private readonly LookPresetsPanel looks = new LookPresetsPanel();
        private readonly SkyPanel sky = new SkyPanel();
        private readonly SoundboardPanel soundboard = new SoundboardPanel();
        private readonly MixerPanel mixer = new MixerPanel();
        private readonly CameraPathPanel cameraPath = new CameraPathPanel();
        private readonly ReplayLibraryPanel library = new ReplayLibraryPanel();
        private readonly ExportPanel export = new ExportPanel();
        private readonly ObsPanel obs = new ObsPanel();
        private readonly AppPanel app;

        internal PanelContent(PanelOrchestrator owner)
        {
            this.owner = owner;
            main = new MainPanel(owner);
            setup = new SetupPanels(owner);
            app = new AppPanel(owner);
        }

        internal WorldPanels World => world;

        internal SkyPanel Sky => sky;

        internal SetupPanels Setup => setup;

        internal ObsPanel Obs => obs;

        internal ExportPanel Export => export;

        internal MixerPanel Mixer => mixer;

        internal WebPanel Web => web;

        internal AppPanel App => app;

        internal Action<IPanelSurface> For(PanelId id) => WithReset(id, Content(id));

        internal Action<IPanelSurface> Content(PanelId id) => id switch
        {
            PanelId.Main => main.Draw,
            PanelId.Replay => replay.Draw,
            PanelId.Camera => ViewPanels.DrawCamera,
            PanelId.Web => web.Draw,
            PanelId.Wasd => ViewPanels.DrawWasd,
            PanelId.FreecamCamera => ViewPanels.DrawFreecam,
            PanelId.MiniMap => ViewPanels.DrawMiniMap,
            PanelId.Nametag => OverlayPanels.DrawNameTags,
            PanelId.Leaderboard => OverlayPanels.DrawLeaderboard,
            PanelId.Scoreboard => OverlayPanels.DrawScoreboard,
            PanelId.ClosestLava => OverlayPanels.DrawClosestLava,
            PanelId.KillFeed => OverlayPanels.DrawKillFeed,
            PanelId.Time => world.DrawTime,
            PanelId.MapLoader => world.DrawMapLoader,
            PanelId.TagManager => tagManager.Draw,
            PanelId.Player => setup.DrawPlayer,
            PanelId.Wardrobe => owner.Wardrobe.Draw,
            PanelId.PlayerSettings => SetupPanels.DrawSettings,
            PanelId.Theme => setup.DrawUiControl,
            PanelId.Notifications => NotificationsPanel.Draw,
            PanelId.Presets => setup.DrawPresets,
            PanelId.Keybinds => keybinds.Draw,
            PanelId.Performance => PerformancePanel.Draw,
            PanelId.Zfx => ZfxShadersPanel.Draw,
            PanelId.ZfxEffects => ZfxEffectsPanel.Draw,
            PanelId.Sky => sky.Draw,
            PanelId.LookPresets => looks.Draw,
            PanelId.CheatAlerts => CheatAlertsPanel.Draw,
            PanelId.AutoRef => AutoRefPanel.DrawLauncher,
            PanelId.AutoRefMatch => AutoRefPanel.DrawMatch,
            PanelId.AutoRefTeams => AutoRefTeamsPanel.Draw,
            PanelId.AutoRefRules => AutoRefRulesPanel.Draw,
            PanelId.AutoRefFlags => AutoRefFlagsPanel.Draw,
            PanelId.Voice => VoicePanel.Draw,
            PanelId.Soundboard => soundboard.Draw,
            PanelId.Framing => FramingPanel.Draw,
            PanelId.Mixer => mixer.Draw,
            PanelId.CameraPath => cameraPath.Draw,
            PanelId.ReplayLibrary => library.Draw,
            PanelId.Export => export.Draw,
            PanelId.Obs => obs.Draw,
            PanelId.App => app.Draw,
            _ => DrawNothing
        };

        private Action<IPanelSurface> WithReset(PanelId id, Action<IPanelSurface> draw)
        {
            ConfigEntryBase[] settings = PanelSettings.For(id);
            if (settings.Length == 0) return draw;
            var reset = new ResetButton(PanelCatalog.Title(id), settings, id == PanelId.Theme ? owner.ReapplyFromConfig : null);
            return panel =>
            {
                draw(panel);
                reset.Draw(panel);
            };
        }

        internal Action<IPanelSurface> Described(PanelId id) => WithTip(PanelCatalog.Description(id), For(id));

        internal static Action<IPanelSurface> WithTip(string tip, Action<IPanelSurface> draw) => panel =>
        {
            if (CasterConfig.ShowTips.Value && panel is not InGameSurface) panel.Label(tip);
            draw(panel);
        };

        private static void DrawNothing(IPanelSurface panel) { }
    }
}
