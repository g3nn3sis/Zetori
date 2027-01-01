// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Base.Config;
using Zetori.GameCamera;
using Zetori.Obs;

namespace Zetori.UI.Sections
{
    internal static class SectionSettings
    {
        internal static ConfigEntryBase[] For(SectionId id) => id switch
        {
            SectionId.Camera => new ConfigEntryBase[]
            {
                CasterConfig.FieldOfView, CasterConfig.NearClipPlane, CasterConfig.BodyLerping, CasterConfig.HeadDistance,
                CasterConfig.OrbitSpeed, CasterConfig.OrbitFollows, CasterConfig.PositionSmoothing,
                CasterConfig.RotationSmoothing, CasterConfig.Transitions.Enabled, CasterConfig.Transitions.Style,
                CasterConfig.Transitions.Duration, CasterConfig.Transitions.PositionSmoothing,
                CasterConfig.Transitions.RotationSmoothing, CasterConfig.Transitions.ZoomSmoothing,
                CasterConfig.Transitions.AvoidWalls, CasterConfig.Transitions.WallDistance, CasterConfig.Transitions.ReturnTime
            },
            SectionId.CameraPath => new ConfigEntryBase[]
            {
                CasterConfig.CameraPaths.ShowTimeline, CasterConfig.CameraPaths.ShowPath, CasterConfig.CameraPaths.PathColor,
                CasterConfig.CameraPaths.SelectedColor, CasterConfig.CameraPaths.Opacity, CasterConfig.CameraPaths.Quality,
                CasterConfig.CameraPaths.Snapping
            },
            SectionId.Export => new ConfigEntryBase[]
            {
                CasterConfig.Export.Width, CasterConfig.Export.Height, CasterConfig.Export.Fps, CasterConfig.Export.Format,
                CasterConfig.Export.Quality, CasterConfig.Export.UseBitrate, CasterConfig.Export.Kbps, CasterConfig.Export.Encoder,
                CasterConfig.Export.Voices, CasterConfig.Export.Effects, CasterConfig.Export.UseMixer, CasterConfig.Export.Options,
                CasterConfig.Export.OverrideZfx, CasterConfig.Export.ZfxQuality, CasterConfig.Export.Supersampling, CasterConfig.Export.MotionBlur
            },
            SectionId.Obs => ObsEntries(),
            SectionId.App => CasterConfig.App.Look.Append(CasterConfig.UiScale).ToArray(),
            SectionId.ReplayLibrary => new ConfigEntryBase[] { CasterConfig.Library.Sort, CasterConfig.Library.Descending },
            SectionId.Mixer => new ConfigEntryBase[]
            {
                CasterConfig.Ducking.Enabled, CasterConfig.Ducking.Preset, CasterConfig.Ducking.Threshold,
                CasterConfig.Ducking.Hysteresis, CasterConfig.Ducking.Reduction, CasterConfig.Ducking.Attack,
                CasterConfig.Ducking.Hold, CasterConfig.Ducking.Release, CasterConfig.Ducking.Soundboard,
                CasterConfig.Ducking.Replay, CasterConfig.Ducking.Device
            },
            SectionId.Framing => new ConfigEntryBase[]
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
            SectionId.FreecamCamera => new ConfigEntryBase[] { CasterConfig.FreecamMovementSpeed, CasterConfig.FreecamRotationSensitivity },
            SectionId.Web => new ConfigEntryBase[] { CasterConfig.WebDynamic },
            SectionId.Wasd => new ConfigEntryBase[] { CasterConfig.Wasd, CasterConfig.MouseClick, CasterConfig.MovementSpeed, CasterConfig.MouseSpeed },
            SectionId.Nametag => new ConfigEntryBase[]
            {
                CasterConfig.NameTags, CasterConfig.NameTagSize, CasterConfig.NameTagPlayerColor, CasterConfig.NameTagFps,
                CasterConfig.NameTagPlatform, CasterConfig.NameTagZetori, CasterConfig.NameTagFont, CasterConfig.NameTagNameHeight,
                CasterConfig.NameTagNameSize, CasterConfig.NameTagFpsOffset, CasterConfig.NameTagFpsSize, CasterConfig.NameTagSwapLogos,
                CasterConfig.NameTagLogoGap, CasterConfig.NameTagPlatformLogoSize, CasterConfig.NameTagZetoriLogoSize
            },
            SectionId.Leaderboard => new ConfigEntryBase[]
            {
                CasterConfig.LeaderboardEnabled, CasterConfig.LeaderboardStyle, CasterConfig.LeaderboardFont, CasterConfig.LeaderboardPlatformIcons, CasterConfig.LeaderboardFps, CasterConfig.LeaderboardPosition,
                CasterConfig.LeaderboardScale, CasterConfig.LeaderboardOffsetX, CasterConfig.LeaderboardOffsetY
            },
            SectionId.Scoreboard => new ConfigEntryBase[]
            {
                CasterConfig.ScoreboardEnabled, CasterConfig.ScoreboardStyle, CasterConfig.ScoreboardLeagueColors, CasterConfig.ScoreboardFont, CasterConfig.ScoreboardPosition, CasterConfig.ScoreboardScale, CasterConfig.ScoreboardOffsetX,
                CasterConfig.ScoreboardOffsetY, CasterConfig.ScoreboardTeamAName, CasterConfig.ScoreboardTeamBName,
                CasterConfig.ScoreboardTeamAScore, CasterConfig.ScoreboardTeamBScore
            },
            SectionId.KillFeed => new ConfigEntryBase[]
            {
                CasterConfig.KillFeedEnabled, CasterConfig.KillFeedStyle, CasterConfig.KillFeedFont, CasterConfig.KillFeedPosition, CasterConfig.KillFeedScale, CasterConfig.KillFeedOffsetX, CasterConfig.KillFeedOffsetY
            },
            SectionId.ClosestLava => new ConfigEntryBase[]
            {
                CasterConfig.ClosestLavaEnabled, CasterConfig.ClosestLavaStyle, CasterConfig.ClosestLavaFont, CasterConfig.ClosestLavaScale, CasterConfig.ClosestLavaOffsetX, CasterConfig.ClosestLavaOffsetY
            },
            SectionId.MiniMap => new ConfigEntryBase[]
            {
                CasterConfig.MiniMapEnabled, CasterConfig.MiniMapDraggable, CasterConfig.MiniMapPosition, CasterConfig.MiniMapSize,
                CasterConfig.MiniMapHeight, CasterConfig.MiniMapOffsetX, CasterConfig.MiniMapOffsetY
            },
            SectionId.CheatAlerts => new ConfigEntryBase[]
            {
                CasterConfig.CheatAlerts, CasterConfig.CheatAlertGameReports, CasterConfig.CheatAlertModData,
                CasterConfig.CheatAlertQuestTweaks, CasterConfig.CheatAlertTagReach, CasterConfig.CheatAlertNetworkSpam, CasterConfig.CheatAlertMasterTheft,
                CasterConfig.CheatAlertPropertyTampering, CasterConfig.CheatAlertLagTricks, CasterConfig.CheatAlertLogRawStats
            },
            SectionId.TagManager => new ConfigEntryBase[]
            {
                CasterConfig.TagManagerEnabled, CasterConfig.TagManagerLocalFirst, CasterConfig.TagManagerLocalAndRandom,
                CasterConfig.TagManagerRefereeOnly, CasterConfig.TagManagerPlayerTags
            },
            SectionId.AutoRefTeams => new ConfigEntryBase[]
            {
                CasterConfig.AutoRefTeamSource, CasterConfig.AutoRefEvenTeams, CasterConfig.AutoRefTeamAPlayers, CasterConfig.AutoRefTeamBPlayers, CasterConfig.AutoRefColorTolerance, CasterConfig.AutoRefTeamAConditions,
                CasterConfig.AutoRefTeamBConditions, CasterConfig.AutoRefTeamAName, CasterConfig.AutoRefTeamBName, CasterConfig.AutoRefCoinToss
            },
            SectionId.AutoRefRules => new ConfigEntryBase[]
            {
                CasterConfig.AutoRefTimecap, CasterConfig.AutoRefHeadStart, CasterConfig.AutoRefGrace, CasterConfig.AutoRefFirstTo, CasterConfig.AutoRefTieWindow,
                CasterConfig.AutoRefShowBounds, CasterConfig.AutoRefVoice, CasterConfig.AutoRefVoiceRate, CasterConfig.AutoRefVoicePitch, CasterConfig.AutoRefVoiceEffect,
                CasterConfig.AutoRefVolume
            },
            SectionId.AutoRefFlags => new ConfigEntryBase[]
            {
                CasterConfig.AutoRefWarningsEnabled, CasterConfig.AutoRefWarnings, CasterConfig.AutoRefWarningScope, CasterConfig.AutoRefWarningPenalty,
                CasterConfig.AutoRefWarningsResetEachRound, CasterConfig.AutoRefFalseStarts, CasterConfig.AutoRefFalseStartLeeway, CasterConfig.AutoRefPenaltySeconds, CasterConfig.AutoRefFlagRules
            },
            SectionId.Time => new ConfigEntryBase[] { CasterConfig.StickTime },
            SectionId.Player => new ConfigEntryBase[]
            {
                CasterConfig.PlayerName, CasterConfig.PlayerRed, CasterConfig.PlayerGreen, CasterConfig.PlayerBlue, CasterConfig.Microphone
            },
            SectionId.PlayerSettings => new ConfigEntryBase[]
            {
                CasterConfig.AudioListener, CasterConfig.RegisterNewRigs, CasterConfig.DiscordPresence, CasterConfig.HideRoomCodes,
                CasterConfig.DisableVSync, CasterConfig.UncapFps, CasterConfig.DisableAfkKick
            },
            SectionId.Theme => new ConfigEntryBase[]
            {
                CasterConfig.UiScale, CasterConfig.InteractionSoundsEnabled, CasterConfig.InteractionVolume,
                CasterConfig.HoverHelp, CasterConfig.FeatureHints,
                CasterConfig.AutoHideApp, CasterConfig.AutoHideSeconds,
                CasterConfig.Theme, CasterConfig.CustomThemeRed, CasterConfig.CustomThemeGreen, CasterConfig.CustomThemeBlue,
                CasterConfig.PanelGradient, CasterConfig.PanelGradientColors, CasterConfig.PanelGradientDirection, CasterConfig.PanelGradientAnimated
            },
            SectionId.Notifications => new ConfigEntryBase[]
            {
                CasterConfig.Toasts, CasterConfig.ToastPosition, CasterConfig.ToastScale, CasterConfig.ToastHeadsetScale, CasterConfig.ToastHeadsetOpacity, CasterConfig.ToastHeadsetY, CasterConfig.ToastHeadsetX, CasterConfig.ToastScreenMatchesHeadset, CasterConfig.ToastSeconds, CasterConfig.ToastLimit, CasterConfig.ToastRoom,
                CasterConfig.ToastPlayers, CasterConfig.ToastRecording, CasterConfig.ToastReplays, CasterConfig.ToastPresets
            },
            SectionId.Zfx => CasterConfig.Zfx.All,
            SectionId.ZfxEffects => CasterConfig.Effects.All,
            SectionId.Sky => CasterConfig.Sky.All,
            SectionId.Presets => new ConfigEntryBase[] { CasterConfig.AutoSave },
            SectionId.Voice => new ConfigEntryBase[]
            {
                CasterConfig.SpeechVoice, CasterConfig.SpeechRate, CasterConfig.SpeechPitch, CasterConfig.SpeechEffect, CasterConfig.SpeechVolume,
                CasterConfig.SpeechHearMyself, CasterConfig.SpeechLoop
            },
            SectionId.Soundboard => new ConfigEntryBase[] { CasterConfig.SoundboardVolume, CasterConfig.SoundboardHearMyself, CasterConfig.SoundboardLoop },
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
