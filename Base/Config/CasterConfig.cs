// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.AutoRef.Rules;
using Zetori.AutoRef.Rules.Flagging;
using Zetori.AutoRef.Rules.Teams;
using Zetori.AutoRef.Rules.Warnings;
using Zetori.AutoRef.Speech;
using Zetori.GameCamera;
using Zetori.GameCamera.Framing;
using Zetori.GameCamera.Modes;
using Zetori.GameCamera.Transitions;
using Zetori.GameCamera.Vr;
using Zetori.Hud;
using Zetori.Mic.Ducking;
using Zetori.Obs;
using Zetori.Replay.Export;
using Zetori.Replay.CameraPaths;
using Zetori.Replay.Library;
using Zetori.Hud.Layout;
using Zetori.Hud.Overlays.League;
using Zetori.Replay.Timeline;
using Zetori.Shared;
using Zetori.Shared.Assets;
using Zetori.UI;
using Zetori.UI.InGame.Pages;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using Zetori.UI.Toasts;
using Zetori.Base.Config.Keys;
using Zetori.SavedLooks;
using Zetori.Sky;
using Zetori.UI.Desktop.App;
using Zetori.UI.Desktop.Styling;
using Zetori.Zfx.Effects;
using Zetori.Zfx.Shaders;
using Zetori.Zfx.Shaders.Looks;
using Zetori.UI.Gradients;

namespace Zetori.Base.Config
{
    internal static class CasterConfig
    {
        private const float SaveDelay = 1f;

        private static readonly ConfigEntry<string>[] panelPositions = new ConfigEntry<string>[(int)PanelId.Count];
        private static ConfigFile? file;
        private static SettingsOverride? overriding;
        private static HashSet<(string Section, string Key)> presetKeys = new HashSet<(string Section, string Key)>();
        private static HashSet<(string Section, string Key)> storedKeys = new HashSet<(string Section, string Key)>();
        private static bool dirty;
        private static float lastChange;

        internal static ZfxSettings Zfx = null!;
        internal static TransitionSettings Transitions = null!;
        internal static FramingSettings Framing = null!;
        internal static LetterboxSettings Letterbox = null!;
        internal static DuckingSettings Ducking = null!;
        internal static ExportSettings Export = null!;
        internal static ObsSettings Obs = null!;
        internal static CameraPathSettings CameraPaths = null!;
        internal static ReplayLibrarySettings Library = null!;
        internal static EffectSettings Effects = null!;
        internal static SkySettings Sky = null!;
        internal static DesktopStyleSettings Style = null!;
        internal static DesktopWindowSettings Windows = null!;
        internal static AppSettings App = null!;
        internal static ConfigEntry<string> WindowState = null!;
        internal static LookSettings Look = null!;

        internal static ConfigEntry<CameraMode> ActiveCameraMode = null!;
        internal static ConfigEntry<VrCameraMode> VrMode = null!;
        internal static ConfigEntry<bool> VrFirstPersonCosmetics = null!;
        internal static ConfigEntry<bool> VrRollLock = null!;
        internal static ConfigEntry<bool> VrSmoothing = null!;
        internal static ConfigEntry<float> FieldOfView = null!;
        internal static ConfigEntry<float> NearClipPlane = null!;
        internal static ConfigEntry<bool> AudioListener = null!;
        internal static ConfigEntry<float> HeadDistance = null!;
        internal static ConfigEntry<float> PositionSmoothing = null!;
        internal static ConfigEntry<float> RotationSmoothing = null!;
        internal static ConfigEntry<float> OrbitSpeed = null!;
        internal static ConfigEntry<OrbitPart> OrbitFollows = null!;
        internal static ConfigEntry<float> BodyLerping = null!;
        internal static ConfigEntry<bool> RegisterNewRigs = null!;
        internal static ConfigEntry<bool> Microphone = null!;
        internal static ConfigEntry<Key> PushToTalkKey = null!;
        internal static ConfigEntry<Key> NextPlayerKey = null!;
        internal static ConfigEntry<Key> PreviousPlayerKey = null!;
        internal static ConfigEntry<Key> ReplayPauseKey = null!;
        internal static ConfigEntry<Key> ReplayTimelineKey = null!;
        internal static ConfigEntry<Key> FrameBackKey = null!;
        internal static ConfigEntry<Key> FrameForwardKey = null!;
        internal static ConfigEntry<TimelineEdge> ReplayTimelineEdge = null!;
        internal static ConfigEntry<Key> MarkerKey = null!;
        internal static ConfigEntry<Key> OrbitLeftKey = null!;
        internal static ConfigEntry<Key> OrbitRightKey = null!;
        internal static ConfigEntry<Key> OrbitUpKey = null!;
        internal static ConfigEntry<Key> OrbitDownKey = null!;
        internal static ConfigEntry<Key> OrbitResetKey = null!;

        internal static ConfigEntry<string> WebName = null!;
        internal static ConfigEntry<bool> WebDynamic = null!;
        internal static ConfigEntry<Key> WebNextNodeKey = null!;
        internal static ConfigEntry<Key> WebPreviousNodeKey = null!;
        internal static ConfigEntry<Key> WebPlaceNodeKey = null!;
        internal static ConfigEntry<Key> WebRemoveNodeKey = null!;

        internal static ConfigEntry<bool> Wasd = null!;
        internal static ConfigEntry<bool> MouseClick = null!;
        internal static ConfigEntry<float> MovementSpeed = null!;
        internal static ConfigEntry<float> MouseSpeed = null!;
        internal static ConfigEntry<Key> FlyForwardKey = null!;
        internal static ConfigEntry<Key> FlyBackKey = null!;
        internal static ConfigEntry<Key> FlyLeftKey = null!;
        internal static ConfigEntry<Key> FlyRightKey = null!;
        internal static ConfigEntry<Key> FlyUpKey = null!;
        internal static ConfigEntry<Key> FlyDownKey = null!;
        internal static ConfigEntry<Key> NoClipKey = null!;

        internal static ConfigEntry<float> FreecamMovementSpeed = null!;
        internal static ConfigEntry<float> FreecamRotationSensitivity = null!;

        internal static ConfigEntry<bool> NameTags = null!;
        internal static ConfigEntry<bool> NameTagPlayerColor = null!;
        internal static ConfigEntry<bool> NameTagFps = null!;
        internal static ConfigEntry<bool> NameTagPlatform = null!;
        internal static ConfigEntry<bool> NameTagZetori = null!;
        internal static ConfigEntry<int> NameTagFont = null!;
        internal static ConfigEntry<float> NameTagSize = null!;
        internal static ConfigEntry<float> NameTagNameHeight = null!;
        internal static ConfigEntry<float> NameTagNameSize = null!;
        internal static ConfigEntry<float> NameTagFpsOffset = null!;
        internal static ConfigEntry<float> NameTagFpsSize = null!;
        internal static ConfigEntry<bool> NameTagSwapLogos = null!;
        internal static ConfigEntry<float> NameTagLogoGap = null!;
        internal static ConfigEntry<float> NameTagPlatformLogoSize = null!;
        internal static ConfigEntry<float> NameTagZetoriLogoSize = null!;
        internal static ConfigEntry<bool> MiniMapEnabled = null!;
        internal static ConfigEntry<bool> MiniMapDraggable = null!;
        internal static ConfigEntry<float> MiniMapSize = null!;
        internal static ConfigEntry<float> MiniMapHeight = null!;
        internal static ConfigEntry<float> MiniMapOffsetX = null!;
        internal static ConfigEntry<float> MiniMapOffsetY = null!;
        internal static ConfigEntry<HudPosition> MiniMapPosition = null!;
        internal static ConfigEntry<bool> DiscordPresence = null!;
        internal static ConfigEntry<bool> HideRoomCodes = null!;
        internal static ConfigEntry<bool> CheatAlerts = null!;
        internal static ConfigEntry<bool> CheatAlertGameReports = null!;
        internal static ConfigEntry<bool> CheatAlertModData = null!;
        internal static ConfigEntry<bool> CheatAlertQuestTweaks = null!;
        internal static ConfigEntry<bool> CheatAlertTagReach = null!;
        internal static ConfigEntry<bool> CheatAlertNetworkSpam = null!;
        internal static ConfigEntry<bool> CheatAlertMasterTheft = null!;
        internal static ConfigEntry<bool> CheatAlertPropertyTampering = null!;
        internal static ConfigEntry<bool> CheatAlertLagTricks = null!;
        internal static ConfigEntry<bool> CheatAlertLogRawStats = null!;

