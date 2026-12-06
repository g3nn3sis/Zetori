// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using UnityEngine;
using Zetori.AutoRef;
using Zetori.AutoRef.Rules;
using Zetori.Base.Config;

namespace Zetori.UI.Panels
{
    internal static class AutoRefPanel
    {
        private const float SecondsPerMinute = 60f;
        private const float WholeSecond = 1f;
        private const float HalfMinute = 0.5f;
        private const float HalfSecond = 0.5f;
        private const int UnitStep = 1;
        private const int TeamNameLength = 24;
        private const string NameSeparator = ", ";
        private const string ReadyToStart = "Ready to start a match.";
        private const string NoMatch = "No match yet.";
        private const string WaitingForTeams = "Waiting for two even teams in distinct color codes. Reminding players every 20 seconds.";
        private const string WaitingForMaster = "Waiting for master: asking everyone to leave and rejoin every 20 seconds. Team colors are checked once you are master.";
        private const string SetupLocked = "Teams and rules are locked until the match ends.";
        private const string TeamATitle = "Team A";
        private const string TeamBTitle = "Team B";

        internal static void DrawLauncher(IPanelSurface panel)
        {
            panel.Label(LauncherStatus());
            if (AutoRefController.Enabled)
            {
                panel.Button("Disable AutoRef", AutoRefController.Disable);
                panel.Hint("Turn AutoRef off: end any match, hand tagging back and close the AutoRef Match panel.");
                return;
            }
            panel.Button("Enable AutoRef", AutoRefController.Enable);
            panel.Hint("Turn AutoRef on and open the AutoRef Match panel.");
        }

        internal static void DrawMatch(IPanelSurface panel)
        {
            DrawLive(panel);
            DrawControls(panel);
            DrawTeams(panel);
            DrawRules(panel);
            DrawBounds(panel);
            DrawVoice(panel);
        }

        private static string LauncherStatus()
        {
            if (AutoRefController.WaitingForTeams) return SetupStatus;
            Match? match = AutoRefController.Current;
            if (AutoRefController.IsRunning && match != null) return $"{PhaseText(match)}. {ScoreText(match)}";
            return AutoRefController.Blocker ?? ReadyToStart;
        }

        private static void DrawTeams(IPanelSurface panel)
        {
            bool running = AutoRefController.IsRunning;
            if (running && !AutoRefController.WaitingForTeams) panel.Label(SetupLocked);
            else DrawDetection(panel, AutoRefController.Preview);
            if (!running) DrawTeamNames(panel);
            bool teamAFirst = panel.Toggle("Runs First", AutoRefController.FirstRunner == TeamSide.A, RunsFirstName(TeamSide.A), RunsFirstName(TeamSide.B), !running);
            AutoRefController.FirstRunner = teamAFirst ? TeamSide.A : TeamSide.B;
            panel.Hint("Which team runs in the first half of round one.");
        }

        private static void DrawDetection(IPanelSurface panel, TeamDetection teams)
        {
            DrawTeam(panel, teams.ColorA, teams.A);
            DrawTeam(panel, teams.ColorB, teams.B);
            if (teams.Unassigned.Count > 0) panel.Label($"Unassigned: {Names(teams.Unassigned)}");
            if (!teams.Ready) panel.Label(teams.Problem);
        }

        private static void DrawTeam(IPanelSurface panel, RefColor color, IReadOnlyList<Contestant> players)
        {
            if (players.Count == 0) return;
            panel.Label($"{Capitalized(ColorNames.Of(color))}: {Names(players)}");
            panel.ColorSwatch(new Color(color.R, color.G, color.B));
        }

        private static void DrawTeamNames(IPanelSurface panel)
        {
            DrawTeamName(panel, TeamSide.A, CasterConfig.AutoRefTeamAName);
            DrawTeamName(panel, TeamSide.B, CasterConfig.AutoRefTeamBName);
        }

        private static void DrawTeamName(IPanelSurface panel, TeamSide side, ConfigEntry<string> name)
        {
            panel.Label($"{PreviewColourTitle(side)} name");
            name.Value = panel.TextField(name.Value, TeamNameLength);
            panel.Hint(name);
        }

        private static string RunsFirstName(TeamSide side)
        {
            Match? match = AutoRefController.Current;
            if (AutoRefController.IsRunning && match != null) return TeamTitle(match, side);
            string custom = (side == TeamSide.A ? CasterConfig.AutoRefTeamAName : CasterConfig.AutoRefTeamBName).Value.Trim();
            return custom.Length > 0 ? custom : PreviewColourTitle(side);
        }

