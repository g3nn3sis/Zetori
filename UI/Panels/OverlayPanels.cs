// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Base.Config;
using Zetori.Hud;
using Zetori.Hud.Layout;
using Zetori.Hud.Overlays;
using Zetori.Hud.Overlays.League;
using Zetori.NameTags;
using Zetori.UI.Panels.AutoRef;
using Zetori.UI.Panels.Controls;

namespace Zetori.UI.Panels
{
    internal static class OverlayPanels
    {
        private const int TeamNameLength = 16;

        private static string[] leagueColorNames = Array.Empty<string>();

        internal static void DrawNameTags(IPanelSurface panel)
        {
            NameTag.enabled = panel.Toggle("NameTags", NameTag.enabled);
            panel.Hint(CasterConfig.NameTags);
            NameTag.size = panel.Slider("Size", NameTag.size, CasterConfig.MinimumNameTagSize, CasterConfig.MaximumNameTagSize, "F2", "x");
            panel.Hint(CasterConfig.NameTagSize);
            NameTag.usePlayerColor = panel.Toggle("Player Color", NameTag.usePlayerColor);
            panel.Hint(CasterConfig.NameTagPlayerColor);
            NameTag.hzDisplay = panel.Toggle("Player FPS", NameTag.hzDisplay);
            panel.Hint(CasterConfig.NameTagFps);
            NameTag.platformIndicator = panel.Toggle("Platform Indicator", NameTag.platformIndicator);
            panel.Hint(CasterConfig.NameTagPlatform);
            NameTag.zetoriIndicator = panel.Toggle("Zetori Users", NameTag.zetoriIndicator);
            panel.Hint(CasterConfig.NameTagZetori);
            NameTag.currentFontIndex = FontPicker.Draw(panel, NameTag.currentFontIndex);
            RangeSlider.Draw(panel, "Name Height", CasterConfig.NameTagNameHeight, "F2", "m");
            RangeSlider.Draw(panel, "Name Text Size", CasterConfig.NameTagNameSize, "F2", "x");
            RangeSlider.Draw(panel, "FPS Offset", CasterConfig.NameTagFpsOffset, "F2", "m");
            RangeSlider.Draw(panel, "FPS Text Size", CasterConfig.NameTagFpsSize, "F2", "x");
            CasterConfig.NameTagSwapLogos.Value = panel.Toggle("Swap Logo Sides", CasterConfig.NameTagSwapLogos.Value);
            panel.Hint(CasterConfig.NameTagSwapLogos);
            RangeSlider.Draw(panel, "Logo Gap", CasterConfig.NameTagLogoGap, "F2", "m");
            RangeSlider.Draw(panel, "Platform Logo Size", CasterConfig.NameTagPlatformLogoSize, "F2", "x");
            RangeSlider.Draw(panel, "Zetori Logo Size", CasterConfig.NameTagZetoriLogoSize, "F2", "x");
        }

        internal static void DrawLeaderboard(IPanelSurface panel)
        {
            Leaderboard.enabled = panel.Toggle("Leaderboard", Leaderboard.enabled);
            panel.Hint(CasterConfig.LeaderboardEnabled);
            StylePicker.Draw(panel, CasterConfig.LeaderboardStyle);
            CasterConfig.LeaderboardPlatformIcons.Value = panel.Toggle("Platform Icons", CasterConfig.LeaderboardPlatformIcons.Value);
            panel.Hint(CasterConfig.LeaderboardPlatformIcons);
            CasterConfig.LeaderboardFps.Value = panel.Toggle("Show FPS", CasterConfig.LeaderboardFps.Value);
            panel.Hint(CasterConfig.LeaderboardFps);
            PositionPicker.Draw(panel, HudSlot.Leaderboard);
            DrawPlacement(panel, CasterConfig.LeaderboardScale, CasterConfig.LeaderboardOffsetX, CasterConfig.LeaderboardOffsetY);
            FontPicker.Draw(panel, CasterConfig.LeaderboardFont);
        }