        internal static ConfigEntry<int> HudFont = null!;

        internal static ConfigEntry<bool> LeaderboardEnabled = null!;
        internal static ConfigEntry<HudStyle> LeaderboardStyle = null!;
        internal static ConfigEntry<int> LeaderboardFont = null!;
        internal static ConfigEntry<float> LeaderboardScale = null!;
        internal static ConfigEntry<bool> LeaderboardPlatformIcons = null!;
        internal static ConfigEntry<bool> LeaderboardFps = null!;
        internal static ConfigEntry<float> LeaderboardOffsetX = null!;
        internal static ConfigEntry<float> LeaderboardOffsetY = null!;
        internal static ConfigEntry<HudPosition> LeaderboardPosition = null!;

        internal static ConfigEntry<bool> ClosestLavaEnabled = null!;
        internal static ConfigEntry<HudStyle> ClosestLavaStyle = null!;
        internal static ConfigEntry<int> ClosestLavaFont = null!;
        internal static ConfigEntry<float> ClosestLavaScale = null!;
        internal static ConfigEntry<float> ClosestLavaOffsetX = null!;
        internal static ConfigEntry<float> ClosestLavaOffsetY = null!;

        internal static ConfigEntry<bool> ScoreboardEnabled = null!;
        internal static ConfigEntry<HudStyle> ScoreboardStyle = null!;
        internal static ConfigEntry<LeagueColors> ScoreboardLeagueColors = null!;
        internal static ConfigEntry<int> ScoreboardFont = null!;
        internal static ConfigEntry<float> ScoreboardScale = null!;
        internal static ConfigEntry<float> ScoreboardOffsetX = null!;
        internal static ConfigEntry<float> ScoreboardOffsetY = null!;
        internal static ConfigEntry<HudPosition> ScoreboardPosition = null!;
        internal static ConfigEntry<string> ScoreboardTeamAName = null!;
        internal static ConfigEntry<string> ScoreboardTeamBName = null!;
        internal static ConfigEntry<int> ScoreboardTeamAScore = null!;
        internal static ConfigEntry<int> ScoreboardTeamBScore = null!;
        internal static ConfigEntry<Key> ScoreboardStartKey = null!;
        internal static ConfigEntry<Key> ScoreboardPauseKey = null!;
        internal static ConfigEntry<Key> ScoreboardResetKey = null!;
        internal static ConfigEntry<Key> ScoreboardHalfKey = null!;
        internal static ConfigEntry<Key> ScoreboardTeamAUpKey = null!;
        internal static ConfigEntry<Key> ScoreboardTeamADownKey = null!;
        internal static ConfigEntry<Key> ScoreboardTeamBUpKey = null!;
        internal static ConfigEntry<Key> ScoreboardTeamBDownKey = null!;

        internal static ConfigEntry<bool> KillFeedEnabled = null!;
        internal static ConfigEntry<HudStyle> KillFeedStyle = null!;
        internal static ConfigEntry<int> KillFeedFont = null!;
        internal static ConfigEntry<float> KillFeedScale = null!;
        internal static ConfigEntry<float> KillFeedOffsetX = null!;
        internal static ConfigEntry<float> KillFeedOffsetY = null!;
        internal static ConfigEntry<HudPosition> KillFeedPosition = null!;

        internal static ConfigEntry<bool> TagManagerEnabled = null!;
        internal static ConfigEntry<bool> TagManagerRefereeOnly = null!;
        internal static ConfigEntry<bool> TagManagerPlayerTags = null!;
        internal static ConfigEntry<bool> TagManagerLocalFirst = null!;
        internal static ConfigEntry<bool> TagManagerLocalAndRandom = null!;

        internal static ConfigEntry<float> AutoRefTimecap = null!;
        internal static ConfigEntry<float> AutoRefHeadStart = null!;
        internal static ConfigEntry<float> AutoRefGrace = null!;
        internal static ConfigEntry<int> AutoRefFirstTo = null!;
        internal static ConfigEntry<bool> AutoRefWarningsEnabled = null!;
        internal static ConfigEntry<int> AutoRefWarnings = null!;
        internal static ConfigEntry<float> AutoRefTieWindow = null!;
        internal static ConfigEntry<string> AutoRefTeamAName = null!;
        internal static ConfigEntry<string> AutoRefTeamBName = null!;
        internal static ConfigEntry<float> AutoRefColorTolerance = null!;
        internal static ConfigEntry<bool> AutoRefShowBounds = null!;
        internal static ConfigEntry<string> AutoRefVoice = null!;
        internal static ConfigEntry<int> AutoRefVoiceRate = null!;
        internal static ConfigEntry<float> AutoRefVoicePitch = null!;
        internal static ConfigEntry<VoiceEffect> AutoRefVoiceEffect = null!;
        internal static ConfigEntry<float> AutoRefVolume = null!;

        internal static ConfigEntry<string> SpeechVoice = null!;
        internal static ConfigEntry<int> SpeechRate = null!;
        internal static ConfigEntry<float> SpeechPitch = null!;
        internal static ConfigEntry<VoiceEffect> SpeechEffect = null!;
        internal static ConfigEntry<float> SpeechVolume = null!;
        internal static ConfigEntry<bool> SpeechHearMyself = null!;
        internal static ConfigEntry<bool> SpeechLoop = null!;
        internal static ConfigEntry<float> SoundboardVolume = null!;
        internal static ConfigEntry<bool> SoundboardHearMyself = null!;
        internal static ConfigEntry<bool> SoundboardLoop = null!;
        internal static ConfigEntry<TeamSource> AutoRefTeamSource = null!;
        internal static ConfigEntry<bool> AutoRefEvenTeams = null!;
        internal static ConfigEntry<bool> AutoRefCoinToss = null!;
        internal static ConfigEntry<int> AutoRefTeamAPlayers = null!;
        internal static ConfigEntry<int> AutoRefTeamBPlayers = null!;
        internal static ConfigEntry<string> AutoRefTeamAConditions = null!;
        internal static ConfigEntry<string> AutoRefTeamBConditions = null!;
        internal static ConfigEntry<WarningScope> AutoRefWarningScope = null!;
        internal static ConfigEntry<WarningPenalty> AutoRefWarningPenalty = null!;
        internal static ConfigEntry<bool> AutoRefWarningsResetEachRound = null!;
        internal static ConfigEntry<FlagAction> AutoRefFalseStarts = null!;
        internal static ConfigEntry<float> AutoRefPenaltySeconds = null!;
        internal static ConfigEntry<float> AutoRefFalseStartLeeway = null!;
        internal static ConfigEntry<string> AutoRefFlagRules = null!;

        internal static ConfigEntry<string> PlayerName = null!;
        internal static ConfigEntry<float> PlayerRed = null!;
        internal static ConfigEntry<float> PlayerGreen = null!;
        internal static ConfigEntry<float> PlayerBlue = null!;

        internal static ConfigEntry<bool> DisableVSync = null!;
        internal static ConfigEntry<bool> UncapFps = null!;
        internal static ConfigEntry<bool> DisableAfkKick = null!;
        internal static ConfigEntry<bool> StickTime = null!;

        internal static ConfigEntry<string> Theme = null!;
        internal const float MinimumUiScale = 0.75f;
        internal const float MaximumUiScale = 1f;
        internal const float MaximumPositionSmoothing = 0.95f;
        internal const float MaximumRotationSmoothing = 0.75f;
        internal const float MinimumNameTagSize = 0.5f;
        internal const float MaximumNameTagSize = 2f;