        private static string PreviewColourTitle(TeamSide side)
        {
            TeamDetection teams = AutoRefController.Preview;
            if (!teams.Ready) return side == TeamSide.A ? TeamATitle : TeamBTitle;
            return Capitalized(ColorNames.Of(side == TeamSide.A ? teams.ColorA : teams.ColorB));
        }

        private static void DrawBounds(IPanelSurface panel)
        {
            CasterConfig.AutoRefShowBounds.Value = panel.Toggle("Show Bounds", CasterConfig.AutoRefShowBounds.Value);
            panel.Hint(CasterConfig.AutoRefShowBounds);
        }

        private static void DrawRules(IPanelSurface panel)
        {
            if (!AutoRefController.IsRunning)
            {
                DrawStepped(panel, "Timecap", CasterConfig.AutoRefTimecap, WholeSecond, WholeSecond, "F0", " s");
                DrawStepped(panel, "Head Start", CasterConfig.AutoRefHeadStart, WholeSecond, WholeSecond, "F0", " s");
                DrawStepped(panel, "Grace Period", CasterConfig.AutoRefGrace, SecondsPerMinute, HalfMinute, "F1", " min");
                DrawWhole(panel, "First To", CasterConfig.AutoRefFirstTo);
                DrawStepped(panel, "Tie Window", CasterConfig.AutoRefTieWindow, WholeSecond, HalfSecond, "F1", " s");
                CasterConfig.AutoRefAlternateFirstRunner.Value = panel.Toggle("Alternate First Runner", CasterConfig.AutoRefAlternateFirstRunner.Value);
                panel.Hint(CasterConfig.AutoRefAlternateFirstRunner);
                DrawWarnings(panel);
            }
            DrawRange(panel, "Color Tolerance", CasterConfig.AutoRefColorTolerance, "F2", string.Empty);
        }

        private static void DrawWarnings(IPanelSurface panel)
        {
            CasterConfig.AutoRefWarningsEnabled.Value = panel.Toggle("Warnings", CasterConfig.AutoRefWarningsEnabled.Value);
            panel.Hint(CasterConfig.AutoRefWarningsEnabled);
            if (CasterConfig.AutoRefWarningsEnabled.Value) DrawWhole(panel, "Warning Limit", CasterConfig.AutoRefWarnings);
        }

        private static void DrawVoice(IPanelSurface panel)
        {
            DrawWhole(panel, "Voice Rate", CasterConfig.AutoRefVoiceRate);
            DrawRange(panel, "Volume", CasterConfig.AutoRefVolume, "P0", string.Empty);
            panel.Button("Test Voice", AutoRefController.TestVoice);
            panel.Hint("Say a test line so you can check everyone hears AutoRef.");
        }

        private static void DrawLive(IPanelSurface panel)
        {
            if (AutoRefController.WaitingForTeams)
            {
                panel.Label(SetupStatus);
                return;
            }
            Match? match = AutoRefController.Current;
            if (match == null)
            {
                panel.Label(NoMatch);
                return;
            }
            panel.Label(PhaseText(match));
            panel.Label($"Round {match.Round}   {ScoreText(match)}");
            if (InHalf(match)) panel.Label($"{TeamTitle(match, match.Running)} running   Clock {SignedClock(match.Clock)}");
            if (match.OutOfPlace.Count > 0) panel.Label($"Out of place: {string.Join(NameSeparator, match.OutOfPlace)}");
        }

        private static void DrawControls(IPanelSurface panel)
        {
            bool running = AutoRefController.IsRunning;
            Match? match = AutoRefController.Current;
            bool held = running && match != null && IsHeld(match);
            bool resumable = held || (running && match?.Phase == MatchPhase.NeedMaster);
            bool startable = !running && AutoRefController.Blocker == null;
            panel.HorizontalArea(() =>
            {
                panel.Button("Start Match", AutoRefController.StartMatch, startable);
                panel.Hint("Ask everyone to leave and rejoin until you are master, then remind players every 20 seconds until there are two even teams in distinct color codes, then lock the teams and start round one.");
                panel.Button("Pause", AutoRefController.PauseMatch, running && match != null && !held);
                panel.Hint("Hold the match. The half in play starts again from positions when you resume.");
                panel.Button("Resume", AutoRefController.ResumeMatch, resumable);
                panel.Hint("Carry on after a pause, starting the half again from positions.");
                panel.Button("Stop", AutoRefController.StopMatch, running);
                panel.Hint("Cancel team setup or end the match now and hand tagging back.");
            });
            if (match != null) DrawCorrections(panel, match, running);
            panel.Button("New Scrim", AutoRefController.NewScrim);
            panel.Hint("End any match and clear teams, team names, rounds, scores and the scoreboard for a new scrim.");
        }

