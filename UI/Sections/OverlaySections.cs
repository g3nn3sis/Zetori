// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.GameCamera.Vr;
using BepInEx.Configuration;
using Zetori.Base.Config;
using Zetori.Base.Config.Keys;
using Zetori.Hud;
using Zetori.Hud.Layout;
using Zetori.Hud.Overlays;
using Zetori.Hud.Overlays.League;
using Zetori.NameTags;
using Zetori.UI.Sections.Controls;

namespace Zetori.UI.Sections
{
    internal static class OverlaySections
    {
        internal const int TeamNameLength = 16;

        private static string[] leagueColorNames = Array.Empty<string>();

        internal static void DrawNameTags(IControlSurface surface)
        {
            NameTag.enabled = surface.Toggle("NameTags", NameTag.enabled);
            surface.Hint(CasterConfig.NameTags);
            NameTag.size = surface.Slider("Size", NameTag.size, CasterConfig.MinimumNameTagSize, CasterConfig.MaximumNameTagSize, "F2", "x");
            surface.Hint(CasterConfig.NameTagSize);
            if (surface.Fold("Name")) surface.Indented(DrawNameFold);
            NameTag.hzDisplay = surface.FoldToggle("Player FPS", NameTag.hzDisplay, out bool fpsOpen);
            surface.Hint(CasterConfig.NameTagFps);
            if (fpsOpen) surface.Indented(DrawFpsFold);
            NameTag.platformIndicator = surface.FoldToggle("Platform Indicator", NameTag.platformIndicator, out bool platformOpen);
            surface.Hint(CasterConfig.NameTagPlatform);
            if (platformOpen) surface.Indented(() => RangeSlider.Draw(surface, "Platform Logo Size", CasterConfig.NameTagPlatformLogoSize, "F2", "x"));
            NameTag.zetoriIndicator = surface.FoldToggle("Zetori Users", NameTag.zetoriIndicator, out bool zetoriOpen);
            surface.Hint(CasterConfig.NameTagZetori);
            if (zetoriOpen) surface.Indented(() => RangeSlider.Draw(surface, "Zetori Logo Size", CasterConfig.NameTagZetoriLogoSize, "F2", "x"));
            if (surface.Fold("Logos")) surface.Indented(DrawLogosFold);

            void DrawNameFold()
            {
                NameTag.usePlayerColor = surface.Toggle("Player Color", NameTag.usePlayerColor);
                surface.Hint(CasterConfig.NameTagPlayerColor);
                NameTag.currentFontIndex = FontPicker.Draw(surface, NameTag.currentFontIndex);
                RangeSlider.Draw(surface, "Name Height", CasterConfig.NameTagNameHeight, "F2", "m");
                RangeSlider.Draw(surface, "Name Text Size", CasterConfig.NameTagNameSize, "F2", "x");
            }

            void DrawFpsFold()
            {
                RangeSlider.Draw(surface, "FPS Offset", CasterConfig.NameTagFpsOffset, "F2", "m");
                RangeSlider.Draw(surface, "FPS Text Size", CasterConfig.NameTagFpsSize, "F2", "x");
            }

            void DrawLogosFold()
            {
                CasterConfig.NameTagSwapLogos.Value = surface.Toggle("Swap Logo Sides", CasterConfig.NameTagSwapLogos.Value);
                surface.Hint(CasterConfig.NameTagSwapLogos);
                RangeSlider.Draw(surface, "Logo Gap", CasterConfig.NameTagLogoGap, "F2", "m");
            }
        }

        internal static void DrawLeaderboard(IControlSurface surface)
        {
            Leaderboard.enabled = surface.Toggle("Leaderboard", Leaderboard.enabled);
            surface.Hint(CasterConfig.LeaderboardEnabled);
            StylePicker.Draw(surface, CasterConfig.LeaderboardStyle);
            CasterConfig.LeaderboardPlatformIcons.Value = surface.Toggle("Platform Icons", CasterConfig.LeaderboardPlatformIcons.Value);
            surface.Hint(CasterConfig.LeaderboardPlatformIcons);
            CasterConfig.LeaderboardFps.Value = surface.Toggle("Show FPS", CasterConfig.LeaderboardFps.Value);
            surface.Hint(CasterConfig.LeaderboardFps);
            DrawPlacement(surface, HudSlot.Leaderboard, CasterConfig.LeaderboardScale, CasterConfig.LeaderboardOffsetX, CasterConfig.LeaderboardOffsetY);
            FontPicker.Draw(surface, CasterConfig.LeaderboardFont);
        }

