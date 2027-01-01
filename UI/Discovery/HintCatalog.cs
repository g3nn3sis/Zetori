// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Onboarding;
using BepInEx.Configuration;
using Photon.Pun;
using UnityEngine.InputSystem;
using Zetori.AutoRef;
using Zetori.Base.Config;
using Zetori.GameCamera;
using Zetori.GameCamera.Vr;
using Zetori.TagManager;
using Zetori.Player;
using Zetori.Base.Config.Keys;
using Zetori.UI.Sections;
using Zetori.Zfx.Shaders.Looks;

namespace Zetori.UI.Discovery
{
    internal static class HintCatalog
    {
        private const int CrowdSize = 3;

        internal static FeatureHint<SectionId>[] Build(HintSignals signals) => new[]
        {
            new FeatureHint<SectionId>(
                "SpectateKeys",
                () => $"Press 1 to 9 to watch another player (hold Shift for 10 to 19), 0 to watch yourself, or {KeyText(CasterConfig.PreviousPlayerKey)} and {KeyText(CasterConfig.NextPlayerKey)} to step through everyone. The Leaderboard shows each player's number.",
                SectionId.Leaderboard,
                () => InCrowdedRoom && CameraManager.ActiveMode == CameraMode.Spectator,
                () => signals.SwitchedPlayerByKey,
                30f),
            new FeatureHint<SectionId>(
                "FreecamFly",
                () => $"Hold the right mouse button to look around, and fly with {KeyText(CasterConfig.FlyForwardKey)}, {KeyText(CasterConfig.FlyLeftKey)}, {KeyText(CasterConfig.FlyBackKey)} and {KeyText(CasterConfig.FlyRightKey)}. {KeyText(CasterConfig.FlyUpKey)} and {KeyText(CasterConfig.FlyDownKey)} go up and down.",
                SectionId.FreecamCamera,
                () => CameraManager.ActiveMode == CameraMode.Freecam && !VrCameraRig.HeadsetActive,
                () => signals.FlewFreecam,
                6f),
            new FeatureHint<SectionId>(
                "Overlays",
                () => "Viewers can't tell who's who yet. Turn on NameTags, the Leaderboard or the MiniMap.",
                SectionId.Nametag,
                () => InCrowdedRoom && !AnyOverlayOn,
                () => AnyOverlayOn,
                90f),
            new FeatureHint<SectionId>(
                "TagManager",
                () => "You're the host of this infection room. Tag Manager lets you run the tag game yourself.",
                SectionId.TagManager,
                () => TagManagerControl.CanControl,
                () => ExploredSections.IsExplored(SectionId.TagManager),
                20f),
            new FeatureHint<SectionId>(
                "WatchClip",
                () => "Saved. Open Replays to watch it back from any angle and jump between highlights.",
                SectionId.ReplayLibrary,
                () => signals.ReplaySavedRecently,
                () => signals.PlayedReplay,
                2f, true),
            new FeatureHint<SectionId>(
                "Search",
                () => $"Looking for a setting? Press {KeyText(CasterConfig.SearchKey)} to search every page.",
                null,
                () => ExploredSections.ExploredThisLaunch >= 4,
                () => signals.OpenedSearch,
                3f),
            new FeatureHint<SectionId>(
                "EditHud",
                () => $"Press {KeyText(CasterConfig.EditHudKey)} to drag and resize the overlays with the mouse.",
                null,
                () => InRoom && AnyOverlayOn,
                () => signals.EditedHud,
                60f),
            new FeatureHint<SectionId>(
                "CameraWeb",
                () => "Camera Webs are fixed camera spots around the map that turn to follow the action by themselves.",
                SectionId.Web,
                () => InRoom && CameraManager.ActiveMode == CameraMode.Freecam,
                () => signals.UsedWebCamera,
                180f),
            new FeatureHint<SectionId>(
                "AutoRef",
                () => "Running a scrim? AutoRef can referee it by voice: teams, positions, timing and score.",
                SectionId.AutoRef,
                () => InRoom && CasterConfig.ScoreboardEnabled.Value && !AutoRefController.Enabled,
                () => signals.EnabledAutoRef || ExploredSections.IsExplored(SectionId.AutoRef),
                120f),
            new FeatureHint<SectionId>(
                "Presets",
                () => "Save this setup as a preset, then set it as the default so it loads every time you start.",
                SectionId.Presets,
                () => SettingsHistory.CanUndo && signals.PresetCount == 0,
                () => signals.PresetCount > 0,
                300f),
            new FeatureHint<SectionId>(
                "ZfxPresets",
                () => $"ZFX Shaders comes with {ZfxPresets.All.Count} presets, from First Light to Milky Way. Most bring their own hour and sky.",
                SectionId.Zfx,
                () => CasterConfig.Zfx.Enabled.Value && InRoom,
                () => CasterConfig.Zfx.Preset.Value != ZfxPresets.DefaultName || ExploredSections.IsExplored(SectionId.Zfx),
                45f),
            new FeatureHint<SectionId>(
                "HidePanels",
                () => $"Press {KeyText(CasterConfig.MenuKey)} to hide the app for a clean view, and again to bring it back.",
                null,
                () => InRoom,
                () => signals.UsedMenuKey,
                600f)
        };