        internal static ConfigEntry<float> UiScale = null!;
        internal static ConfigEntry<bool> SnapPanels = null!;
        internal static ConfigEntry<bool> AdvancedMode = null!;
        internal static ConfigEntry<bool> InteractionSoundsEnabled = null!;
        internal static ConfigEntry<float> InteractionVolume = null!;
        internal static ConfigEntry<bool> ShowTips = null!;
        internal static ConfigEntry<bool> FeatureHints = null!;
        internal static ConfigEntry<bool> HoverHelp = null!;
        internal static ConfigEntry<Key> MenuKey = null!;
        internal static ConfigEntry<Key> SearchKey = null!;
        internal static ConfigEntry<Key> UndoKey = null!;
        internal static ConfigEntry<Key> EditHudKey = null!;
        internal static ConfigEntry<Key> VrPreviewKey = null!;
        internal static ConfigEntry<Key> VrPreviewPanelKey = null!;
        internal static ConfigEntry<Key> VrPreviewCameraKey = null!;
        internal static ConfigEntry<Key> HideBroadcastHudKey = null!;
        internal static ConfigEntry<float> PanelOpacity = null!;
        internal static ConfigEntry<bool> CompactPanels = null!;
        internal static ConfigEntry<bool> Toasts = null!;
        internal static ConfigEntry<ToastCorner> ToastPosition = null!;
        internal static ConfigEntry<float> ToastScale = null!;
        internal static ConfigEntry<float> ToastHeadsetScale = null!;
        internal static ConfigEntry<float> ToastHeadsetX = null!;
        internal static ConfigEntry<float> ToastHeadsetY = null!;
        internal static ConfigEntry<bool> ToastScreenMatchesHeadset = null!;
        internal static ConfigEntry<float> ToastSeconds = null!;
        internal static ConfigEntry<int> ToastLimit = null!;
        internal static ConfigEntry<bool> ToastRoom = null!;
        internal static ConfigEntry<bool> ToastPlayers = null!;
        internal static ConfigEntry<bool> ToastRecording = null!;
        internal static ConfigEntry<bool> ToastReplays = null!;
        internal static ConfigEntry<bool> ToastPresets = null!;
        internal static ConfigEntry<bool> AutoHidePanels = null!;
        internal static ConfigEntry<float> AutoHideSeconds = null!;
        internal static ConfigEntry<float> CustomThemeRed = null!;
        internal static ConfigEntry<float> CustomThemeGreen = null!;
        internal static ConfigEntry<float> CustomThemeBlue = null!;
        internal static ConfigEntry<string> SavedCustomColors = null!;
        internal static ConfigEntry<bool> PanelGradient = null!;
        internal static ConfigEntry<string> PanelGradientColors = null!;
        internal static ConfigEntry<GradientDirection> PanelGradientDirection = null!;
        internal static ConfigEntry<bool> PanelGradientAnimated = null!;
        internal static ConfigEntry<string> SavedGradients = null!;
        internal static ConfigEntry<bool> AutoSave = null!;

        internal const float MinimumInGamePanelSize = 0.75f;
        internal const float MaximumInGamePanelSize = 1.5f;
        internal const float MinimumHoldTime = 0.35f;
        internal const float MaximumHoldTime = 1.2f;

        internal static ConfigEntry<float> InGamePanelSize = null!;
        internal static ConfigEntry<bool> InGamePanelHaptics = null!;
        internal static ConfigEntry<float> InGameHoldTime = null!;
        internal static ConfigEntry<HomeShortcut> InGameShortcut1 = null!;
        internal static ConfigEntry<HomeShortcut> InGameShortcut2 = null!;
        internal static ConfigEntry<HomeShortcut> InGameShortcut3 = null!;
        internal static ConfigEntry<bool> InGamePanelOnStream = null!;
        internal static ConfigEntry<bool> InGamePreviewPanel = null!;
        internal static ConfigEntry<bool> InGameYouPanel = null!;

        internal static ConfigEntry<string> IgnoredUpdate = null!;

