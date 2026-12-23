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
using Zetori.GameCamera.Photo;
using Zetori.GameCamera.Vr;
using Zetori.Replay;
using Zetori.TagManager;
using Zetori.UI.Tips;
using Zetori.Player;
using Zetori.Base.Config.Keys;
using Zetori.Functions;
using Zetori.Zfx.Looks;

namespace Zetori.UI.Discovery
{
    internal static class HintCatalog
    {
        private const int CrowdSize = 3;
        private const string ClipNeedsInstantReplay = "ClipNeedsInstantReplay";

        private static readonly string ClipNeedsInstantReplayLine = SeenLine(ClipNeedsInstantReplay);

        internal static FeatureHint<PanelId>[] Build(HintSignals signals) => Array.ConvertAll(ForDesktop(signals), WhileLoaded);

        private static FeatureHint<PanelId> WhileLoaded(FeatureHint<PanelId> hint) => hint.Target is PanelId target
            ? new FeatureHint<PanelId>(hint.Id, hint.Text, target, () => FunctionLoader.Shows(target) && hint.Ready(), hint.Retired, hint.HoldSeconds, hint.Immediate)
            : hint;

        private static FeatureHint<PanelId>[] ForDesktop(HintSignals signals) => new[]
        {
            new FeatureHint<PanelId>(
                ClipNeedsInstantReplay,
                () => $"{KeyText(CasterConfig.ClipKey)} saves the last moments only while Instant Replay is on. Turn it on in Capture to keep them ready to save.",
                PanelId.Capture,
                () => signals.ClipPressedRecently,
                () => CasterConfig.InstantReplay.Value,
                0f, true),
            new FeatureHint<PanelId>(
                "SpectateKeys",
                () => $"Press 1 to 9 to watch another player (hold Shift for 10 to 19), 0 to watch yourself, or {KeyText(CasterConfig.PreviousPlayerKey)} and {KeyText(CasterConfig.NextPlayerKey)} to step through everyone. The Leaderboard shows each player's number.",
                PanelId.Leaderboard,
                () => InCrowdedRoom && CameraManager.ActiveMode == CameraMode.Spectator,
                () => signals.SwitchedPlayerByKey,
                30f),
            new FeatureHint<PanelId>(
                "FreecamFly",
                () => $"Hold the right mouse button to look around, and fly with {KeyText(CasterConfig.FlyForwardKey)}, {KeyText(CasterConfig.FlyLeftKey)}, {KeyText(CasterConfig.FlyBackKey)} and {KeyText(CasterConfig.FlyRightKey)}. {KeyText(CasterConfig.FlyUpKey)} and {KeyText(CasterConfig.FlyDownKey)} go up and down.",
                PanelId.FreecamCamera,
                () => CameraManager.ActiveMode == CameraMode.Freecam && !VrCameraRig.HeadsetActive,
                () => signals.FlewFreecam,
                6f),
            new FeatureHint<PanelId>(
                "Overlays",
                () => "Viewers can't tell who's who yet. Turn on NameTags, the Leaderboard or the MiniMap.",
                PanelId.Nametag,
                () => InCrowdedRoom && !AnyOverlayOn,
                () => AnyOverlayOn,
                90f),
            new FeatureHint<PanelId>(
                "TagManager",
                () => "You're the host of this infection room. Tag Manager lets you run the tag game yourself.",
                PanelId.TagManager,
                () => TagManagerControl.CanControl,
                () => ExploredPanels.IsExplored(PanelId.TagManager),
                20f),
            new FeatureHint<PanelId>(
                "WatchClip",
                () => "Saved. Open Replay to watch it back from any angle and jump between highlights.",
                PanelId.Replay,
                () => signals.ReplaySavedRecently,
                () => signals.PlayedReplay,
                2f, true),
            new FeatureHint<PanelId>(
                "PhotoBackground",
                () => "Photos can also show just the spectated player on a transparent or green-screen background, ready for a thumbnail.",
                PanelId.Capture,
                () => signals.PhotoSavedRecently && CasterConfig.PhotoBackground.Value == PhotoBackground.Scene,
                () => CasterConfig.PhotoBackground.Value != PhotoBackground.Scene,
                2f, true),
            new FeatureHint<PanelId>(
                "Search",
                () => $"Looking for a setting? Press {KeyText(CasterConfig.SearchKey)} to search every panel.",
                null,
                () => ExploredPanels.ExploredThisLaunch >= 4,
                () => signals.OpenedSearch,
                3f),
            new FeatureHint<PanelId>(
                "InstantReplay",
                () => $"Turn on Instant Replay in Capture and {KeyText(CasterConfig.ClipKey)} saves the last moments whenever something great happens.",
                PanelId.Capture,
                () => InCrowdedRoom && !CasterConfig.InstantReplay.Value && !ReplaySession.IsRecording && !ReplaySession.IsReplaying,
                () => CasterConfig.InstantReplay.Value || TipsSeen.Contains(ClipNeedsInstantReplayLine),
                300f),
            new FeatureHint<PanelId>(
                "EditHud",
                () => $"Press {KeyText(CasterConfig.EditHudKey)} to drag and resize the overlays with the mouse.",
                null,
                () => InRoom && AnyOverlayOn,
                () => signals.EditedHud,
                60f),
            new FeatureHint<PanelId>(
                "CameraWeb",
                () => "Camera Webs are fixed camera spots around the map that turn to follow the action by themselves.",
                PanelId.Web,
                () => InRoom && CameraManager.ActiveMode == CameraMode.Freecam,
                () => signals.UsedWebCamera,
                180f),
            new FeatureHint<PanelId>(
                "AutoRef",
                () => "Running a scrim? AutoRef can referee it by voice: teams, positions, timing and score.",
                PanelId.AutoRef,
                () => InRoom && CasterConfig.ScoreboardEnabled.Value && !AutoRefController.Enabled,
                () => signals.EnabledAutoRef || ExploredPanels.IsExplored(PanelId.AutoRef),
                120f),
            new FeatureHint<PanelId>(
                "Presets",
                () => "Save this setup as a preset, then set it as the default so it loads every time you start.",
                PanelId.Presets,
                () => SettingsHistory.CanUndo && signals.PresetCount == 0,
                () => signals.PresetCount > 0,
                300f),
            new FeatureHint<PanelId>(
                "ZfxPresets",
                () => $"ZFX comes with {ZfxPresets.All.Count} ready-made looks, from Clear View for ranked play to Cinematic. Pick one in the ZFX panel.",
                PanelId.Zfx,
                () => CasterConfig.Zfx.Enabled.Value && InRoom,
                () => CasterConfig.Zfx.Preset.Value != ZfxPresets.DefaultName || ExploredPanels.IsExplored(PanelId.Zfx),
                45f),
            new FeatureHint<PanelId>(
                "HidePanels",
                () => $"Press {KeyText(CasterConfig.MenuKey)} to hide the panels for a clean view, and again to bring them back.",
                null,
                () => InRoom,
                () => signals.UsedMenuKey,
                600f)
        };