        internal static void DrawScoreboard(IControlSurface surface)
        {
            ScoreboardControls.DrawToggle(surface);
            StylePicker.Draw(surface, CasterConfig.ScoreboardStyle, HudStyles.ForScoreboard);
            if (CasterConfig.ScoreboardStyle.Value == HudStyle.League) DrawLeagueColors(surface);
            DrawPlacement(surface, HudSlot.Scoreboard, CasterConfig.ScoreboardScale, CasterConfig.ScoreboardOffsetX, CasterConfig.ScoreboardOffsetY);
            if (surface.Fold("Teams")) surface.Indented(DrawTeams);
            if (surface.Fold("Timer")) surface.Indented(DrawTimer);
            FontPicker.Draw(surface, CasterConfig.ScoreboardFont);

            void DrawTeams()
            {
                DrawTeam(surface, Scoreboard.Team.A, CasterConfig.ScoreboardTeamAName, CasterConfig.ScoreboardTeamAScore);
                DrawTeam(surface, Scoreboard.Team.B, CasterConfig.ScoreboardTeamBName, CasterConfig.ScoreboardTeamBScore);
            }

            void DrawTimer()
            {
                ScoreboardControls.DrawTimer(surface);
                surface.Label($"Timer: {KeyNames.Of(CasterConfig.ScoreboardStartKey.Value)} start / {KeyNames.Of(CasterConfig.ScoreboardPauseKey.Value)} pause / {KeyNames.Of(CasterConfig.ScoreboardHalfKey.Value)} switch half / {KeyNames.Of(CasterConfig.ScoreboardResetKey.Value)} reset");
                surface.Label($"Score: {KeyNames.Of(CasterConfig.ScoreboardTeamAUpKey.Value)}/{KeyNames.Of(CasterConfig.ScoreboardTeamADownKey.Value)} team A, {KeyNames.Of(CasterConfig.ScoreboardTeamBUpKey.Value)}/{KeyNames.Of(CasterConfig.ScoreboardTeamBDownKey.Value)} team B");
            }
        }

        internal static void DrawClosestLava(IControlSurface surface)
        {
            ClosestLava.enabled = surface.Toggle("Closest Lava", ClosestLava.enabled);
            surface.Hint(CasterConfig.ClosestLavaEnabled);
            StylePicker.Draw(surface, CasterConfig.ClosestLavaStyle);
            DrawPlacement(surface, null, CasterConfig.ClosestLavaScale, CasterConfig.ClosestLavaOffsetX, CasterConfig.ClosestLavaOffsetY);
            FontPicker.Draw(surface, CasterConfig.ClosestLavaFont);
        }

        internal static void DrawKillFeed(IControlSurface surface)
        {
            KillFeed.enabled = surface.Toggle("Kill Feed", KillFeed.enabled);
            surface.Hint(CasterConfig.KillFeedEnabled);
            StylePicker.Draw(surface, CasterConfig.KillFeedStyle);
            DrawPlacement(surface, HudSlot.KillFeed, CasterConfig.KillFeedScale, CasterConfig.KillFeedOffsetX, CasterConfig.KillFeedOffsetY);
            FontPicker.Draw(surface, CasterConfig.KillFeedFont);
        }

        private static void DrawLeagueColors(IControlSurface surface)
        {
            ConfigEntry<LeagueColors> entry = CasterConfig.ScoreboardLeagueColors;
            IReadOnlyList<LeagueColors> all = EnumNames.All<LeagueColors>();
            int current = IndexOf(all, entry.Value);
            int chosen = surface.Choice("League Colors", current, LeagueColorNames(all));
            surface.Hint(entry);
            if (chosen != current && chosen >= 0 && chosen < all.Count) entry.Value = all[chosen];
        }

        private static string[] LeagueColorNames(IReadOnlyList<LeagueColors> all)
        {
            if (leagueColorNames.Length == all.Count) return leagueColorNames;
            leagueColorNames = new string[all.Count];
            for (int i = 0; i < all.Count; i++) leagueColorNames[i] = all[i].ToString();
            return leagueColorNames;
        }

        private static int IndexOf(IReadOnlyList<LeagueColors> all, LeagueColors value)
        {
            for (int i = 0; i < all.Count; i++)
                if (all[i] == value) return i;
            return -1;
        }

        private static void DrawTeam(IControlSurface surface, Scoreboard.Team team, ConfigEntry<string> name, ConfigEntry<int> score)
        {
            name.Value = surface.TextField(name.Value, TeamNameLength);
            surface.Hint(name);
            surface.Label($"Score: {score.Value}");
            using (surface.Row())
            {
                surface.Button("-1", () => Scoreboard.AddScore(team, -1), !Scoreboard.Driven);
                surface.Hint(score);
                surface.Button("+1", () => Scoreboard.AddScore(team, 1), !Scoreboard.Driven);
                surface.Hint(score);
            }
        }

        private static void DrawPlacement(IControlSurface surface, HudSlot? slot, ConfigEntry<float> scale, ConfigEntry<float> offsetX, ConfigEntry<float> offsetY)
        {
            if (!CasterConfig.AdvancedMode.Value)
            {
                SimpleOverlayControls.Draw(surface, scale, slot);
                if (VrCameraRig.HeadsetActive) DrawOffsets(surface, offsetX, offsetY);
                return;
            }
            if (!surface.Fold("Placement")) return;
            surface.Indented(() =>
            {
                if (slot.HasValue) PositionPicker.Draw(surface, slot.Value);
                scale.Value = surface.Slider("Scale", scale.Value, 0.5f, 2f, "F2", "x");
                surface.Hint(scale);
                DrawOffsets(surface, offsetX, offsetY);
                HudEditButton.Draw(surface);
            });
        }

        private static void DrawOffsets(IControlSurface surface, ConfigEntry<float> offsetX, ConfigEntry<float> offsetY)
        {
            offsetX.Value = surface.Slider("Offset X", offsetX.Value, -800f, 800f, "F0", "px");
            surface.Hint(offsetX);
            offsetY.Value = surface.Slider("Offset Y", offsetY.Value, -500f, 500f, "F0", "px");
            surface.Hint(offsetY);
        }
    }
}