        internal static FeatureHint<SectionId>[] BuildVr(VrHintSignals signals) => new[]
        {
            new FeatureHint<SectionId>(
                "VrCameraTablet",
                () => "Double-press A on your right controller to bring up the camera tablet.",
                null,
                () => CameraManager.ActiveMode == CameraMode.Camera,
                () => signals.ToggledTablet,
                60f),
            new FeatureHint<SectionId>(
                "VrMovePanel",
                () => "Grip a handle on the Zetori panel to move it wherever you like.",
                null,
                () => signals.PanelOpenings >= 2,
                () => signals.HeldPanel,
                2f),
            new FeatureHint<SectionId>(
                "VrPlayers",
                () => "Double-press X and open Players to change anyone's volume, spectate or film them, or mute and report them.",
                null,
                () => InCrowdedRoom,
                () => signals.VisitedPlayers,
                120f),
            new FeatureHint<SectionId>(
                "VrCameraShots",
                () => "The VR Camera page switches between first person, third person, follow and handheld shots, and saves camera spots.",
                null,
                () => signals.SawTablet && InRoom,
                () => signals.VisitedVrCamera,
                180f),
            new FeatureHint<SectionId>(
                "VrLooks",
                () => "Open the Look tab on the Zetori panel to change the sky or give the game a new look with ZFX Shaders.",
                null,
                () => InRoom,
                () => ExploredSections.IsExplored(SectionId.Zfx) || ExploredSections.IsExplored(SectionId.Sky),
                90f),
            new FeatureHint<SectionId>(
                "VrUnopened",
                () => "Pages you haven't opened yet have a dot on the Zetori panel's home page.",
                null,
                () => signals.PanelOpenings >= 1 && AnyUnopenedPage,
                () => ExploredSections.ExploredThisLaunch >= 3,
                300f)
        };

        internal static string SeenLine(string id) => FeatureHint<SectionId>.Key(id);

        private static bool InRoom => PhotonNetwork.InRoom;

        private static bool InCrowdedRoom => LiveRoom.Current?.PlayerCount >= CrowdSize;

        private static bool AnyUnopenedPage
        {
            get
            {
                for (int i = 0; i < (int)SectionId.Count; i++)
                    if (!SectionCatalog.DesktopOnly((SectionId)i) && ExploredSections.ShowsMarker((SectionId)i)) return true;
                return false;
            }
        }

        private static bool AnyOverlayOn =>
            CasterConfig.NameTags.Value || CasterConfig.LeaderboardEnabled.Value || CasterConfig.ScoreboardEnabled.Value
            || CasterConfig.KillFeedEnabled.Value || CasterConfig.ClosestLavaEnabled.Value || CasterConfig.MiniMapEnabled.Value;

        private static string KeyText(ConfigEntry<Key> entry) => KeyNames.Of(entry.Value);
    }
}