        internal static void DrawScoreboard(IPanelSurface panel)
        {
            Scoreboard.enabled = panel.Toggle("Scoreboard", Scoreboard.enabled);
            panel.Hint(CasterConfig.ScoreboardEnabled);
            StylePicker.Draw(panel, CasterConfig.ScoreboardStyle, HudStyles.ForScoreboard);
            if (CasterConfig.ScoreboardStyle.Value == HudStyle.League) DrawLeagueColors(panel);
            PositionPicker.Draw(panel, HudSlot.Scoreboard);
            DrawPlacement(panel, CasterConfig.ScoreboardScale, CasterConfig.ScoreboardOffsetX, CasterConfig.ScoreboardOffsetY);
            DrawTeam(panel, Scoreboard.Team.A, CasterConfig.ScoreboardTeamAName, CasterConfig.ScoreboardTeamAScore);
            DrawTeam(panel, Scoreboard.Team.B, CasterConfig.ScoreboardTeamBName, CasterConfig.ScoreboardTeamBScore);
            panel.Label($"Timer: {Scoreboard.HalfName} {Scoreboard.TimeString}");
            panel.HorizontalArea(() =>
            {
                panel.Button(Scoreboard.Running ? "Pause" : "Start", Scoreboard.ToggleRun);
                panel.Hint("Start or pause the scoreboard timer.");
                panel.Button("Switch Half", Scoreboard.SwitchHalf);
                panel.Hint(CasterConfig.ScoreboardHalfKey);
                panel.Button("Reset", Scoreboard.ResetTimer);
                panel.Hint("Reset the scoreboard timer.");
            });
            panel.Label($"Timer: {CasterConfig.ScoreboardStartKey.Value} start / {CasterConfig.ScoreboardPauseKey.Value} pause / {CasterConfig.ScoreboardHalfKey.Value} switch half / {CasterConfig.ScoreboardResetKey.Value} reset");
            panel.Label($"Score: {CasterConfig.ScoreboardTeamAUpKey.Value}/{CasterConfig.ScoreboardTeamADownKey.Value} team A, {CasterConfig.ScoreboardTeamBUpKey.Value}/{CasterConfig.ScoreboardTeamBDownKey.Value} team B");
            FontPicker.Draw(panel, CasterConfig.ScoreboardFont);
        }

        internal static void DrawClosestLava(IPanelSurface panel)
        {
            ClosestLava.enabled = panel.Toggle("Closest Lava", ClosestLava.enabled);
            panel.Hint(CasterConfig.ClosestLavaEnabled);
            StylePicker.Draw(panel, CasterConfig.ClosestLavaStyle);
            DrawPlacement(panel, CasterConfig.ClosestLavaScale, CasterConfig.ClosestLavaOffsetX, CasterConfig.ClosestLavaOffsetY);
            FontPicker.Draw(panel, CasterConfig.ClosestLavaFont);
        }

        internal static void DrawKillFeed(IPanelSurface panel)
        {
            KillFeed.enabled = panel.Toggle("Kill Feed", KillFeed.enabled);
            panel.Hint(CasterConfig.KillFeedEnabled);
            StylePicker.Draw(panel, CasterConfig.KillFeedStyle);
            PositionPicker.Draw(panel, HudSlot.KillFeed);
            DrawPlacement(panel, CasterConfig.KillFeedScale, CasterConfig.KillFeedOffsetX, CasterConfig.KillFeedOffsetY);
            FontPicker.Draw(panel, CasterConfig.KillFeedFont);
        }

        private static void DrawLeagueColors(IPanelSurface panel)
        {
            ConfigEntry<LeagueColors> entry = CasterConfig.ScoreboardLeagueColors;
            IReadOnlyList<LeagueColors> all = AutoRefControls.All<LeagueColors>();
            int current = IndexOf(all, entry.Value);
            int chosen = panel.Choice("League Colors", current, LeagueColorNames(all));
            panel.Hint(entry);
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

        private static void DrawTeam(IPanelSurface panel, Scoreboard.Team team, ConfigEntry<string> name, ConfigEntry<int> score)
        {
            name.Value = panel.TextField(name.Value, TeamNameLength);
            panel.Hint(name);
            panel.HorizontalArea(() =>
            {
                panel.Button($"- {score.Value}", () => Scoreboard.AddScore(team, -1));
                panel.Hint(score);
                panel.Button("+", () => Scoreboard.AddScore(team, 1));
                panel.Hint(score);
            });
        }

        private static void DrawPlacement(IPanelSurface panel, ConfigEntry<float> scale, ConfigEntry<float> offsetX, ConfigEntry<float> offsetY)
        {
            scale.Value = panel.Slider("Scale", scale.Value, 0.5f, 2f, "F2", "x");
            panel.Hint(scale);
            offsetX.Value = panel.Slider("Offset X", offsetX.Value, -800f, 800f, "F0", "px");
            panel.Hint(offsetX);
            offsetY.Value = panel.Slider("Offset Y", offsetY.Value, -500f, 500f, "F0", "px");
            panel.Hint(offsetY);
            HudEditButton.Draw(panel);
        }
    }
}