        internal static void Bind(ConfigFile config)
        {
            file = config;
            HashSet<(string Section, string Key)> stored = StoredKeys(config);
            config.SaveOnConfigSet = false;

            AdvancedMode = config.Bind("Mode", "Advanced", stored.Count > 0, "Advanced shows every panel and setting. Simple keeps what a recording needs; hidden settings keep their values.");
            Zfx = new ZfxSettings(config);
            Effects = new EffectSettings(config);
            Sky = new SkySettings(config);
            Look = new LookSettings(Zfx.All.Concat(Effects.All).Concat(Sky.All));
            Transitions = new TransitionSettings(config);
            Framing = new FramingSettings(config);
            Letterbox = new LetterboxSettings(config);
            Ducking = new DuckingSettings(config);
            Export = new ExportSettings(config);
            Obs = new ObsSettings(config);
            CameraPaths = new CameraPathSettings(config);
            Library = new ReplayLibrarySettings(config);

            ActiveCameraMode = config.Bind("Camera", "Mode", CameraMode.Spectator, "Default shows your own first person view, Spectator follows the selected player, Freecam flies the camera on its own (not in VR), Web watches the action from placed nodes, Camera uses the in-game VR camera tablet.");
            VrMode = config.Bind("VR Camera", "Mode", VrCameraMode.Handheld, "What the in-game VR camera shows: FirstPerson, ThirdPerson, Follower or Handheld.");
            VrFirstPersonCosmetics = config.Bind("VR Camera", "First Person Cosmetics", true, "Whether the in-game VR camera shows your own cosmetics in first person.");
            VrRollLock = config.Bind("VR Camera", "Roll Lock", false, "Keeps the in-game VR camera's first person view level when you tilt your head.");
            VrSmoothing = config.Bind("VR Camera", "Smooth Camera", false, "Very slightly smooths the in-game VR camera's first person view without bringing your body into shot.");
            FieldOfView = Range(config, "Camera", "Field Of View", 100f, 10f, 130f, "How wide the spectator camera sees, in degrees.");
            NearClipPlane = Range(config, "Camera", "Near Clip", 0.01f, 0.01f, 0.99f, "Anything closer to the camera than this many metres is not drawn. Raise it to see through walls the camera brushes against.");
            AudioListener = config.Bind("Camera", "Audio Listener", true, "Hear the game from the spectator camera.");
            HeadDistance = Range(config, "Camera", "Head Distance", 0f, 0f, 0.99f, "0 is first person, anything higher orbits the player.");
            PositionSmoothing = Range(config, "Camera", "Position Smoothing", 0.05f, 0f, MaximumPositionSmoothing, "How much the orbit camera lags behind the player. 0 follows instantly.");
            RotationSmoothing = Range(config, "Camera", "Rotation Smoothing", 0f, 0f, MaximumRotationSmoothing, "How much the orbit camera's rotation lags behind. 0 follows instantly.");
            OrbitSpeed = Range(config, "Camera", "Orbit Speed", 150f, 10f, 600f, "Arrow key orbit speed in degrees per second.");
            OrbitFollows = config.Bind("Camera", "Orbit Follows", OrbitPart.Body, "Which part of the spectated player the orbit camera's rotation follows: Body turns with their body, Head turns and tilts with where they look, so the camera rises above them when they look down.");
            BodyLerping = Range(config, "Camera", "Body Lerping", 1f, 0.1f, 2.5f, "Multiplier on how quickly other players' rigs move to their networked position.");
            RegisterNewRigs = config.Bind("Camera", "Register New Rigs", true, "Keep the player list updated as players join and leave.");
            Microphone = config.Bind("Camera", "Microphone", false, "On is all chat, off is push to talk.");
            PushToTalkKey = config.Bind("Camera", "Hold To Talk Key", Key.V, "Hold to open the mic to all chat; release returns to the Microphone setting (push to talk by default).");
            NextPlayerKey = config.Bind("Camera", "Next Player Key", Key.RightBracket, "Spectate the next player in the list.");
            PreviousPlayerKey = config.Bind("Camera", "Previous Player Key", Key.LeftBracket, "Spectate the previous player in the list.");
            OrbitLeftKey = config.Bind("Camera", "Orbit Left Key", Key.LeftArrow, "Hold to orbit the spectator camera left.");
            OrbitRightKey = config.Bind("Camera", "Orbit Right Key", Key.RightArrow, "Hold to orbit the spectator camera right.");
            OrbitUpKey = config.Bind("Camera", "Orbit Up Key", Key.UpArrow, "Hold to orbit the spectator camera up.");
            OrbitDownKey = config.Bind("Camera", "Orbit Down Key", Key.DownArrow, "Hold to orbit the spectator camera down.");
            OrbitResetKey = config.Bind("Camera", "Reset Orbit Key", Key.R, "Put the orbit camera back behind the spectated player.");
            ReplayPauseKey = config.Bind("Replay", "Pause Key", Key.P, "Pause and unpause the replay while in replay mode.");
            ReplayTimelineKey = config.Bind("Replay", "Timeline Key", Key.F1, "Show and hide the replay timeline while in replay mode.");
            FrameBackKey = config.Bind("Replay", "Frame Back Key", Key.Comma, "Pause the replay and step back one recorded frame.");
            FrameForwardKey = config.Bind("Replay", "Frame Forward Key", Key.Period, "Pause the replay and step forward one recorded frame.");
            ReplayTimelineEdge = config.Bind("Replay", "Timeline Position", TimelineEdge.Top, "Screen edge the replay timeline docks to: Top or Bottom. Drag the timeline to move it.");
            MarkerKey = config.Bind("Replay", "Marker Key", Key.F7, "Drop a numbered marker on the replay timeline while recording.");

            WebName = config.Bind("Web", "Name", string.Empty, "Name of the saved camera web to use, from the Webs folder.");
            WebDynamic = config.Bind("Web", "Dynamic", true, "On picks the node nearest the action by itself, off steps through nodes with the node keys.");
            WebNextNodeKey = config.Bind("Web", "Next Node Key", Key.RightArrow, "Move the web camera to the next node in manual selection.");
            WebPreviousNodeKey = config.Bind("Web", "Previous Node Key", Key.LeftArrow, "Move the web camera to the previous node in manual selection.");
            WebPlaceNodeKey = config.Bind("Web", "Place Node Key", Key.F2, "Add a node where the camera is while editing the web.");
            WebRemoveNodeKey = config.Bind("Web", "Remove Node Key", Key.F3, "Remove the node nearest the camera while editing the web.");

            Wasd = config.Bind("Freecam", "Enabled", false, "Hold right mouse to fly your own player with WASD. Turned off in VR, while the camera is in Freecam mode and while a camera web is being edited.");
            MouseClick = config.Bind("Freecam", "Mouse Click", false, "Left click presses whatever is under the cursor with the right hand.");
            MovementSpeed = Range(config, "Freecam", "Movement Speed", 10f, 5f, 35f, "How fast your own player flies with WASD, in metres per second.");
            MouseSpeed = Range(config, "Freecam", "Mouse Sensitivity", 0.3f, 0.05f, 2f, "How far your view turns per unit of mouse movement while flying your own player.");
            FlyForwardKey = config.Bind("Freecam", "Forward Key", Key.W, "Fly forward while holding right mouse.");
            FlyBackKey = config.Bind("Freecam", "Back Key", Key.S, "Fly back while holding right mouse.");
            FlyLeftKey = config.Bind("Freecam", "Left Key", Key.A, "Fly left while holding right mouse.");
            FlyRightKey = config.Bind("Freecam", "Right Key", Key.D, "Fly right while holding right mouse.");
            FlyUpKey = config.Bind("Freecam", "Up Key", Key.Space, "Fly up while holding right mouse.");
            FlyDownKey = config.Bind("Freecam", "Down Key", Key.LeftShift, "Fly down while holding right mouse.");
            NoClipKey = config.Bind("Freecam", "No Clip Key", Key.E, "Hold while flying your own player to pass through walls.");

            FreecamMovementSpeed = Range(config, "Freecam Camera", "Movement Speed", 10f, 1f, 50f, "How fast the camera flies in Freecam mode and while editing a camera web, in metres per second.");
            FreecamRotationSensitivity = Range(config, "Freecam Camera", "Rotation Sensitivity", 0.3f, 0.05f, 2f, "How far the camera turns per unit of mouse movement in Freecam mode and while editing a camera web.");

            NameTags = config.Bind("Nametags", "Enabled", false, "Show each player's name above their head.");
            NameTagPlayerColor = config.Bind("Nametags", "Player Color", false, "Colour each name with that player's colour instead of white.");
            NameTagFps = config.Bind("Nametags", "Player FPS", false, "Show each player's frame rate under their name.");
            NameTagPlatform = config.Bind("Nametags", "Platform Indicator", false, "Show whether each player is on Steam or Meta.");
            NameTagZetori = config.Bind("Nametags", "Zetori Users", false, "Mark players who are also running Zetori.");
            NameTagFont = BindFont(config, "Nametags", "Index into the fonts found in the game.");
            NameTagSize = Range(config, "Nametags", "Size", 1f, MinimumNameTagSize, MaximumNameTagSize, "Size multiplier on the nametags above players.");
            NameTagNameHeight = Range(config, "Nametags", "Name Height", 0.4f, 0f, 1.5f, "How far above each player's body the name sits.");
            NameTagNameSize = Range(config, "Nametags", "Name Text Size", 1f, 0.25f, 3f, "Size multiplier on the name text.");
            NameTagFpsOffset = Range(config, "Nametags", "FPS Offset", 0.15f, -0.5f, 0.5f, "How far above the name the frame rate sits; negative puts it below.");
            NameTagFpsSize = Range(config, "Nametags", "FPS Text Size", 1f, 0.25f, 3f, "Size multiplier on the frame rate text.");
            NameTagSwapLogos = config.Bind("Nametags", "Swap Logo Sides", false, "Put the platform logo right of the name and the Zetori logo left of it.");
            NameTagLogoGap = Range(config, "Nametags", "Logo Gap", 0.05f, 0f, 0.5f, "Space between the name and the logos beside it.");
            NameTagPlatformLogoSize = Range(config, "Nametags", "Platform Logo Size", 1f, 0.25f, 3f, "Size multiplier on the Steam or Meta logo.");
            NameTagZetoriLogoSize = Range(config, "Nametags", "Zetori Logo Size", 1f, 0.25f, 3f, "Size multiplier on the Zetori logo.");

            MiniMapEnabled = config.Bind("MiniMap", "Enabled", false, "Show a top-down map in a corner of the screen.");
            MiniMapDraggable = config.Bind("MiniMap", "Draggable", false, "Let the minimap be moved by dragging it with the mouse.");
            MiniMapSize = Range(config, "MiniMap", "Size", 520f, 100f, 520f, "Width and height at 1080p, scaled with the interface.");
            MiniMapHeight = Range(config, "MiniMap", "Camera Height", 8f, 1f, 50f, "How high above the spectated player the minimap looks down from, in metres. Higher shows more of the map.");
            MiniMapOffsetX = Range(config, "MiniMap", "Offset X", 10f, 0f, 8000f, "Distance from the side edge of its corner at 1080p.");
            MiniMapOffsetY = Range(config, "MiniMap", "Offset Y", 10f, 0f, 8000f, "Distance from the top or bottom edge of its corner at 1080p.");
            MiniMapPosition = config.Bind("MiniMap", "Position", HudPosition.TopRight, "Corner the minimap sits in: BottomLeft, BottomRight or TopRight. Only one overlay can use a corner.");

            DiscordPresence = config.Bind("Discord", "Rich Presence", true, "Show what you are doing on your Discord profile.");
            CheatAlerts = config.Bind("Cheat Alerts", "Enabled", false, "Show a notification when another player raises a cheat or mod signal. Headset only. Needs Notifications on.");
            CheatAlertGameReports = config.Bind("Cheat Alerts", "Game Reports", true, "Alert when the game's own cheat checks report a player.");
            CheatAlertModData = config.Bind("Cheat Alerts", "Mod Data", true, "Alert when a player's profile carries mod data. Not in modded lobbies.");
            CheatAlertQuestTweaks = config.Bind("Cheat Alerts", "Quest Tweaks", true, "Alert when a Quest player's headset settings were changed with developer tools such as ADB.");
            CheatAlertTagReach = config.Bind("Cheat Alerts", "Far Tags", true, "Alert when a player tags others from too far away.");
            CheatAlertNetworkSpam = config.Bind("Cheat Alerts", "Network Spam", true, "Alert when a player sends network messages many times faster than everyone else in the room, as lag, crash and sound spam cheats do.");
            CheatAlertMasterTheft = config.Bind("Cheat Alerts", "Took Master", true, "Alert when a player makes themselves master client, which the game never does.");
            CheatAlertPropertyTampering = config.Bind("Cheat Alerts", "Property Tampering", true, "Alert when a player who is not master client changes the room's or another player's properties.");
            CheatAlertLagTricks = config.Bind("Cheat Alerts", "Lag Tricks", true, "Alert when a player's updates stop and jump while everyone else's keep coming, run backwards in time or arrive far out of step with the room, as lag switches do.");
            CheatAlertLogRawStats = config.Bind("Cheat Alerts", "Log Raw Stats", false, "Write the raw headset numbers each player sends to BepInEx/LogOutput.log, including the bits the game ignores. Use it to test what an ADB change sends. Turn it off and on to log everyone again.");
            HideRoomCodes = config.Bind("Streamer", "Hide Room Codes", false, "Show Hidden instead of room codes in every panel, the in-game panel and its keyboard, so they never appear on stream or in a recording.");

            HudFont = BindFont(config, "HUD", "Index into the fonts found in the game, used by tips in your headset view. The in-game panel and the VR camera always use Micro5.");

            LeaderboardEnabled = config.Bind("Leaderboard", "Enabled", false, "Show the player leaderboard.");
            LeaderboardStyle = config.Bind("Leaderboard", "Style", HudStyle.Broadcast, "Look of the leaderboard: Classic rounded boxes, Broadcast fading bands with slanted accents, or Glass, one see-through panel like the app's bar.");
            LeaderboardFont = BindFont(config, "Leaderboard", "Index into the fonts found in the game, used by the leaderboard.");
            LeaderboardScale = Range(config, "Leaderboard", "Scale", 1f, 0.5f, 2f, "Size multiplier on top of automatic resolution scaling. The board is shrunk when needed to stay on screen.");
            LeaderboardPlatformIcons = config.Bind("Leaderboard", "Platform Icons", true, "Show each player's Steam or Meta icon.");
            LeaderboardFps = config.Bind("Leaderboard", "Show FPS", false, "Show each player's frame rate next to their name.");
            LeaderboardOffsetX = Range(config, "Leaderboard", "Offset X", 0f, -800f, 800f, "Shift left (negative) or right (positive), in 1080p pixels.");
            LeaderboardOffsetY = Range(config, "Leaderboard", "Offset Y", 0f, -500f, 500f, "Move down (negative) or up (positive), in 1080p pixels.");
            LeaderboardPosition = config.Bind("Leaderboard", "Position", HudPosition.BottomLeft, "Corner the leaderboard sits in: BottomLeft, BottomRight or TopRight. Only one overlay can use a corner.");

            ClosestLavaEnabled = config.Bind("ClosestLava", "Enabled", false, "Show the bottom-center distance to the nearest tagged (lava) player from the spectated player.");
            ClosestLavaStyle = config.Bind("ClosestLava", "Style", HudStyle.Broadcast, "Look of the closest-lava readout: Classic rounded box, Broadcast fading band with a slanted accent, or Glass, a see-through bar like the app's.");
            ClosestLavaFont = BindFont(config, "ClosestLava", "Index into the fonts found in the game, used by the closest-lava readout.");
            ClosestLavaScale = Range(config, "ClosestLava", "Scale", 1f, 0.5f, 2f, "Size multiplier on top of automatic resolution scaling.");
            ClosestLavaOffsetX = Range(config, "ClosestLava", "Offset X", 0f, -800f, 800f, "Shift left (negative) or right (positive), in 1080p pixels.");
            ClosestLavaOffsetY = Range(config, "ClosestLava", "Offset Y", 0f, -500f, 500f, "Move down (negative) or up (positive), in 1080p pixels.");

            ScoreboardEnabled = config.Bind("Scoreboard", "Enabled", false, "Show the two-team scoreboard with a timer.");
            ScoreboardStyle = config.Bind("Scoreboard", "Style", HudStyle.Broadcast, "Look of the scoreboard: Classic rounded boxes, Broadcast fading band with slanted accents, League solid blocks with a clock for each half, or Glass, one see-through bar like the app's.");
            ScoreboardLeagueColors = config.Bind("Scoreboard", "League Colors", LeagueColors.Sky, "Colour set of the League scoreboard.");
            ScoreboardFont = BindFont(config, "Scoreboard", "Index into the fonts found in the game, used by the scoreboard.");
            ScoreboardScale = Range(config, "Scoreboard", "Scale", 1f, 0.5f, 2f, "Size multiplier on top of automatic resolution scaling.");
            ScoreboardOffsetX = Range(config, "Scoreboard", "Offset X", 0f, -800f, 800f, "Shift left (negative) or right (positive), in 1080p pixels.");
            ScoreboardOffsetY = Range(config, "Scoreboard", "Offset Y", 0f, -500f, 500f, "Move down (negative) or up (positive), in 1080p pixels.");
            ScoreboardPosition = config.Bind("Scoreboard", "Position", HudPosition.TopCenter, "Where the scoreboard sits: TopCenter, BottomLeft, BottomRight or TopRight. Only one overlay can use a corner.");
            ScoreboardTeamAName = config.Bind("Scoreboard", "Team A Name", "TEAM A", "Left team name.");
            ScoreboardTeamBName = config.Bind("Scoreboard", "Team B Name", "TEAM B", "Right team name.");
            ScoreboardTeamAScore = config.Bind("Scoreboard", "Team A Score", 0, new ConfigDescription("Left team score.", new AcceptableValueRange<int>(0, 999)));
            ScoreboardTeamBScore = config.Bind("Scoreboard", "Team B Score", 0, new ConfigDescription("Right team score.", new AcceptableValueRange<int>(0, 999)));
            ScoreboardStartKey = config.Bind("Scoreboard", "Start Key", Key.B, "Start the match timer.");
            ScoreboardPauseKey = config.Bind("Scoreboard", "Pause Key", Key.N, "Pause the match timer.");
            ScoreboardResetKey = config.Bind("Scoreboard", "Reset Key", Key.M, "Reset the match timer to the pre-roll.");
            ScoreboardHalfKey = config.Bind("Scoreboard", "Switch Half Key", Key.G, "Pause the timer and switch it to the other half of the round, when the teams swap who runs.");
            ScoreboardTeamAUpKey = config.Bind("Scoreboard", "Team A Score Up Key", Key.H, "Add a point to team A.");
            ScoreboardTeamADownKey = config.Bind("Scoreboard", "Team A Score Down Key", Key.J, "Remove a point from team A.");
            ScoreboardTeamBUpKey = config.Bind("Scoreboard", "Team B Score Up Key", Key.K, "Add a point to team B.");
            ScoreboardTeamBDownKey = config.Bind("Scoreboard", "Team B Score Down Key", Key.L, "Remove a point from team B.");

            KillFeedEnabled = config.Bind("KillFeed", "Enabled", false, "Show the feed of players as they get tagged.");
            KillFeedStyle = config.Bind("KillFeed", "Style", HudStyle.Broadcast, "Look of the kill feed: Classic rounded boxes, Broadcast fading bands with slanted accents, or Glass, see-through bars like the app's.");
            KillFeedFont = BindFont(config, "KillFeed", "Index into the fonts found in the game, used by the kill feed.");
            KillFeedScale = Range(config, "KillFeed", "Scale", 1f, 0.5f, 2f, "Size multiplier on top of automatic resolution scaling.");
            KillFeedOffsetX = Range(config, "KillFeed", "Offset X", 0f, -800f, 800f, "Shift left (negative) or right (positive), in 1080p pixels.");
            KillFeedOffsetY = Range(config, "KillFeed", "Offset Y", 0f, -500f, 500f, "Move down (negative) or up (positive), in 1080p pixels.");
            KillFeedPosition = config.Bind("KillFeed", "Position", HudPosition.TopRight, "Corner the kill feed sits in: BottomLeft, BottomRight or TopRight. Only one overlay can use a corner.");

            TagManagerEnabled = config.Bind("Tag Manager", "Enabled", false, "Take full control of the tag game in a private room you are master of.");
            TagManagerRefereeOnly = config.Bind("Tag Manager", "Only Me Tagged", false, "Keep yourself as the only tagged player. Nobody else can be tagged until this is off.");
            TagManagerPlayerTags = config.Bind("Tag Manager", "Player Tags", false, "Let players tag each other normally. Off means only this panel changes who is tagged.");
            TagManagerLocalFirst = config.Bind("Tag Manager", "Me First Each Round", false, "With Take Control on, keep the normal game's rounds running but have it pick you instead of a random player whenever it starts a round or needs a new tagged player. Only Me Tagged and Player Tags are off while this is on.");
            TagManagerLocalAndRandom = config.Bind("Tag Manager", "Also Tag A Random", false, "With Me First Each Round on, also tag one random player when each infection round begins, so a round starts with you and a random player both tagged.");

            AutoRefTimecap = Range(config, "AutoRef", "Timecap", 180f, 30f, 600f, "Longest a half can run, in seconds. A half that reaches it ends there.");
            AutoRefHeadStart = Range(config, "AutoRef", "Head Start", 10f, 0f, 30f, "Seconds between Runners Run and Taggers Tag.");
            AutoRefGrace = Range(config, "AutoRef", "Grace Period", 300f, 0f, 900f, "How long a player who left has to rejoin before their team plays short-handed, set in minutes.");
            AutoRefFirstTo = config.Bind("AutoRef", "First To", 3, new ConfigDescription("Round wins needed to win the match. The first team to reach it wins.", new AcceptableValueRange<int>(1, 10)));
            AutoRefWarningsEnabled = config.Bind("AutoRef", "Warnings Enabled", true, "Count warnings and give penalties. Off still calls out flags and false starts set to Warn, but nobody gets a warning.");
            AutoRefWarnings = config.Bind("AutoRef", "Warnings", 2, new ConfigDescription("Warnings allowed before the penalty. The next warning after this many gets the penalty.", new AcceptableValueRange<int>(0, 10)));
            AutoRefTieWindow = Range(config, "AutoRef", "Tie Window", 2f, 0f, 10f, "Half times this close, in seconds, replay the round instead of awarding it.");
            AutoRefTeamAName = config.Bind("AutoRef", "Team A Name", string.Empty, "Name AutoRef calls the first team by. Empty uses its colour.");
            AutoRefTeamBName = config.Bind("AutoRef", "Team B Name", string.Empty, "Name AutoRef calls the second team by. Empty uses its colour.");
            AutoRefColorTolerance = Range(config, "AutoRef", "Color Tolerance", 0.15f, 0.02f, 0.5f, "How close two players' colours must be to count as the same team.");
            AutoRefShowBounds = config.Bind("AutoRef", "Show Bounds", false, "Draw the Forest zones as boxes: the table in red, how far from it a tagger may be with a hand still in the red box in yellow and the Concrete in green. Only you see them.");
            AutoRefVoice = config.Bind("AutoRef", "Voice", string.Empty, "Which installed Windows voice AutoRef speaks with. Default picks an English male voice.");
            AutoRefVoiceRate = config.Bind("AutoRef", "Voice Rate", 0, new ConfigDescription("How fast AutoRef speaks.", new AcceptableValueRange<int>(-5, 5)));
            AutoRefVoicePitch = Range(config, "AutoRef", "Voice Pitch", 1f, SpeechScript.MinimumPitch, SpeechScript.MaximumPitch, "How high AutoRef's voice is, where 1 is the voice's normal pitch.");
            AutoRefVoiceEffect = config.Bind("AutoRef", "Voice Effect", VoiceEffect.None, "Make AutoRef sound like it is speaking through a megaphone or a radio.");
            AutoRefVolume = Range(config, "AutoRef", "Volume", 1f, 0f, 1f, "How loud AutoRef's voice is.");
            AutoRefTeamSource = config.Bind("AutoRef", "Team Source", TeamSource.Colour, "How AutoRef sorts players into teams. Colour groups matching colours, Conditions uses each team's conditions, Manual uses only the players you pick. A player you pick always overrides.");
            AutoRefEvenTeams = config.Bind("AutoRef", "Even Teams", true, "Wait for both teams to have the same number of players before starting.");
            AutoRefCoinToss = config.Bind("AutoRef", "Coin Toss", false, "Pick at random which team runs first once the teams are set.");
            AutoRefTeamAPlayers = config.Bind("AutoRef", "Team A Players", 0, new ConfigDescription("Players the first team plays with. AutoRef only picks teams once the room has enough players for both teams, not counting you or players sitting out. 0 allows any number.", new AcceptableValueRange<int>(0, 10)));
            AutoRefTeamBPlayers = config.Bind("AutoRef", "Team B Players", 0, new ConfigDescription("Players the second team plays with. AutoRef only picks teams once the room has enough players for both teams, not counting you or players sitting out. 0 allows any number.", new AcceptableValueRange<int>(0, 10)));
            AutoRefTeamAConditions = config.Bind("AutoRef", "Team A Conditions", string.Empty, "Conditions that put a player on the first team when Team Source is Conditions. A player who matches any of them joins.");
            AutoRefTeamBConditions = config.Bind("AutoRef", "Team B Conditions", string.Empty, "Conditions that put a player on the second team when Team Source is Conditions. A player who matches any of them joins.");
            AutoRefWarningScope = config.Bind("AutoRef", "Warning Scope", WarningScope.Team, "Count warnings for the whole team, or for each player on their own.");
            AutoRefWarningPenalty = config.Bind("AutoRef", "Warning Penalty", WarningPenalty.Forfeit, "What a warning past the limit costs. Forfeit ends the match, Penalty Round gives the other team a round, Time Penalty takes Penalty Seconds off the team's run time for the round, Sit Out takes the warned player out for the rest of the match, Sit Out Half takes them out until the half ends, None only announces it. Every warning past the limit is penalised again.");
            AutoRefWarningsResetEachRound = config.Bind("AutoRef", "Warnings Reset Each Round", false, "Start every round with no warnings. Off counts warnings across the whole match.");
            AutoRefFalseStarts = config.Bind("AutoRef", "False Starts", FlagAction.Warn, "What AutoRef does when a tagger leaves the table during the head start. Off ignores it, Note calls it out, Warn gives a warning, Time Penalty takes Penalty Seconds off the tagger's team's run time, Replay Half restarts the half and Sit Out Half takes the tagger out until the half ends.");
            AutoRefPenaltySeconds = Range(config, "AutoRef", "Penalty Seconds", 10f, 1f, 60f, "Seconds a Time Penalty takes off the offending team's run time for the round.");
            AutoRefFalseStartLeeway = Range(config, "AutoRef", "False Start Leeway", 2f, 2f, 10f, "How many seconds before Taggers Tag a tagger may leave the table without it being a false start.");
            AutoRefFlagRules = config.Bind("AutoRef", "Flag Rules", RuleCodec.Encode(new[] { FlagRule.FarTag }), "Rules that flag players. Each checks one player property and calls it out (Note), gives a warning (Warn), costs their team time (Time Penalty), replays the half (Replay Half), refuses that player's tags (Block Tag), keeps the player tagged and frozen (Block Player), takes them out for the half (Sit Out Half) or the rest of the match (Sit Out), or forfeits the match for their team (Forfeit). Tag distance is measured body to body in game units, like the game's own check. A rule can combine several consequences, such as Warn and Block Tag.");

            SpeechVoice = config.Bind("Voice", "Voice", string.Empty, "Which installed Windows voice speaks your typed text. Default picks an English male voice.");
            SpeechRate = config.Bind("Voice", "Voice Rate", 0, new ConfigDescription("How fast your typed text is spoken.", new AcceptableValueRange<int>(-5, 5)));
            SpeechPitch = Range(config, "Voice", "Voice Pitch", 1f, SpeechScript.MinimumPitch, SpeechScript.MaximumPitch, "How high the voice is, where 1 is the voice's normal pitch.");
            SpeechEffect = config.Bind("Voice", "Voice Effect", VoiceEffect.None, "Make the voice sound like it is speaking through a megaphone or a radio.");
            SpeechVolume = Range(config, "Voice", "Volume", 1f, 0f, 1f, "How loud the spoken text is.");
            SpeechHearMyself = config.Bind("Voice", "Hear Myself", true, "Also play the spoken text on this computer so you hear what you send.");
            SpeechLoop = config.Bind("Voice", "Loop", false, "Repeat the spoken text until you press Stop or turn this off.");
            SoundboardVolume = Range(config, "Soundboard", "Volume", 0.5f, 0f, 1f, "How loud the sounds are.");
            SoundboardHearMyself = config.Bind("Soundboard", "Hear Myself", true, "Also play each sound on this computer so you hear what you send.");
            SoundboardLoop = config.Bind("Soundboard", "Loop", false, "Repeat the sound until you press Stop or turn this off.");

            PlayerName = config.Bind("Player", "Name", "ZETORI", "Up to 12 letters or digits.");
            PlayerRed = Range(config, "Player", "Red", 0f, 0f, 1f, "Red part of your player colour. Apply Color sends it to the game.");
            PlayerGreen = Range(config, "Player", "Green", 0f, 0f, 1f, "Green part of your player colour. Apply Color sends it to the game.");
            PlayerBlue = Range(config, "Player", "Blue", 0f, 0f, 1f, "Blue part of your player colour. Apply Color sends it to the game.");

            DisableVSync = config.Bind("Game", "Disable VSync", true, "Turn off VSync so the spectator view runs at the highest frame rate.");
            UncapFps = config.Bind("Game", "Uncap FPS", false, "Remove the game's frame rate cap so the spectator view renders as fast as possible.");
            DisableAfkKick = config.Bind("Game", "Disable AFK Kick", true, "Stop the game from kicking you for being idle while spectating.");
            StickTime = config.Bind("Time", "Stick Time", false, "Hold the time of day and the rain where they are. When off, the game moves the time and changes the weather by itself.");

            Theme = config.Bind("Interface", "Theme Name", UI.ColorSpace.StyleName, "Name of a theme from the Interface panel's list.");
            UiScale = Range(config, "Interface", "UI Scale", MinimumUiScale, MinimumUiScale, MaximumUiScale, "Multiplier on top of automatic resolution scaling.");
            SnapPanels = config.Bind("Interface", "Snap Panels", true, "Stack panels into columns from the top or bottom of the screen. When off, panels stay where they are dropped.");
            InteractionSoundsEnabled = config.Bind("Interface", "Interaction Sounds", true, "Play sounds for desktop and VR controls. Turning this off keeps your volume and haptics settings.");
            InteractionVolume = Range(config, "Interface", "Interaction Volume", 0.25f, 0f, 1f, "Volume of local desktop and VR control sounds. Set to zero to mute them without changing haptics.");
            ShowTips = config.Bind("Interface", "Show Tips", true, "Show a line at the top of each in-game panel page saying what it does, remind you in the headset, up to three times each launch, how to open the in-game panel until you have opened it, and offer the Getting Started tour on the desktop.");
            HoverHelp = config.Bind("Interface", "Hover Help", true, "Explain a setting when the mouse rests on it, and in the in-game panel's bottom bar when a finger hovers over it.");
            FeatureHints = config.Bind("Interface", "Feature Hints", true, "Point out features you haven't tried yet: a dot on panels you have never opened, and a short tip when something would help.");
            MenuKey = config.Bind("Interface", "Menu Key", Key.Escape, "Key that shows and hides the panels.");
            SearchKey = config.Bind("Interface", "Search Key", Key.Slash, "Open the search box to find any panel or setting.");
            UndoKey = config.Bind("Interface", "Undo Key", Key.Z, "Hold Ctrl and press this to undo the last setting change.");
            VrPreviewKey = config.Bind("Interface", "VR Preview Key", Key.F8, "Try the headset menus on desktop: look through your gorilla's eyes and use the mouse as your hand.");
            VrPreviewPanelKey = config.Bind("Interface", "VR Preview Tablet Key", Key.F9, "Open or close the VR tablet on desktop, over the current camera. The mouse presses, drags and scrolls it.");
            VrPreviewCameraKey = config.Bind("Interface", "VR Preview Camera Key", Key.F10, "Bring out or put away the VR camera tablet on desktop. Turns VR Preview on.");
            EditHudKey = config.Bind("Interface", "Edit HUD Key", Key.F6, "Start or finish moving and resizing the on-screen overlays with the mouse.");
            HideBroadcastHudKey = config.Bind("Interface", "Hide Broadcast HUD Key", Key.None, "Hide or show the leaderboard, scoreboard, closest lava, kill feed and minimap without changing their settings. Unbound by default.");
            PanelOpacity = Range(config, "Interface", "Panel Opacity", DesktopStyles.ThemeOf(DesktopStyles.Default).Opacity, 0.2f, 1f, "How solid the panel backgrounds are. Lower lets more of the game show through.");
            CompactPanels = config.Bind("Interface", "Compact Panels", false, "Shorter rows and smaller text, so more fits on the screen.");
            Toasts = config.Bind("Interface", "Toasts", true, "Short messages in a corner of the game window when something happens, such as joining a room or saving a clip. While a headset is in use they also show in your headset view and on the camera tablet's screen.");
            ToastPosition = config.Bind("Toasts", "Position", ToastCorner.BottomRight, "Corner of the game window the notifications stack in.");
            ToastScale = Range(config, "Toasts", "Size", 1f, 0.75f, 2f, "Size multiplier of the notifications on the game window.");
            ToastHeadsetScale = Range(config, "Toasts", "Headset Size", 1.6f, 0.75f, 3f, "Size multiplier of the notifications in your headset view.");
            ToastHeadsetX = Range(config, "Toasts", "Headset X", 0f, -40f, 40f, "Where notifications sit left (negative) or right (positive) of the centre of your headset view, in centimetres at 80 cm away.");
            ToastHeadsetY = Range(config, "Toasts", "Headset Y", 0f, -40f, 40f, "Where notifications sit below (negative) or above (positive) the centre of your headset view, in centimetres at 80 cm away.");
            ToastScreenMatchesHeadset = config.Bind("Toasts", "Screen Matches Headset", false, "With the VR camera on its First shot, the game window shows notifications where you see them in your headset instead of in its corner.");
            ToastSeconds = Range(config, "Toasts", "Duration", 2.6f, 1f, 10f, "How many seconds a notification stays. Resting the mouse on one holds it, clicking one dismisses it.");
            ToastLimit = config.Bind("Toasts", "Max Shown", 4, new ConfigDescription("How many notifications can be on screen at once. The oldest leaves first.", new AcceptableValueRange<int>(1, 8)));
            ToastRoom = config.Bind("Toasts", "Room", true, "When you join or leave a room, or become its host.");
            ToastPlayers = config.Bind("Toasts", "Players", true, "When another player joins or leaves your room.");
            ToastRecording = config.Bind("Toasts", "Recording", true, "When recording starts or stops, a marker or camera spot is added, or a clip or replay is saved.");
            ToastReplays = config.Bind("Toasts", "Replays", true, "When a replay loads, fails to load or is closed.");
            ToastPresets = config.Bind("Toasts", "Presets And Undo", true, "When a preset is saved, loaded or deleted, or a setting change is undone.");
            AutoHidePanels = config.Bind("Interface", "Auto Hide", false, "Fade the panels out when the mouse has not moved for a while, and back in as soon as it moves.");
            AutoHideSeconds = Range(config, "Interface", "Auto Hide Delay", 4f, 1f, 30f, "Seconds without mouse movement before the panels fade out.");
            CustomThemeRed = Range(config, "Interface", "Custom Red", 1f, 0f, 1f, "Red part of the Custom theme colour.");
            CustomThemeGreen = Range(config, "Interface", "Custom Green", 0f, 0f, 1f, "Green part of the Custom theme colour.");
            CustomThemeBlue = Range(config, "Interface", "Custom Blue", 0f, 0f, 1f, "Blue part of the Custom theme colour.");
            SavedCustomColors = config.Bind("Interface", "Saved Colors", "", "Custom theme colours saved from the Interface panel, as hex codes separated by commas.");
            PanelGradient = config.Bind("Interface", "Panel Gradient", false, "Colour the panel borders with a gradient of up to 10 colours instead of the single theme colour.");
            PanelGradientColors = config.Bind("Interface", "Gradient Colors", "FF0000,7B03FC", "The panel gradient's colours from start to end, as hex codes separated by commas.");
            PanelGradientDirection = config.Bind("Interface", "Gradient Direction", GradientDirection.Horizontal, "Which way the panel gradient runs across each panel.");
            PanelGradientAnimated = config.Bind("Interface", "Animate Gradient", false, "Move the panel gradient across each panel along its direction.");
            SavedGradients = config.Bind("Interface", "Saved Gradients", "", "Gradients saved from the Interface panel, separated by semicolons; each is its hex colours separated by commas.");
            AutoSave = config.Bind("Interface", "Autosave", true, "Save setting changes automatically. When off, use Save Settings or save a preset.");

            InGamePanelSize = Range(config, "In-Game Panel", "Size", 1f, MinimumInGamePanelSize, MaximumInGamePanelSize, "Size multiplier on the in-game panel opened by double pressing left primary in VR.");
            InGamePanelHaptics = config.Bind("In-Game Panel", "Haptics", true, "Feel taps on the panel and camera tablet, with a stronger pulse when you start recording or save a spot.");
            InGameHoldTime = Range(config, "In-Game Panel", "Hold Time", 0.6f, MinimumHoldTime, MaximumHoldTime, "How long to touch a panel button for its alternate action. Increase this if holds trigger by accident.");
            const string shortcutTip = "Pin a page or overlay switch to Home. Context suggests Replay, Players or Host as you use them. Off hides this slot.";
            InGameShortcut1 = config.Bind("In-Game Panel", "Shortcut 1", HomeShortcut.Players, shortcutTip);
            InGameShortcut2 = config.Bind("In-Game Panel", "Shortcut 2", HomeShortcut.Camera, shortcutTip);
            InGameShortcut3 = config.Bind("In-Game Panel", "Shortcut 3", HomeShortcut.Zfx, shortcutTip);
            InGamePanelOnStream = config.Bind("In-Game Panel", "Show On Stream", false, "Let the Spectator, Freecam and Web views see the in-game panel. The VR camera view always shows it.");
            InGamePreviewPanel = config.Bind("In-Game Panel", "Preview Panel", true, "A side panel on the left that follows the page you are on: a mirror for your wardrobe, players, looks, skies, effects or who is in the room.");
            InGameYouPanel = config.Bind("In-Game Panel", "You Panel", true, "A side panel on the right with your gorilla, saved outfits, mic mode and colour, on every page.");

            Style = new DesktopStyleSettings(config);
            Windows = new DesktopWindowSettings(config);
            App = new AppSettings(config);
            WindowState = config.Bind("Layout", "Window State", string.Empty, "Saved tabs, sizes, pins and closed panels. Empty uses the default windows.");

            IgnoredUpdate = config.Bind("Updates", "Ignored Version", string.Empty, "Release the update popup no longer offers.");

            SeedOverlayFonts(stored);
            if (Zfx.Upgrade(stored, Sky.Scene) is { Sky: not null } former) Sky.Move(ZfxPresets.Find(former.Name)?.Sky);
            Style.Upgrade(stored);
            App.LeaveFirstLook();
            BindPanelPositions(config);
            SettingsHistory.Track(config);

            HashSet<(string Section, string Key)> boundKeys = BoundKeys(config);
            storedKeys = new HashSet<(string Section, string Key)>(boundKeys.Except(Look.Keys));
            presetKeys = new HashSet<(string Section, string Key)>(storedKeys.Where(key => !MachineSettings.Holds(key.Section)));
            try { ConfigCleanup.RemoveUnusedSettings(boundKeys); }
            catch (Exception e) { Log.Exception(e, "Removing unused settings failed"); }

            ForceSave();

            config.SettingChanged += (_, _) =>
            {
                dirty = true;
                lastChange = Time.unscaledTime;
            };
        }