        private static void DrawCorrections(IPanelSurface panel, Match match, bool running)
        {
            panel.HorizontalArea(() =>
            {
                panel.Button("Replay Half", AutoRefController.ReplayHalf, running && match.InHalf);
                panel.Hint("Throw away the half in play and start it again from positions.");
                panel.Button("End Half", AutoRefController.EndHalf, running && match.CanEndHalf);
                panel.Hint("End the half in play now and record the time on the clock.");
                panel.Button("Swap Runners", AutoRefController.SwapRunners, running && match.CanSwapRunners);
                panel.Hint("Make the other team run first this round. Only before the round's first half is finished.");
                panel.Button("Undo Round", AutoRefController.UndoRound, match.CanUndoRound);
                panel.Hint("Take back the last round's result, even the one that ended the match, and play that round again.");
            });
            DrawScoreCorrection(panel, match, TeamSide.A, running);
            DrawScoreCorrection(panel, match, TeamSide.B, running);
        }

        private static void DrawScoreCorrection(IPanelSurface panel, Match match, TeamSide side, bool running)
        {
            bool adjustable = running && match.CanAdjustScore;
            string team = TeamTitle(match, side);
            panel.HorizontalArea(() =>
            {
                panel.Button($"{team} -1", () => AutoRefController.AdjustScore(side, -UnitStep), adjustable);
                panel.Hint("Take a round win from this team. Correcting the score never ends the match.");
                panel.Button($"{team} +1", () => AutoRefController.AdjustScore(side, UnitStep), adjustable);
                panel.Hint("Give this team a round win. Correcting the score never ends the match.");
            });
        }

        private static void DrawRange(IPanelSurface panel, string label, ConfigEntry<float> entry, string format, string unit)
        {
            var range = (AcceptableValueRange<float>)entry.Description.AcceptableValues;
            entry.Value = panel.Slider(label, entry.Value, range.MinValue, range.MaxValue, format, unit);
            panel.Hint(entry);
        }

        private static void DrawStepped(IPanelSurface panel, string label, ConfigEntry<float> entry, float scale, float step, string format, string unit)
        {
            var range = (AcceptableValueRange<float>)entry.Description.AcceptableValues;
            float shown = panel.Slider(label, entry.Value / scale, range.MinValue / scale, range.MaxValue / scale, format, unit, step);
            entry.Value = Mathf.Round(shown / step) * step * scale;
            panel.Hint(entry);
        }

        private static void DrawWhole(IPanelSurface panel, string label, ConfigEntry<int> entry)
        {
            var range = (AcceptableValueRange<int>)entry.Description.AcceptableValues;
            entry.Value = Mathf.RoundToInt(panel.Slider(label, entry.Value, range.MinValue, range.MaxValue, "F0", string.Empty, UnitStep));
            panel.Hint(entry);
        }

        private static string SetupStatus => AutoRefController.WaitingForMaster ? WaitingForMaster : WaitingForTeams;

        private static string PhaseText(Match match) => match.Phase switch
        {
            MatchPhase.Positioning => "Getting into position",
            MatchPhase.HeadStart => "Head start: runners run",
            MatchPhase.Live => "Live: taggers tag",
            MatchPhase.Paused => match.GraceRemaining > 0f ? $"Paused: waiting for players to rejoin, {Countdown(match.GraceRemaining)} left" : "Paused",
            MatchPhase.NeedMaster => "Waiting for master: everyone leave and rejoin",
            MatchPhase.MatchOver => match.Winner is TeamSide winner ? $"Match over: {TeamTitle(match, winner)} wins" : "Match over: nobody left",
            _ => "Stopped"
        };

        private static string ScoreText(Match match) =>
            $"{TeamTitle(match, TeamSide.A)} {match.ScoreA} : {match.ScoreB} {TeamTitle(match, TeamSide.B)}";

        private static bool InHalf(Match match) =>
            match.Phase == MatchPhase.Positioning || match.Phase == MatchPhase.HeadStart || match.Phase == MatchPhase.Live;

        private static bool IsHeld(Match match) => match.Phase == MatchPhase.Paused && match.GraceRemaining <= 0f;

        private static string SignedClock(float seconds) => seconds < 0f ? "-" + Countdown(-seconds) : DisplayFormat.Clock(seconds);

        private static string Countdown(float seconds) => DisplayFormat.Clock(Mathf.Ceil(seconds));

        private static string TeamTitle(Match match, TeamSide side) => Capitalized(match.TeamName(side));

        private static string Capitalized(string name) => name.Length == 0 ? name : char.ToUpperInvariant(name[0]) + name.Substring(1);

        private static string Names(IEnumerable<Contestant> players) => string.Join(NameSeparator, players.Select(player => player.Name));
    }
}
