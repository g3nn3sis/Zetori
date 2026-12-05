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
        private const int UnitStep = 1;
        private const string NameSeparator = ", ";
        private const string ReadyToStart = "Ready to start a match.";
        private const string NoMatch = "No match yet.";
        private const string NoMap = "No map loaded.";
        private const string TeamsLocked = "Teams are locked until the match ends.";
        private const string RulesLocked = "Match rules are locked until the match ends.";
        private const string TeamATitle = "Team A";
        private const string TeamBTitle = "Team B";

        internal static void DrawLauncher(IPanelSurface panel)
        {
            panel.Label(LauncherStatus());
            panel.Button("Start AutoRef", OpenMatchPanel);
            panel.Hint("Open the AutoRef match panel.");
            if (!AutoRefController.IsRunning) return;
            panel.Button("Stop AutoRef", AutoRefController.StopMatch);
            panel.Hint("End the match now and hand tagging back.");
        }

        internal static void DrawMatch(IPanelSurface panel)
        {
            DrawTeams(panel);
            DrawZones(panel);
            DrawRules(panel);
            DrawLive(panel);
            DrawControls(panel);
        }

        private static string LauncherStatus()
        {
            Match? match = AutoRefController.Current;
            if (AutoRefController.IsRunning && match != null) return $"{PhaseText(match)}. {ScoreText(match)}";
            return AutoRefController.Blocker ?? ReadyToStart;
        }

        private static void DrawTeams(IPanelSurface panel)
        {
            bool running = AutoRefController.IsRunning;
            if (running) panel.Label(TeamsLocked);
            else DrawDetection(panel, AutoRefController.Preview);
            bool teamAFirst = panel.Toggle("Runs First", AutoRefController.FirstRunner == TeamSide.A, RunsFirstName(TeamSide.A), RunsFirstName(TeamSide.B), !running);
            AutoRefController.FirstRunner = teamAFirst ? TeamSide.A : TeamSide.B;
            panel.Hint("Which team runs in the first half of round one.");
        }

        private static void DrawDetection(IPanelSurface panel, TeamDetection teams)
        {
            DrawTeam(panel, TeamATitle, teams.ColorA, teams.A);
            DrawTeam(panel, TeamBTitle, teams.ColorB, teams.B);
            if (teams.Unassigned.Count > 0) panel.Label($"Unassigned: {Names(teams.Unassigned)}");
            if (!teams.Ready) panel.Label(teams.Problem);
        }

        private static void DrawTeam(IPanelSurface panel, string title, RefColor color, IReadOnlyList<Contestant> players)
        {
            if (players.Count == 0) return;
            panel.Label($"{title}: {Capitalized(ColorNames.Of(color))}");
            panel.ColorSwatch(new Color(color.R, color.G, color.B));
            panel.Label(Names(players));
        }

        private static string RunsFirstName(TeamSide side)
        {
            Match? match = AutoRefController.Current;
            if (AutoRefController.IsRunning && match != null) return TeamTitle(match, side);
            TeamDetection teams = AutoRefController.Preview;
            if (!teams.Ready) return side == TeamSide.A ? TeamATitle : TeamBTitle;
            return Capitalized(ColorNames.Of(side == TeamSide.A ? teams.ColorA : teams.ColorB));
        }

        private static void DrawZones(IPanelSurface panel)
        {
            string? map = ZoneStore.CurrentMap;
            MapZones zones = ZoneStore.Current;
            panel.Label(map == null ? NoMap : $"Map: {map}");
            panel.Label($"Tagger Zone: {ZoneState(zones.Tagger.HasValue)}   Runner Zone: {ZoneState(zones.Runner.HasValue)}");
            bool running = AutoRefController.IsRunning;
            bool settable = map != null && !running;
            panel.HorizontalArea(() =>
            {
                panel.Button("Set Tagger Zone Here", ZoneStore.SetTaggerHere, settable);
                panel.Hint("Save where you stand as this map's Tagger Zone: the table under the gazebo.");
                panel.Button("Set Runner Zone Here", ZoneStore.SetRunnerHere, settable);
                panel.Hint("Save where you stand as this map's Runner Zone: the middle of the concrete slab.");
            });
            DrawRadius(panel, "Tagger Radius", CasterConfig.AutoRefTaggerRadius, ZoneStore.ResizeTagger, !running);
            DrawRadius(panel, "Runner Radius", CasterConfig.AutoRefRunnerRadius, ZoneStore.ResizeRunner, !running);
        }

        private static void DrawRules(IPanelSurface panel)
        {
            bool editable = !AutoRefController.IsRunning;
            if (!editable) panel.Label(RulesLocked);
            DrawStepped(panel, "Timecap", CasterConfig.AutoRefTimecap, WholeSecond, WholeSecond, "F0", " s", editable);
            DrawStepped(panel, "Head Start", CasterConfig.AutoRefHeadStart, WholeSecond, WholeSecond, "F0", " s", editable);
            DrawStepped(panel, "Grace Period", CasterConfig.AutoRefGrace, SecondsPerMinute, HalfMinute, "F1", " min", editable);
            DrawChoice(panel, "Best Of", CasterConfig.AutoRefBestOf, editable);
            DrawRange(panel, "Color Tolerance", CasterConfig.AutoRefColorTolerance, "F2", string.Empty);
            CasterConfig.AutoRefSpeech.Value = panel.Toggle("Speech", CasterConfig.AutoRefSpeech.Value);
            panel.Hint(CasterConfig.AutoRefSpeech);
            DrawWhole(panel, "Voice Rate", CasterConfig.AutoRefVoiceRate);
            DrawRange(panel, "Volume", CasterConfig.AutoRefVolume, "P0", string.Empty);
            panel.Button("Test Voice", AutoRefController.TestVoice);
            panel.Hint("Say a test line so you can check everyone hears AutoRef.");
        }

        private static void DrawLive(IPanelSurface panel)
        {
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
                panel.Hint("Lock the teams and start round one.");
                panel.Button("Pause", AutoRefController.PauseMatch, running && !held);
                panel.Hint("Hold the match. The half in play starts again from positions when you resume.");
                panel.Button("Resume", AutoRefController.ResumeMatch, resumable);
                panel.Hint("Carry on after a pause, starting the half again from positions.");
                panel.Button("Stop", AutoRefController.StopMatch, running);
                panel.Hint("End the match now and hand tagging back.");
                panel.Button("Close", CloseMatchPanel);
                panel.Hint("Hide this panel. A running match carries on.");
            });
        }

        private static void DrawRange(IPanelSurface panel, string label, ConfigEntry<float> entry, string format, string unit, bool interactable = true)
        {
            var range = (AcceptableValueRange<float>)entry.Description.AcceptableValues;
            entry.Value = panel.Slider(label, entry.Value, range.MinValue, range.MaxValue, format, unit, 0f, interactable);
            panel.Hint(entry);
        }

        private static void DrawRadius(IPanelSurface panel, string label, ConfigEntry<float> entry, Action<float> resizeZone, bool interactable)
        {
            float before = entry.Value;
            DrawRange(panel, label, entry, "F1", " m", interactable);
            if (entry.Value != before) resizeZone(entry.Value);
        }

        private static void DrawStepped(IPanelSurface panel, string label, ConfigEntry<float> entry, float scale, float step, string format, string unit, bool interactable)
        {
            var range = (AcceptableValueRange<float>)entry.Description.AcceptableValues;
            float shown = panel.Slider(label, entry.Value / scale, range.MinValue / scale, range.MaxValue / scale, format, unit, step, interactable);
            entry.Value = Mathf.Round(shown / step) * step * scale;
            panel.Hint(entry);
        }

        private static void DrawChoice(IPanelSurface panel, string label, ConfigEntry<int> entry, bool interactable)
        {
            int[] choices = ((AcceptableValueList<int>)entry.Description.AcceptableValues).AcceptableValues;
            float picked = panel.Slider(label, entry.Value, Mathf.Min(choices), Mathf.Max(choices), "F0", string.Empty, SmallestGap(choices), interactable);
            entry.Value = Nearest(choices, picked);
            panel.Hint(entry);
        }

        private static void DrawWhole(IPanelSurface panel, string label, ConfigEntry<int> entry)
        {
            var range = (AcceptableValueRange<int>)entry.Description.AcceptableValues;
            entry.Value = Mathf.RoundToInt(panel.Slider(label, entry.Value, range.MinValue, range.MaxValue, "F0", string.Empty, UnitStep));
            panel.Hint(entry);
        }

        private static int SmallestGap(int[] choices)
        {
            int gap = int.MaxValue;
            foreach (int lower in choices)
                foreach (int higher in choices)
                    if (lower < higher) gap = Math.Min(gap, higher - lower);
            return gap == int.MaxValue ? UnitStep : gap;
        }

        private static int Nearest(int[] choices, float value)
        {
            int nearest = choices[0];
            foreach (int choice in choices)
                if (Mathf.Abs(choice - value) < Mathf.Abs(nearest - value)) nearest = choice;
            return nearest;
        }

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

        private static string ZoneState(bool set) => set ? "set" : "not set";

        private static string TeamTitle(Match match, TeamSide side) => Capitalized(match.TeamName(side));

        private static string Capitalized(string name) => name.Length == 0 ? name : char.ToUpperInvariant(name[0]) + name.Substring(1);

        private static string Names(IEnumerable<Contestant> players) => string.Join(NameSeparator, players.Select(player => player.Name));

        private static void OpenMatchPanel() => PanelVisibility.Show(PanelId.AutoRefMatch);

        private static void CloseMatchPanel() => PanelVisibility.Hide(PanelId.AutoRefMatch);
    }
}