        private static ConfigEntry<float> Range(ConfigFile config, string section, string key, float value, float min, float max, string description = "") =>
            config.Bind(section, key, value, new ConfigDescription(description, new AcceptableValueRange<float>(min, max)));

        private static ConfigEntry<int> BindFont(ConfigFile config, string section, string description)
        {
            ConfigEntry<int> index = config.Bind(section, "Font Index", 0, new ConfigDescription(description, new AcceptableValueRange<int>(0, 255)));
            ConfigEntry<string> name = config.Bind(section, "Font Name", string.Empty, "Name of the font chosen by Font Index, so the choice follows the font when the list of fonts changes.");
            FontChoices.Register(index, name);
            return index;
        }

        private static HashSet<(string Section, string Key)> StoredKeys(ConfigFile config) =>
            File.Exists(config.ConfigFilePath) ? ConfigFormat.StoredKeys(File.ReadAllText(config.ConfigFilePath)) : new HashSet<(string Section, string Key)>();

        private static void SeedOverlayFonts(HashSet<(string Section, string Key)> stored)
        {
            foreach (ConfigEntry<int> font in new[] { LeaderboardFont, ClosestLavaFont, ScoreboardFont, KillFeedFont })
                if (!stored.Contains((font.Definition.Section, font.Definition.Key))) FontChoices.Copy(HudFont, font);
        }

