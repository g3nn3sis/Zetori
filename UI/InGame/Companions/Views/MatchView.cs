// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.Hud.Overlays;
using Zetori.UI.Icons;
using Zetori.UI.InGame.Companions.Figures;
using Zetori.UI.InGame.Pages;

namespace Zetori.UI.InGame.Companions.Views
{
    internal sealed class MatchView : ICompanionView
    {
        private const float RefreshInterval = 0.5f;
        private const float HalfSeconds = 180f;
        private const float BoardHeight = InGameMetrics.TitleHeight + InGameMetrics.StatHeight * 2f + InGameMetrics.RowGap * 3f;
        private const float ControlsHeight = InGameMetrics.ButtonHeight + InGameMetrics.ActionHeight + InGameMetrics.RowGap;
        private const string Title = "Match";
        private const string ClockHint = "The scoreboard timer.";
        private const string RunHint = "Start or pause the scoreboard timer.";
        private const string HalfHint = "Switch to the other half.";
        private const string ResetHint = "Reset the scoreboard timer.";
        private const string ScoreHint = "Change this team's score.";
        private const string RefereeText = "AutoRef runs the clock and score";
        private const string Offline = "Not in a room";

        private readonly TeamLineup lineup;
        private readonly MatchSides sides = new MatchSides();
        private readonly Action lowerA = () => Scoreboard.AddScore(Scoreboard.Team.A, -1);
        private readonly Action raiseA = () => Scoreboard.AddScore(Scoreboard.Team.A, 1);
        private readonly Action lowerB = () => Scoreboard.AddScore(Scoreboard.Team.B, -1);
        private readonly Action raiseB = () => Scoreboard.AddScore(Scoreboard.Team.B, 1);
        private readonly Action run = Scoreboard.ToggleRun;
        private readonly Action switchHalf = Scoreboard.SwitchHalf;
        private readonly Action reset = Scoreboard.ResetTimer;
        private float nextRefresh;
        private string firstSummary = string.Empty;
        private string secondSummary = string.Empty;
        private string clock = string.Empty;
        private int clockSecond = int.MinValue;
        private string scoreA = string.Empty;
        private string scoreB = string.Empty;
        private (int A, int B) shownScore = (int.MinValue, int.MinValue);

        internal MatchView(TeamLineup lineup) => this.lineup = lineup;

        public float Height => CompanionHeight.Chrome + BoardHeight + (Scoreboard.Driven ? CompanionHeight.Line : ControlsHeight);

        public void Draw(InGameSurface surface)
        {
            Refresh();
            bool manual = !Scoreboard.Driven;
            surface.EnterRegion(InGameRegion.Header);
            surface.Title(Title, Color.white);
            surface.EnterRegion(InGameRegion.Body);
            DrawSides(surface);
            surface.Stat(clock, Scoreboard.HalfName, (int)IconGlyph.Stopwatch, Scoreboard.Seconds / HalfSeconds);
            surface.Hint(ClockHint);
            using (surface.Row())
            {
                surface.Stat(scoreA, CasterConfig.ScoreboardTeamAName.Value, (int)IconGlyph.Flag, tint: InGameDetails.Legible(sides.FirstTint));
                surface.Stat(scoreB, CasterConfig.ScoreboardTeamBName.Value, (int)IconGlyph.Flag, tint: InGameDetails.Legible(sides.SecondTint));
            }
            if (!manual)
            {
                surface.Label(RefereeText);
                return;
            }
            using (surface.Row())
            {
                DrawStep(surface, "A -", lowerA);
                DrawStep(surface, "A +", raiseA);
                DrawStep(surface, "B -", lowerB);
                DrawStep(surface, "B +", raiseB);
            }
            using (surface.Row())
            {
                surface.Action(Scoreboard.Running ? "Pause" : "Start", (int)(Scoreboard.Running ? IconGlyph.Pause : IconGlyph.Play), run, Scoreboard.Running);
                surface.Hint(RunHint);
                surface.Action("Half", (int)IconGlyph.Flip, switchHalf);
                surface.Hint(HalfHint);
                surface.Action("Reset", (int)IconGlyph.Replay, reset);
                surface.Hint(ResetHint);
            }
        }

        public void Present(InGameModel model, float deltaTime)
        {
        }

        public void Conceal()
        {
            nextRefresh = 0f;
            lineup.Hide();
        }

        private void DrawSides(InGameSurface surface)
        {
            if (sides.First.Count + sides.Second.Count == 0)
            {
                surface.Label(Offline);
                return;
            }
            using (surface.Row())
            {
                surface.Title(firstSummary, InGameDetails.Legible(sides.FirstTint));
                surface.Title(secondSummary, InGameDetails.Legible(sides.SecondTint));
            }
        }

        private static void DrawStep(InGameSurface surface, string label, Action change)
        {
            surface.Button(label, change);
            surface.Hint(ScoreHint);
        }

        private void Refresh()
        {
            ReadScoreboard();
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + RefreshInterval;
            sides.Read();
            firstSummary = $"{sides.FirstTitle}  {sides.First.Count}";
            secondSummary = $"{sides.SecondTitle}  {sides.Second.Count}";
            lineup.Arrange(sides.First, sides.Second);
        }

        private void ReadScoreboard()
        {
            int second = Scoreboard.WholeSeconds(Scoreboard.Seconds);
            if (second != clockSecond)
            {
                clockSecond = second;
                clock = Scoreboard.TimeString;
            }
            var score = (CasterConfig.ScoreboardTeamAScore.Value, CasterConfig.ScoreboardTeamBScore.Value);
            if (score == shownScore) return;
            shownScore = score;
            scoreA = score.Item1.ToString();
            scoreB = score.Item2.ToString();
        }
    }
}
