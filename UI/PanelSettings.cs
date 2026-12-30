// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Base.Config;
using Zetori.GameCamera;
using Zetori.Obs;

namespace Zetori.UI
{
    internal static class PanelSettings
    {
        internal static ConfigEntryBase[] For(PanelId id) => id switch
        {
            PanelId.Camera => new ConfigEntryBase[]
            {
                CasterConfig.FieldOfView, CasterConfig.NearClipPlane, CasterConfig.BodyLerping, CasterConfig.HeadDistance,
                CasterConfig.OrbitSpeed, CasterConfig.OrbitFollows, CasterConfig.PositionSmoothing,
                CasterConfig.RotationSmoothing, CasterConfig.Transitions.Enabled, CasterConfig.Transitions.Style,
                CasterConfig.Transitions.Duration, CasterConfig.Transitions.PositionSmoothing,
                CasterConfig.Transitions.RotationSmoothing, CasterConfig.Transitions.ZoomSmoothing,
                CasterConfig.Transitions.AvoidWalls, CasterConfig.Transitions.WallDistance, CasterConfig.Transitions.ReturnTime
            },
            PanelId.CameraPath => new ConfigEntryBase[]
            {
                CasterConfig.CameraPaths.ShowTimeline, CasterConfig.CameraPaths.ShowPath, CasterConfig.CameraPaths.PathColor,
                CasterConfig.CameraPaths.SelectedColor, CasterConfig.CameraPaths.Opacity, CasterConfig.CameraPaths.Quality,
                CasterConfig.CameraPaths.Snapping
            },
            PanelId.Export => new ConfigEntryBase[]
            {
                CasterConfig.Export.Width, CasterConfig.Export.Height, CasterConfig.Export.Fps, CasterConfig.Export.Format,
                CasterConfig.Export.Quality, CasterConfig.Export.UseBitrate, CasterConfig.Export.Kbps, CasterConfig.Export.Encoder,
                CasterConfig.Export.Voices, CasterConfig.Export.Effects, CasterConfig.Export.UseMixer, CasterConfig.Export.Options,
                CasterConfig.Export.OverrideZfx, CasterConfig.Export.ZfxQuality, CasterConfig.Export.Supersampling, CasterConfig.Export.MotionBlur
            },
            PanelId.Obs => ObsEntries(),
            PanelId.App => CasterConfig.App.Look,
            PanelId.ReplayLibrary => new ConfigEntryBase[] { CasterConfig.Library.View, CasterConfig.Library.Sort, CasterConfig.Library.Descending },
            PanelId.Mixer => new ConfigEntryBase[]
            {
                CasterConfig.Ducking.Enabled, CasterConfig.Ducking.Preset, CasterConfig.Ducking.Threshold,
                CasterConfig.Ducking.Hysteresis, CasterConfig.Ducking.Reduction, CasterConfig.Ducking.Attack,
                CasterConfig.Ducking.Hold, CasterConfig.Ducking.Release, CasterConfig.Ducking.Soundboard,
                CasterConfig.Ducking.Replay, CasterConfig.Ducking.Device
            },
            PanelId.Framing => new ConfigEntryBase[]
            {
                CasterConfig.Framing.Enabled, CasterConfig.Framing.Aspect, CasterConfig.Framing.CustomWidth,
                CasterConfig.Framing.CustomHeight, CasterConfig.Framing.Mode, CasterConfig.Framing.Scale,
                CasterConfig.Framing.OffsetX, CasterConfig.Framing.OffsetY, CasterConfig.Framing.FollowSubject,
                CasterConfig.Framing.FollowDamping, CasterConfig.Framing.Thirds, CasterConfig.Framing.Centre,
                CasterConfig.Framing.SafeZone, CasterConfig.Framing.SafeTop, CasterConfig.Framing.SafeBottom,
                CasterConfig.Framing.SafeLeft, CasterConfig.Framing.SafeRight, CasterConfig.Framing.GuideColor,
                CasterConfig.Framing.GuideOpacity, CasterConfig.Framing.Darkening, CasterConfig.Letterbox.Enabled,
                CasterConfig.Letterbox.Shape, CasterConfig.Letterbox.CustomRatio, CasterConfig.Letterbox.Thickness,
                CasterConfig.Letterbox.Color, CasterConfig.Letterbox.Opacity, CasterConfig.Letterbox.Duration,
                CasterConfig.Letterbox.Easing
            },
            PanelId.FreecamCamera => new ConfigEntryBase[] { CasterConfig.FreecamMovementSpeed, CasterConfig.FreecamRotationSensitivity },
            PanelId.Web => new ConfigEntryBase[] { CasterConfig.WebDynamic },
            PanelId.Wasd => new ConfigEntryBase[] { CasterConfig.Wasd, CasterConfig.MouseClick, CasterConfig.MovementSpeed, CasterConfig.MouseSpeed },
            PanelId.Nametag => new ConfigEntryBase[]
            {
                CasterConfig.NameTags, CasterConfig.NameTagSize, CasterConfig.NameTagPlayerColor, CasterConfig.NameTagFps,
                CasterConfig.NameTagPlatform, CasterConfig.NameTagZetori, CasterConfig.NameTagFont, CasterConfig.NameTagNameHeight,
                CasterConfig.NameTagNameSize, CasterConfig.NameTagFpsOffset, CasterConfig.NameTagFpsSize, CasterConfig.NameTagSwapLogos,
                CasterConfig.NameTagLogoGap, CasterConfig.NameTagPlatformLogoSize, CasterConfig.NameTagZetoriLogoSize
            },
            PanelId.Leaderboard => new ConfigEntryBase[]
            {
                CasterConfig.LeaderboardEnabled, CasterConfig.LeaderboardStyle, CasterConfig.LeaderboardFont, CasterConfig.LeaderboardPlatformIcons, CasterConfig.LeaderboardFps, CasterConfig.LeaderboardPosition,
                CasterConfig.LeaderboardScale, CasterConfig.LeaderboardOffsetX, CasterConfig.LeaderboardOffsetY
            },
            PanelId.Scoreboard => new ConfigEntryBase[]
            {
                CasterConfig.ScoreboardEnabled, CasterConfig.ScoreboardStyle, CasterConfig.ScoreboardLeagueColors, CasterConfig.ScoreboardFont, CasterConfig.ScoreboardPosition, CasterConfig.ScoreboardScale, CasterConfig.ScoreboardOffsetX,
                CasterConfig.ScoreboardOffsetY, CasterConfig.ScoreboardTeamAName, CasterConfig.ScoreboardTeamBName,
                CasterConfig.ScoreboardTeamAScore, CasterConfig.ScoreboardTeamBScore
            },
            PanelId.KillFeed => new ConfigEntryBase[]
            {
                CasterConfig.KillFeedEnabled, CasterConfig.KillFeedStyle, CasterConfig.KillFeedFont, CasterConfig.KillFeedPosition, CasterConfig.KillFeedScale, CasterConfig.KillFeedOffsetX, CasterConfig.KillFeedOffsetY
            },
            PanelId.ClosestLava => new ConfigEntryBase[]
            {
                CasterConfig.ClosestLavaEnabled, CasterConfig.ClosestLavaStyle, CasterConfig.ClosestLavaFont, CasterConfig.ClosestLavaScale, CasterConfig.ClosestLavaOffsetX, CasterConfig.ClosestLavaOffsetY
            },
            PanelId.MiniMap => new ConfigEntryBase[]
            {
                CasterConfig.MiniMapEnabled, CasterConfig.MiniMapDraggable, CasterConfig.MiniMapPosition, CasterConfig.MiniMapSize,
                CasterConfig.MiniMapHeight, CasterConfig.MiniMapOffsetX, CasterConfig.MiniMapOffsetY
            },
            PanelId.CheatAlerts => new ConfigEntryBase[]
            {
                CasterConfig.CheatAlerts, CasterConfig.CheatAlertGameReports, CasterConfig.CheatAlertModData,
                CasterConfig.CheatAlertQuestTweaks, CasterConfig.CheatAlertTagReach, CasterConfig.CheatAlertNetworkSpam, CasterConfig.CheatAlertMasterTheft,
                CasterConfig.CheatAlertPropertyTampering, CasterConfig.CheatAlertLagTricks, CasterConfig.CheatAlertLogRawStats
            },
            PanelId.TagManager => new ConfigEntryBase[]
            {
                CasterConfig.TagManagerEnabled, CasterConfig.TagManagerLocalFirst, CasterConfig.TagManagerLocalAndRandom,
                CasterConfig.TagManagerRefereeOnly, CasterConfig.TagManagerPlayerTags
            },
            PanelId.AutoRefTeams => new ConfigEntryBase[]
            {
                CasterConfig.AutoRefTeamSource, CasterConfig.AutoRefEvenTeams, CasterConfig.AutoRefTeamAPlayers, CasterConfig.AutoRefTeamBPlayers, CasterConfig.AutoRefColorTolerance, CasterConfig.AutoRefTeamAConditions,
                CasterConfig.AutoRefTeamBConditions, CasterConfig.AutoRefTeamAName, CasterConfig.AutoRefTeamBName, CasterConfig.AutoRefCoinToss
            },
            PanelId.AutoRefRules => new ConfigEntryBase[]
            {
                CasterConfig.AutoRefTimecap, CasterConfig.AutoRefHeadStart, CasterConfig.AutoRefGrace, CasterConfig.AutoRefFirstTo, CasterConfig.AutoRefTieWindow,
                CasterConfig.AutoRefShowBounds, CasterConfig.AutoRefVoice, CasterConfig.AutoRefVoiceRate, CasterConfig.AutoRefVoicePitch, CasterConfig.AutoRefVoiceEffect,
                CasterConfig.AutoRefVolume
            },
            PanelId.AutoRefFlags => new ConfigEntryBase[]
            {
                CasterConfig.AutoRefWarningsEnabled, CasterConfig.AutoRefWarnings, CasterConfig.AutoRefWarningScope, CasterConfig.AutoRefWarningPenalty,
                CasterConfig.AutoRefWarningsResetEachRound, CasterConfig.AutoRefFalseStarts, CasterConfig.AutoRefFalseStartLeeway, CasterConfig.AutoRefPenaltySeconds, CasterConfig.AutoRefFlagRules
            },
            PanelId.Time => new ConfigEntryBase[] { CasterConfig.StickTime },
            PanelId.Player => new ConfigEntryBase[]
            {
                CasterConfig.PlayerName, CasterConfig.PlayerRed, CasterConfig.PlayerGreen, CasterConfig.PlayerBlue, CasterConfig.Microphone
            },
            PanelId.PlayerSettings => new ConfigEntryBase[]
            {
                CasterConfig.AudioListener, CasterConfig.RegisterNewRigs, CasterConfig.DiscordPresence, CasterConfig.HideRoomCodes,
                CasterConfig.DisableVSync, CasterConfig.UncapFps, CasterConfig.DisableAfkKick
            },
            PanelId.Theme => new ConfigEntryBase[]
            {
                CasterConfig.UiScale, CasterConfig.SnapPanels, CasterConfig.InteractionSoundsEnabled, CasterConfig.InteractionVolume,
                CasterConfig.HoverHelp, CasterConfig.FeatureHints, CasterConfig.CompactPanels, CasterConfig.PanelOpacity,
                CasterConfig.AutoHidePanels, CasterConfig.AutoHideSeconds,
                CasterConfig.Theme, CasterConfig.CustomThemeRed, CasterConfig.CustomThemeGreen, CasterConfig.CustomThemeBlue,
                CasterConfig.PanelGradient, CasterConfig.PanelGradientColors, CasterConfig.PanelGradientDirection, CasterConfig.PanelGradientAnimated
            }.Concat(CasterConfig.Style.All).Concat(CasterConfig.Windows.All).ToArray(),
            PanelId.Notifications => new ConfigEntryBase[]
            {
                CasterConfig.Toasts, CasterConfig.ToastPosition, CasterConfig.ToastScale, CasterConfig.ToastHeadsetScale, CasterConfig.ToastHeadsetY, CasterConfig.ToastHeadsetX, CasterConfig.ToastScreenMatchesHeadset, CasterConfig.ToastSeconds, CasterConfig.ToastLimit, CasterConfig.ToastRoom,
                CasterConfig.ToastPlayers, CasterConfig.ToastRecording, CasterConfig.ToastReplays, CasterConfig.ToastPresets
            },
            PanelId.Zfx => CasterConfig.Zfx.All,
            PanelId.ZfxEffects => CasterConfig.Effects.All,
            PanelId.Sky => CasterConfig.Sky.All,
            PanelId.Presets => new ConfigEntryBase[] { CasterConfig.AutoSave },
            PanelId.Voice => new ConfigEntryBase[]
            {
                CasterConfig.SpeechVoice, CasterConfig.SpeechRate, CasterConfig.SpeechPitch, CasterConfig.SpeechEffect, CasterConfig.SpeechVolume,
                CasterConfig.SpeechHearMyself, CasterConfig.SpeechLoop
            },
            PanelId.Soundboard => new ConfigEntryBase[] { CasterConfig.SoundboardVolume, CasterConfig.SoundboardHearMyself, CasterConfig.SoundboardLoop },
            _ => Array.Empty<ConfigEntryBase>()
        };

        private static ConfigEntryBase[] ObsEntries()
        {
            var entries = new List<ConfigEntryBase>
            {
                CasterConfig.Obs.Enabled, CasterConfig.Obs.Host, CasterConfig.Obs.Port, CasterConfig.Obs.AutoReconnect, CasterConfig.Obs.Automation
            };
            for (int i = 0; i < ObsSettings.Triggers.Length; i++)
            {
                entries.Add(CasterConfig.Obs.Action(i));
                entries.Add(CasterConfig.Obs.Scene(i));
            }
            foreach (CameraMode mode in (CameraMode[])Enum.GetValues(typeof(CameraMode))) entries.Add(CasterConfig.Obs.CameraScene(mode));
            return entries.ToArray();
        }
    }
}