        private static void BindPanelPositions(ConfigFile config)
        {
            for (int i = 0; i < panelPositions.Length; i++)
                panelPositions[i] = config.Bind("Layout", $"{PanelCatalog.PositionKey((PanelId)i)} Position", string.Empty, "Saved x,y at 1080p. Empty uses the default layout.");
        }

        internal static ConfigEntry<string> PanelPosition(PanelId id) => panelPositions[(int)id];

        private static HashSet<(string Section, string Key)> BoundKeys(ConfigFile config)
        {
            var keys = new HashSet<(string Section, string Key)>();
            foreach (KeyValuePair<ConfigDefinition, ConfigEntryBase> entry in config) keys.Add((entry.Key.Section, entry.Key.Key));
            return keys;
        }

        internal static string ReadPreset(string path) => ConfigFormat.ReadPreset(path, presetKeys);

        internal static void Tick()
        {
            if (AutoSave.Value && dirty && Time.unscaledTime - lastChange >= SaveDelay) Save();
        }

        internal static void SaveOnExit()
        {
            if (AutoSave.Value) Save();
        }

        internal static void Save()
        {
            if (dirty) ForceSave();
        }

        internal static void ForceSave()
        {
            try { SaveSnapshot(); }
            catch (Exception e) { Log.ExceptionOnce("config-save", e, "Saving the config failed"); }
        }

