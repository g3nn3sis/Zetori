// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Base.Config;

namespace Zetori.UI
{
    internal static class PanelSettings
    {
        internal static ConfigEntryBase[] For(PanelId id) => id switch
        {
            PanelId.Camera => new ConfigEntryBase[]
            {
                CasterConfig.FieldOfView, CasterConfig.NearClipPlane, CasterConfig.HeadDistance, CasterConfig.OrbitSpeed,
                CasterConfig.OrbitAutoRotate, CasterConfig.PositionSmoothing, CasterConfig.RotationSmoothing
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
                CasterConfig.CheatAlertPropertyTampering, CasterConfig.CheatAlertLagTricks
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
                CasterConfig.DisableVSync, CasterConfig.UncapFps, CasterConfig.DisableAfkKick, CasterConfig.BodyLerping,
                CasterConfig.RigExaggeration, CasterConfig.RigExaggerationAmount
            },
            PanelId.Theme => new ConfigEntryBase[]
            {
                CasterConfig.UiScale, CasterConfig.SnapPanels, CasterConfig.InteractionSoundsEnabled, CasterConfig.InteractionVolume,
                CasterConfig.HoverHelp, CasterConfig.FeatureHints, CasterConfig.CompactPanels, CasterConfig.PanelOpacity, CasterConfig.DesktopThemeEnabled,
                CasterConfig.AutoHidePanels, CasterConfig.AutoHideSeconds,
                CasterConfig.Theme, CasterConfig.CustomThemeRed, CasterConfig.CustomThemeGreen, CasterConfig.CustomThemeBlue,
                CasterConfig.PanelGradient, CasterConfig.PanelGradientColors, CasterConfig.PanelGradientDirection, CasterConfig.PanelGradientAnimated
            },
            PanelId.Notifications => new ConfigEntryBase[]
            {
                CasterConfig.Toasts, CasterConfig.ToastPosition, CasterConfig.ToastScale, CasterConfig.ToastHeadsetScale, CasterConfig.ToastHeadsetY, CasterConfig.ToastHeadsetX, CasterConfig.ToastScreenMatchesHeadset, CasterConfig.ToastSeconds, CasterConfig.ToastLimit, CasterConfig.ToastRoom,
                CasterConfig.ToastPlayers, CasterConfig.ToastRecording, CasterConfig.ToastReplays, CasterConfig.ToastPhotos, CasterConfig.ToastPresets
            },
            PanelId.Presets => new ConfigEntryBase[] { CasterConfig.AutoSave },
            PanelId.Capture => new ConfigEntryBase[]
            {
                CasterConfig.InstantReplay, CasterConfig.ClipLength, CasterConfig.PhotoTimer, CasterConfig.PhotoBackground, CasterConfig.PhotoThirdsGrid
            },
            PanelId.FunFeatures => new ConfigEntryBase[]
            {
                CasterConfig.FunUpsideDown, CasterConfig.FunLieFlat, CasterConfig.FunSpin, CasterConfig.FunTumble, CasterConfig.FunSpinningHead,
                CasterConfig.FunUpsideDownHead, CasterConfig.FunHelicopterArms, CasterConfig.FunTPose, CasterConfig.FunZombieArms, CasterConfig.FunSpeed
            },
            PanelId.Voice => new ConfigEntryBase[]
            {
                CasterConfig.SpeechVoice, CasterConfig.SpeechRate, CasterConfig.SpeechPitch, CasterConfig.SpeechEffect, CasterConfig.SpeechVolume,
                CasterConfig.SpeechHearMyself, CasterConfig.SpeechLoop
            },
            PanelId.Soundboard => new ConfigEntryBase[] { CasterConfig.SoundboardVolume, CasterConfig.SoundboardHearMyself, CasterConfig.SoundboardLoop, CasterConfig.SoundPack },
            PanelId.Watch => new ConfigEntryBase[]
            {
                CasterConfig.MusicEnabled, CasterConfig.WristWatch, CasterConfig.WatchRightHand, CasterConfig.WatchSize,
                CasterConfig.WatchLightStrap, CasterConfig.WatchDigital, CasterConfig.WatchSportCase,
                CasterConfig.WatchSound1, CasterConfig.WatchSound2, CasterConfig.WatchSound3
            },
            _ => Array.Empty<ConfigEntryBase>()
        };
    }
}