        internal static FeatureHint<PanelId>[] BuildVr(VrHintSignals signals) => new[]
        {
            new FeatureHint<PanelId>(
                "VrCameraTablet",
                () => "Double-press A on your right controller to bring up the camera tablet.",
                null,
                () => FunctionLoader.IsLoaded(FunctionId.VrCamera) && CameraManager.ActiveMode == CameraMode.Camera,
                () => signals.ToggledTablet,
                60f),
            new FeatureHint<PanelId>(
                "VrMovePanel",
                () => "Grip a handle on the Zetori panel to move it wherever you like.",
                null,
                () => signals.PanelOpenings >= 2,
                () => signals.HeldPanel,
                2f),
            new FeatureHint<PanelId>(
                "VrPlayers",
                () => "Double-press X and open Players to change anyone's volume, spectate or film them, or mute and report them.",
                null,
                () => InCrowdedRoom,
                () => signals.VisitedPlayers,
                120f),
            new FeatureHint<PanelId>(
                "VrCameraShots",
                () => "The VR Camera page switches between first person, third person, follow and handheld shots, and saves camera spots.",
                null,
                () => signals.SawTablet && InRoom,
                () => signals.VisitedVrCamera,
                180f),
            new FeatureHint<PanelId>(
                "VrLooks",
                () => "Open the Look tab on the Zetori panel to change the sky or give the game a new look with ZFX.",
                null,
                () => InRoom && (FunctionLoader.IsLoaded(FunctionId.Zfx) || FunctionLoader.IsLoaded(FunctionId.Sky)),
                () => ExploredPanels.IsExplored(PanelId.Zfx) || ExploredPanels.IsExplored(PanelId.Sky),
                90f),
            new FeatureHint<PanelId>(
                "VrUnopened",
                () => "Panels you haven't opened yet have a dot on the Zetori panel's home page.",
                null,
                () => signals.PanelOpenings >= 1 && AnyUnopenedPanel,
                () => ExploredPanels.ExploredThisLaunch >= 3,
                300f)
        };

        internal static string SeenLine(string id) => FeatureHint<PanelId>.Key(id);

        private static bool InRoom => PhotonNetwork.InRoom;

        private static bool InCrowdedRoom => LiveRoom.Current?.PlayerCount >= CrowdSize;

        private static bool AnyUnopenedPanel
        {
            get
            {
                for (int i = 0; i < (int)PanelId.Count; i++)
                    if (!PanelCatalog.DesktopOnly((PanelId)i) && FunctionLoader.Shows((PanelId)i) && ExploredPanels.ShowsMarker((PanelId)i)) return true;
                return false;
            }
        }

        private static bool AnyOverlayOn =>
            CasterConfig.NameTags.Value || CasterConfig.LeaderboardEnabled.Value || CasterConfig.ScoreboardEnabled.Value
            || CasterConfig.KillFeedEnabled.Value || CasterConfig.ClosestLavaEnabled.Value || CasterConfig.MiniMapEnabled.Value;

        private static string KeyText(ConfigEntry<Key> entry) => KeyNames.Of(entry.Value);
    }
}