        internal static string SaveSnapshot()
        {
            if (file == null) throw new InvalidOperationException("Settings are not bound.");
            dirty = true;
            lastChange = Time.unscaledTime;
            string snapshot = overriding == null ? ConfigFormat.Serialize(file) : ConfigFormat.Serialize(Entries, overriding.StoredValue);
            AtomicFile.WriteAllText(file.ConfigFilePath, snapshot);
            dirty = false;
            return snapshot;
        }

        internal static IEnumerable<ConfigEntryBase> Entries =>
            file == null ? Enumerable.Empty<ConfigEntryBase>() : file.Select(pair => pair.Value);

        internal static void Override(string values)
        {
            EndOverride();
            var pending = new SettingsOverride(Entries);
            overriding = pending;
            SettingsHistory.Silently(() => pending.Apply(values));
        }

        internal static void EndOverride()
        {
            if (overriding == null) return;
            SettingsHistory.Silently(overriding.Restore);
            overriding = null;
        }

        internal static string SavePresetSnapshot() => ConfigFormat.KeepKeys(SaveSnapshot(), presetKeys);

        internal static void ApplyLook(string text)
        {
            Look.Apply(text);
            Zfx.FillMissing(ConfigFormat.StoredKeys(text));
            StoreLook();
        }

        internal static string SaveLookSnapshot()
        {
            StoreLook();
            return Look.Serialize();
        }

