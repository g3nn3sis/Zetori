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
            if (panel.Fold("Name")) panel.Indented(DrawNameFold);
            NameTag.hzDisplay = panel.FoldToggle("Player FPS", NameTag.hzDisplay, out bool fpsOpen);
            panel.Hint(CasterConfig.NameTagFps);
            if (fpsOpen) panel.Indented(DrawFpsFold);
            NameTag.platformIndicator = panel.FoldToggle("Platform Indicator", NameTag.platformIndicator, out bool platformOpen);
            panel.Hint(CasterConfig.NameTagPlatform);
            if (platformOpen) panel.Indented(() => RangeSlider.Draw(panel, "Platform Logo Size", CasterConfig.NameTagPlatformLogoSize, "F2", "x"));
            NameTag.zetoriIndicator = panel.FoldToggle("Zetori Users", NameTag.zetoriIndicator, out bool zetoriOpen);
            panel.Hint(CasterConfig.NameTagZetori);
            if (zetoriOpen) panel.Indented(() => RangeSlider.Draw(panel, "Zetori Logo Size", CasterConfig.NameTagZetoriLogoSize, "F2", "x"));
            if (panel.Fold("Logos")) panel.Indented(DrawLogosFold);

            void DrawNameFold()
            {
                NameTag.usePlayerColor = panel.Toggle("Player Color", NameTag.usePlayerColor);
                panel.Hint(CasterConfig.NameTagPlayerColor);
                NameTag.currentFontIndex = FontPicker.Draw(panel, NameTag.currentFontIndex);
                RangeSlider.Draw(panel, "Name Height", CasterConfig.NameTagNameHeight, "F2", "m");
                RangeSlider.Draw(panel, "Name Text Size", CasterConfig.NameTagNameSize, "F2", "x");
            }

            void DrawFpsFold()
            {
                RangeSlider.Draw(panel, "FPS Offset", CasterConfig.NameTagFpsOffset, "F2", "m");
                RangeSlider.Draw(panel, "FPS Text Size", CasterConfig.NameTagFpsSize, "F2", "x");
            }

            void DrawLogosFold()
            {
                CasterConfig.NameTagSwapLogos.Value = panel.Toggle("Swap Logo Sides", CasterConfig.NameTagSwapLogos.Value);
                panel.Hint(CasterConfig.NameTagSwapLogos);
                RangeSlider.Draw(panel, "Logo Gap", CasterConfig.NameTagLogoGap, "F2", "m");
            }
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
            DrawPlacement(panel, HudSlot.Leaderboard, CasterConfig.LeaderboardScale, CasterConfig.LeaderboardOffsetX, CasterConfig.LeaderboardOffsetY);
            FontPicker.Draw(panel, CasterConfig.LeaderboardFont);
        }

        internal static void DrawScoreboard(IPanelSurface panel)
        {
            Scoreboard.enabled = panel.Toggle("Scoreboard", Scoreboard.enabled);
            panel.Hint(CasterConfig.ScoreboardEnabled);
            StylePicker.Draw(panel, CasterConfig.ScoreboardStyle, HudStyles.ForScoreboard);
            if (CasterConfig.ScoreboardStyle.Value == HudStyle.League) DrawLeagueColors(panel);
            DrawPlacement(panel, HudSlot.Scoreboard, CasterConfig.ScoreboardScale, CasterConfig.ScoreboardOffsetX, CasterConfig.ScoreboardOffsetY);
            if (panel.Fold("Teams")) panel.Indented(DrawTeams);
            if (panel.Fold("Timer")) panel.Indented(DrawTimer);
            FontPicker.Draw(panel, CasterConfig.ScoreboardFont);

            void DrawTeams()
            {
                DrawTeam(panel, Scoreboard.Team.A, CasterConfig.ScoreboardTeamAName, CasterConfig.ScoreboardTeamAScore);
                DrawTeam(panel, Scoreboard.Team.B, CasterConfig.ScoreboardTeamBName, CasterConfig.ScoreboardTeamBScore);
            }

            void DrawTimer()
            {
                panel.Label($"Timer: {Scoreboard.HalfName} {Scoreboard.TimeString}");
                panel.HorizontalArea(() =>
                {
                    panel.Button(Scoreboard.Running ? "Pause" : "Start", Scoreboard.ToggleRun, !Scoreboard.Driven);
                    panel.Hint("Start or pause the scoreboard timer.");
                    panel.Button("Switch Half", Scoreboard.SwitchHalf, !Scoreboard.Driven);
                    panel.Hint(CasterConfig.ScoreboardHalfKey);
                    panel.Button("Reset", Scoreboard.ResetTimer, !Scoreboard.Driven);
                    panel.Hint("Reset the scoreboard timer.");
                });
                if (Scoreboard.Driven) panel.Label("AutoRef is running the clock and score.");
                panel.Label($"Timer: {CasterConfig.ScoreboardStartKey.Value} start / {CasterConfig.ScoreboardPauseKey.Value} pause / {CasterConfig.ScoreboardHalfKey.Value} switch half / {CasterConfig.ScoreboardResetKey.Value} reset");
                panel.Label($"Score: {CasterConfig.ScoreboardTeamAUpKey.Value}/{CasterConfig.ScoreboardTeamADownKey.Value} team A, {CasterConfig.ScoreboardTeamBUpKey.Value}/{CasterConfig.ScoreboardTeamBDownKey.Value} team B");
            }
        }

        internal static void DrawClosestLava(IPanelSurface panel)
        {
            ClosestLava.enabled = panel.Toggle("Closest Lava", ClosestLava.enabled);
            panel.Hint(CasterConfig.ClosestLavaEnabled);
            StylePicker.Draw(panel, CasterConfig.ClosestLavaStyle);
            DrawPlacement(panel, null, CasterConfig.ClosestLavaScale, CasterConfig.ClosestLavaOffsetX, CasterConfig.ClosestLavaOffsetY);
            FontPicker.Draw(panel, CasterConfig.ClosestLavaFont);
        }

        internal static void DrawKillFeed(IPanelSurface panel)
        {
            KillFeed.enabled = panel.Toggle("Kill Feed", KillFeed.enabled);
            panel.Hint(CasterConfig.KillFeedEnabled);
            StylePicker.Draw(panel, CasterConfig.KillFeedStyle);
            DrawPlacement(panel, HudSlot.KillFeed, CasterConfig.KillFeedScale, CasterConfig.KillFeedOffsetX, CasterConfig.KillFeedOffsetY);
            FontPicker.Draw(panel, CasterConfig.KillFeedFont);
        }

        private static void DrawLeagueColors(IPanelSurface panel)
        {
            ConfigEntry<LeagueColors> entry = CasterConfig.ScoreboardLeagueColors;
            IReadOnlyList<LeagueColors> all = EnumNames.All<LeagueColors>();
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
                panel.Button($"- {score.Value}", () => Scoreboard.AddScore(team, -1), !Scoreboard.Driven);
                panel.Hint(score);
                panel.Button("+", () => Scoreboard.AddScore(team, 1), !Scoreboard.Driven);
                panel.Hint(score);
            });
        }

        private static void DrawPlacement(IPanelSurface panel, HudSlot? slot, ConfigEntry<float> scale, ConfigEntry<float> offsetX, ConfigEntry<float> offsetY)
        {
            if (!panel.Fold("Placement")) return;
            panel.Indented(() =>
            {
                if (slot.HasValue) PositionPicker.Draw(panel, slot.Value);
                scale.Value = panel.Slider("Scale", scale.Value, 0.5f, 2f, "F2", "x");
                panel.Hint(scale);
                offsetX.Value = panel.Slider("Offset X", offsetX.Value, -800f, 800f, "F0", "px");
                panel.Hint(offsetX);
                offsetY.Value = panel.Slider("Offset Y", offsetY.Value, -500f, 500f, "F0", "px");
                panel.Hint(offsetY);
                HudEditButton.Draw(panel);
            });
        }
    }
}
