// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.UI.Sections.AutoRef;
using Zetori.UI.Sections.Controls;
using Zetori.UI.Sections.Export;
using Zetori.UI.Sections.Library;

namespace Zetori.UI.Sections
{
    internal sealed class SectionContent
    {
        private readonly DesktopApp owner;
        private readonly MainSection main = new MainSection();
        private readonly SetupSections setup;
        private readonly WorldSections world = new WorldSections();
        private readonly ReplaySection replay = new ReplaySection();
        private readonly WebSection web = new WebSection();
        private readonly TagManagerSection tagManager = new TagManagerSection();
        private readonly LookPresetsSection looks = new LookPresetsSection();
        private readonly SkySection sky = new SkySection();
        private readonly SoundboardSection soundboard = new SoundboardSection();
        private readonly MixerSection mixer = new MixerSection();
        private readonly CameraPathSection cameraPath = new CameraPathSection();
        private readonly ReplayLibrarySection library = new ReplayLibrarySection();
        private readonly ExportSection export = new ExportSection();
        private readonly ObsSection obs = new ObsSection();
        private readonly AppSection app;

        internal SectionContent(DesktopApp owner)
        {
            this.owner = owner;
            setup = new SetupSections(owner);
            app = new AppSection(owner);
        }

        internal WorldSections World => world;

        internal SkySection Sky => sky;

        internal SetupSections Setup => setup;

        internal ObsSection Obs => obs;

        internal ExportSection Export => export;

        internal MixerSection Mixer => mixer;

        internal WebSection Web => web;

        internal AppSection App => app;

        internal Action<IControlSurface> For(SectionId id) => WithReset(id, Content(id));

        internal Action<IControlSurface> Content(SectionId id) => id switch
        {
            SectionId.Main => main.Draw,
            SectionId.Replay => replay.Draw,
            SectionId.Camera => ViewSections.DrawCamera,
            SectionId.Web => web.Draw,
            SectionId.MiniMap => ViewSections.DrawMiniMap,
            SectionId.Nametag => OverlaySections.DrawNameTags,
            SectionId.Leaderboard => OverlaySections.DrawLeaderboard,
            SectionId.Scoreboard => OverlaySections.DrawScoreboard,
            SectionId.ClosestLava => OverlaySections.DrawClosestLava,
            SectionId.KillFeed => OverlaySections.DrawKillFeed,
            SectionId.Time => world.DrawTime,
            SectionId.MapLoader => world.DrawMapLoader,
            SectionId.TagManager => tagManager.Draw,
            SectionId.Player => setup.DrawPlayer,
            SectionId.Wardrobe => owner.Wardrobe.Draw,
            SectionId.PlayerSettings => SetupSections.DrawSettings,
            SectionId.Theme => setup.DrawUiControl,
            SectionId.Notifications => NotificationsSection.Draw,
            SectionId.Presets => setup.DrawPresets,
            SectionId.Performance => PerformanceSection.Draw,
            SectionId.Zfx => ZfxShadersSection.Draw,
            SectionId.ZfxEffects => ZfxEffectsSection.Draw,
            SectionId.Sky => sky.Draw,
            SectionId.LookPresets => looks.Draw,
            SectionId.CheatAlerts => CheatAlertsSection.Draw,
            SectionId.AutoRef => AutoRefSection.DrawLauncher,
            SectionId.AutoRefMatch => AutoRefSection.DrawMatch,
            SectionId.AutoRefTeams => AutoRefTeamsSection.Draw,
            SectionId.AutoRefRules => AutoRefRulesSection.Draw,
            SectionId.AutoRefFlags => AutoRefFlagsSection.Draw,
            SectionId.Voice => VoiceSection.Draw,
            SectionId.Soundboard => soundboard.Draw,
            SectionId.Framing => FramingSection.Draw,
            SectionId.Mixer => mixer.Draw,
            SectionId.CameraPath => cameraPath.Draw,
            SectionId.ReplayLibrary => library.Draw,
            SectionId.Export => export.Draw,
            SectionId.Obs => obs.Draw,
            _ => DrawNothing
        };

        private Action<IControlSurface> WithReset(SectionId id, Action<IControlSurface> draw)
        {
            ConfigEntryBase[] settings = SectionSettings.For(id);
            if (settings.Length == 0) return draw;
            var reset = new ResetButton(SectionCatalog.Title(id), settings);
            return surface =>
            {
                draw(surface);
                reset.Draw(surface);
            };
        }

        private static void DrawNothing(IControlSurface surface) { }
    }
}