        private static void StoreLook()
        {
            if (file == null) throw new InvalidOperationException("Settings are not bound.");
            string saved = File.Exists(file.ConfigFilePath) ? File.ReadAllText(file.ConfigFilePath) : string.Empty;
            AtomicFile.WriteAllText(file.ConfigFilePath, Look.AddTo(ConfigFormat.KeepKeys(saved, storedKeys)));
        }

        internal static void ApplyPreset(string path)
        {
            if (file == null) throw new InvalidOperationException("Settings are not bound.");
            string preset = Look.AddTo(ReadPreset(path));
            string previous = ConfigFormat.Serialize(file);
            string ignoredUpdate = IgnoredUpdate.Value;
            var machine = Entries.Where(entry => MachineSettings.Holds(entry.Definition.Section))
                .Select(entry => (Entry: entry, Value: entry.BoxedValue)).ToArray();
            AtomicFile.WriteAllText(file.ConfigFilePath, preset);
            try
            {
                Reload(file, preset);
                IgnoredUpdate.Value = ignoredUpdate;
                foreach (var kept in machine) kept.Entry.BoxedValue = kept.Value;
            }
            catch
            {
                AtomicFile.WriteAllText(file.ConfigFilePath, previous);
                Reload(file, previous);
                throw;
            }
        }

        private static void Reload(ConfigFile config, string text)
        {
            using (FontChoices.Suspend())
            {
                config.Reload();
                HashSet<(string Section, string Key)> stored = ConfigFormat.StoredKeys(text);
                ResetUnstored(config, stored);
                Style.Upgrade(stored);
            }
            FontChoices.Resolve();
        }

        internal static void RestoreDefaults()
        {
            if (file == null) return;
            foreach (KeyValuePair<ConfigDefinition, ConfigEntryBase> entry in file)
                if (SettingsHistory.Tracked(entry.Value)) entry.Value.BoxedValue = entry.Value.DefaultValue;
            Log.Info("Restored the default settings.");
        }

        private static void ResetUnstored(ConfigFile config, HashSet<(string Section, string Key)> stored)
        {
            foreach (KeyValuePair<ConfigDefinition, ConfigEntryBase> entry in config)
                if (!stored.Contains((entry.Key.Section, entry.Key.Key))) entry.Value.BoxedValue = entry.Value.DefaultValue;
        }

        internal static bool KeyPressed(ConfigEntry<Key> entry) => KeyPressed(entry.Value);

        internal static bool KeyPressed(Key key) => ActiveKey(key)?.wasPressedThisFrame == true;

        internal static bool KeyHeld(ConfigEntry<Key> entry) => KeyHeld(entry.Value);

        internal static bool KeyHeld(Key key) => ActiveKey(key)?.isPressed == true;

        private static KeyControl? ActiveKey(Key key)
        {
            Keyboard? keyboard = Keyboard.current;
            if (key == Key.None || keyboard == null || KeyBinds.Captures(key)) return null;
            try { return keyboard[key]; }
            catch (ArgumentOutOfRangeException) { return null; }
        }
    }
}
