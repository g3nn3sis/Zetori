// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Runtime.CompilerServices;
using UnityEngine;
using Zetori.Base.Config;
using Zetori.AutoRef;
using Zetori.AutoRef.Rules;
using Zetori.AutoRef.Rules.Rounds;
using Zetori.AutoRef.Rules.Teams;
using Zetori.AutoRef.Rules.Warnings;

namespace Zetori.UI.Panels.AutoRef
{
    internal static class AutoRefPanel
    {
        private const int UnitStep = 1;
        private const int PlayersPerRow = 2;
        private const int RowsPerWarning = 2;
        private const float WarningListHeight = 200f;
        private const string ReadyToStart = "Ready to start a match.";
        private const string NoMatch = "No match yet.";
        private const string NoWarnings = "No warnings yet.";
        private const string WaitingForTeams = "Waiting for the teams to be ready. Reminding players every 20 seconds.";
        private const string WaitingForMaster = "Waiting for master: asking everyone to leave and rejoin every 20 seconds. Teams are checked once you are master.";
        private const string PrivateRoomOnly = "AutoRef only works in a private room.";
        private const string WarnHint = "Give this player a referee warning. It counts and is penalised like any other warning.";
        private const string ReturnHint = "Let this player back into the match after sitting out.";
        private const string TakeBackHint = "Take this warning back. It no longer counts towards the limit.";
        private const string SubInHint = "Bring this player into the match. Pick who they replace next.";
        private const string SubForHint = "Swap this player out. During a chase the swap waits for the next half.";
        private const string StopPickingHint = "Stop picking a sub.";
        private const string CancelSubHint = "Call off this sub before the next half starts.";
        private const string StartHint = "Ask everyone to leave and rejoin until you are master, then remind players every 20 seconds until the teams are ready, then lock the teams and start round one.";
        private const string PauseHint = "Hold the match. The half in play starts again from positions when you resume.";
        private const string ResumeHint = "Carry on after a pause, starting the half again from positions.";
        private const string StopHint = "Cancel team setup or end the match now and hand tagging back.";
        private const string NewScrimHint = "End any match and clear teams, picks, team names, rounds, scores, warnings and the scoreboard for a new scrim.";
        private const string SimpleNext = "Next: check the teams in AutoRef Teams, then press Start Match in AutoRef Match.";
        private const string SimpleSteps = "Check the teams below, then press Start Match. Players are asked to rejoin if AutoRef needs master.";
        private const float SecondsPerMinute = 60f;

        private static Vector2 warningScroll;
        private static readonly ConditionalWeakTable<IPanelSurface, SubPick> subPicks = new ConditionalWeakTable<IPanelSurface, SubPick>();

        internal static void DrawLauncher(IPanelSurface panel)
        {
            panel.Label(LauncherStatus());
            if (AutoRefController.Enabled)
            {
                if (!CasterConfig.AdvancedMode.Value && !AutoRefController.IsRunning) panel.Label(SimpleNext);
                panel.Button("Disable AutoRef", AutoRefController.Disable);
                panel.Hint("Turn AutoRef off: end any match, hand tagging back and close the AutoRef panels.");
                return;
            }
            if (!AutoRefController.CanEnable) panel.Label(PrivateRoomOnly);
            panel.Button("Enable AutoRef", AutoRefController.Enable, AutoRefController.CanEnable);
            panel.Hint("Turn AutoRef on and open its Match, Teams, Rules and Flags & Warnings panels. Only works in a private room; joining a public room turns it off.");
        }

        internal static void DrawMatch(IPanelSurface panel)
        {
            if (!CasterConfig.AdvancedMode.Value)
            {
                DrawSimpleMatch(panel);
                return;
            }
            DrawLive(panel);
            DrawControls(panel);
            AutoRefSpeakControls.Draw(panel);
            Match? match = AutoRefController.Current;
            if (match != null)
            {
                if (AutoRefController.IsRunning && match.CanForfeit) AutoRefForfeitControls.Draw(panel, match);
                DrawCorrections(panel, match, AutoRefController.IsRunning);
                DrawWarnings(panel, match);
                if (AutoRefController.IsRunning) DrawSubs(panel, match);
            }
            DrawNewScrim(panel);
        }

        private static void DrawSimpleMatch(IPanelSurface panel)
        {
            Match? match = AutoRefController.Current;
            if (AutoRefController.WaitingForTeams)
            {
                DrawLive(panel);
                DrawStop(panel, true);
            }
            else if (AutoRefController.IsRunning && match != null) DrawSimpleRunning(panel, match);
            else DrawSimpleSetup(panel, match);
            AutoRefSpeakControls.Draw(panel);
        }

        private static void DrawSimpleSetup(IPanelSurface panel, Match? match)
        {
            if (match != null)
            {
                DrawLive(panel);
                if (panel.Fold("Fix A Mistake")) panel.Indented(() => DrawCorrections(panel, match, false));
                if (panel.Fold("Warnings")) panel.Indented(() => DrawWarnings(panel, match));
            }
            panel.Label(SimpleSteps);
            panel.Label(TeamsLine(AutoRefController.Preview));
            panel.Label($"First to {CasterConfig.AutoRefFirstTo.Value} rounds, turns up to {CasterConfig.AutoRefTimecap.Value / SecondsPerMinute:0.#} min.");
            string? blocker = AutoRefController.Blocker;
            if (blocker != null) panel.Label(blocker);
            panel.Button("Start Match", AutoRefController.StartMatch, blocker == null);
            panel.Hint(StartHint);
            if (match != null) DrawNewScrim(panel);
        }

        private static string TeamsLine(TeamDetection teams) => teams.Ready
            ? $"{AutoRefControls.SideTitle(TeamSide.A)}: {AutoRefControls.Names(teams.A)}   against   {AutoRefControls.SideTitle(TeamSide.B)}: {AutoRefControls.Names(teams.B)}"
            : teams.Problem;

        private static void DrawSimpleRunning(IPanelSurface panel, Match match)
        {
            DrawLive(panel);
            bool held = IsHeld(match);
            bool resumable = held || match.Phase == MatchPhase.NeedMaster;
            using (panel.Row())
            {
                panel.Button(resumable ? "Resume" : "Pause", resumable ? AutoRefController.ResumeMatch : AutoRefController.PauseMatch);
                panel.Hint(resumable ? ResumeHint : PauseHint);
                DrawStop(panel, true);
            }
            if (panel.Fold("Fix A Mistake")) panel.Indented(() => DrawCorrections(panel, match, true));
            if (panel.Fold("Warnings")) panel.Indented(() => DrawWarnings(panel, match));
            if (panel.Fold("Substitutions")) panel.Indented(() => DrawSubs(panel, match));
            if (match.CanForfeit) AutoRefForfeitControls.Draw(panel, match);
        }

        private static void DrawStop(IPanelSurface panel, bool running)
        {
            panel.Button("Stop", () => ConfirmStop(panel), running);
            panel.Hint(StopHint);
        }

        private static void DrawNewScrim(IPanelSurface panel)
        {
            panel.Button("New Scrim", () => panel.Confirm("New Scrim", "Any match in play ends, and teams, picks, team names, rounds, scores, warnings and the scoreboard are cleared. This can't be undone.", AutoRefController.NewScrim));
            panel.Hint(NewScrimHint);
        }

        private static string LauncherStatus()
        {
            if (AutoRefController.WaitingForTeams) return SetupStatus;
            Match? match = AutoRefController.Current;
            if (AutoRefController.IsRunning && match != null) return $"{PhaseText(match)}. {ScoreText(match)}";
            return AutoRefController.Blocker ?? ReadyToStart;
        }

        private static void DrawLive(IPanelSurface panel)
        {
            if (AutoRefController.WaitingForTeams)
            {
                panel.Label(SetupStatus);
                TeamDetection teams = AutoRefController.Preview;
                if (!teams.Ready && !AutoRefController.WaitingForMaster) panel.Label(teams.Problem);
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
            if (match.InHalf) panel.Label($"{AutoRefControls.TeamTitle(match, match.Running)} running   Clock {SignedClock(match.Clock)}");
            if (match.OutOfPlace.Count > 0) panel.Label($"Out of place: {string.Join(AutoRefControls.NameSeparator, match.OutOfPlace)}");
        }

        private static void DrawControls(IPanelSurface panel)
        {
            bool running = AutoRefController.IsRunning;
            Match? match = AutoRefController.Current;
            bool held = running && match != null && IsHeld(match);
            bool resumable = held || (running && match?.Phase == MatchPhase.NeedMaster);
            bool startable = !running && AutoRefController.Blocker == null;
            using (panel.Row())
            {
                panel.Button("Start Match", AutoRefController.StartMatch, startable);
                panel.Hint(StartHint);
                panel.Button("Pause", AutoRefController.PauseMatch, running && match != null && !held);
                panel.Hint(PauseHint);
                panel.Button("Resume", AutoRefController.ResumeMatch, resumable);
                panel.Hint(ResumeHint);
                DrawStop(panel, running);
            }
        }

        private static void ConfirmStop(IPanelSurface panel) => panel.ConfirmIf(!AutoRefController.WaitingForTeams, "Stop Match",
            "The match ends now without a winner and tagging is handed back. A stopped match can't be resumed.", AutoRefController.StopMatch);

        private static void ConfirmUndoRound(IPanelSurface panel, Match match)
        {
            int round = match.Round;
            panel.Confirm("Undo Round", "The last round's result, and any warnings and sit outs given since it began, are taken back, and that round is played again. A half in play is thrown away.", () =>
            {
                if (AutoRefController.Current == match && match.Round == round) AutoRefController.UndoRound();
            });
        }

        private static void DrawCorrections(IPanelSurface panel, Match match, bool running)
        {
            using (panel.Row())
            {
                panel.Button("Replay Half", AutoRefController.ReplayHalf, running && match.InHalf);
                panel.Hint("Throw away the half in play and start it again from positions.");
                panel.Button("End Half", AutoRefController.EndHalf, running && match.CanEndHalf);
                panel.Hint("End the half in play now and record the time on the clock.");
                panel.Button("Swap Runners", AutoRefController.SwapRunners, running && match.CanSwapRunners);
                panel.Hint("Make the other team run first this round. Only before the round's first half is finished.");
                panel.Button("Undo Round", () => ConfirmUndoRound(panel, match), match.CanUndoRound);
                panel.Hint("Take back the last round's result, even the one that ended the match, and play that round again.");
            }
            DrawScoreCorrection(panel, match, TeamSide.A, running);
            DrawScoreCorrection(panel, match, TeamSide.B, running);
        }

        private static void DrawScoreCorrection(IPanelSurface panel, Match match, TeamSide side, bool running)
        {
            bool adjustable = running && match.CanAdjustScore;
            string team = AutoRefControls.TeamTitle(match, side);
            using (panel.Row())
            {
                panel.Button($"{team} -1", () => AutoRefController.AdjustScore(side, -UnitStep), adjustable);
                panel.Hint("Take a round win from this team. Taking one away never ends the match.");
                panel.Button($"{team} +1", () => AutoRefController.AdjustScore(side, UnitStep), adjustable);
                panel.Hint("Give this team a round win. If that reaches First To, they win the match.");
            }
        }

        private static void DrawWarnings(IPanelSurface panel, Match match)
        {
            panel.Label(WarningSummary(match));
            IReadOnlyList<WarningEntry> given = match.Warnings;
            if (given.Count > 0)
            {
                warningScroll = panel.ScrollArea(warningScroll, WarningListHeight, given.Sum(entry => entry.Revoked ? 1 : RowsPerWarning), () =>
                {
                    for (int i = given.Count - 1; i >= 0; i--) DrawWarning(panel, match, given[i]);
                });
            }
            bool running = AutoRefController.IsRunning;
            if (running && match.CanWarn) DrawPlayerButtons(panel, match.Roster.Where(player => !match.IsBenched(player.Key)).ToList(), "Warn", AutoRefController.IssueWarning, WarnHint);
            if (running) DrawPlayerButtons(panel, match.Roster.Where(player => match.IsBenched(player.Key)).ToList(), "Return", AutoRefController.ReturnPlayer, ReturnHint);
        }

        private static void DrawWarning(IPanelSurface panel, Match match, WarningEntry entry)
        {
            string text = $"Round {entry.Round}, {AutoRefControls.TeamTitle(match, entry.Side)}: {entry.PlayerName}, {entry.Reason}";
            if (entry.Revoked)
            {
                panel.Label($"{text} (taken back)");
                return;
            }
            panel.Label(text);
            panel.Button("Take Back", () => AutoRefController.RevokeWarning(entry.Id), AutoRefController.IsRunning);
            panel.Hint(TakeBackHint);
        }

        private static void DrawSubs(IPanelSurface panel, Match match)
        {
            IReadOnlyList<Contestant> present = AutoRefController.Players;
            string? incoming = PickedSub(panel, match, present);
            if (incoming == null)
                DrawPlayerButtons(panel, present.Where(player => CanComeIn(match, player.Key)).ToList(), "Sub in", key => PickSub(panel, match, key), SubInHint);
            else
                DrawOutgoing(panel, match, present, incoming);
            foreach (Substitution swap in match.QueuedSwaps) DrawQueuedSwap(panel, swap);
        }

        private static bool CanComeIn(Match match, string key) => match.Roster.Any(onRoster => match.CanSubstitute(key, onRoster.Key));

        private static string? PickedSub(IPanelSurface panel, Match match, IReadOnlyList<Contestant> present)
        {
            if (!subPicks.TryGetValue(panel, out SubPick pick)) return null;
            if (pick.Match == match && present.Any(player => player.Key == pick.IncomingKey) && CanComeIn(match, pick.IncomingKey)) return pick.IncomingKey;
            StopPicking(panel);
            return null;
        }

        private static void PickSub(IPanelSurface panel, Match match, string key)
        {
            StopPicking(panel);
            subPicks.Add(panel, new SubPick(match, key));
        }

        private static void DrawOutgoing(IPanelSurface panel, Match match, IReadOnlyList<Contestant> present, string incoming)
        {
            List<Contestant> candidates = match.Roster
                .Where(player => match.CanSubstitute(incoming, player.Key))
                .OrderBy(player => present.Any(here => here.Key == player.Key))
                .ToList();
            panel.Label($"Sub in {present.First(player => player.Key == incoming).Name} for:");
            DrawPlayerButtons(panel, candidates, "For", outgoing => SwapIn(panel, incoming, outgoing), SubForHint);
            panel.Button("Cancel", () => StopPicking(panel));
            panel.Hint(StopPickingHint);
        }

        private static void SwapIn(IPanelSurface panel, string incoming, string outgoing)
        {
            AutoRefController.Substitute(incoming, outgoing);
            StopPicking(panel);
        }

        private static void StopPicking(IPanelSurface panel) => subPicks.Remove(panel);

        private static void DrawQueuedSwap(IPanelSurface panel, Substitution swap)
        {
            panel.Label($"{swap.Incoming.Name} for {swap.Outgoing.Name} next half");
            panel.Button("Cancel Sub", () => AutoRefController.CancelSwap(swap.Incoming.Key));
            panel.Hint(CancelSubHint);
        }

        private static void DrawPlayerButtons(IPanelSurface panel, IReadOnlyList<Contestant> players, string verb, Action<string> act, string hint)
        {
            for (int first = 0; first < players.Count; first += PlayersPerRow)
            {
                int start = first;
                using (panel.Row())
                {
                    for (int i = start; i < Math.Min(start + PlayersPerRow, players.Count); i++)
                    {
                        Contestant player = players[i];
                        panel.Button($"{verb} {player.Name}", () => act(player.Key));
                        panel.Hint(hint);
                    }
                }
            }
        }

        private static string WarningSummary(Match match)
        {
            if (!match.CanWarn && match.Warnings.Count == 0) return NoWarnings;
            if (match.WarningScope == WarningScope.Team)
                return $"Warnings: {SideCount(match, TeamSide.A)}, {SideCount(match, TeamSide.B)}";
            List<string> warned = match.Roster
                .Select(player => (player.Name, Count: match.WarningsAgainst(match.SideOf(player.Key), player.Key)))
                .Where(player => player.Count > 0)
                .Select(player => $"{player.Name} {player.Count} of {match.WarningLimit}")
                .ToList();
            return warned.Count == 0 ? NoWarnings : $"Warnings: {string.Join(AutoRefControls.NameSeparator, warned)}";
        }

        private static string SideCount(Match match, TeamSide side) =>
            $"{AutoRefControls.TeamTitle(match, side)} {match.WarningsAgainst(side, string.Empty)} of {match.WarningLimit}";

        private static string SetupStatus => AutoRefController.WaitingForMaster ? WaitingForMaster : WaitingForTeams;

        private static string PhaseText(Match match) => match.Phase switch
        {
            MatchPhase.Positioning => "Getting into position",
            MatchPhase.HeadStart => "Head start: runners run",
            MatchPhase.Live => "Live: taggers tag",
            MatchPhase.Paused => match.GraceRemaining > 0f ? $"Paused: waiting for players to rejoin, {Countdown(match.GraceRemaining)} left" : "Paused",
            MatchPhase.NeedMaster => "Waiting for master: everyone leave and rejoin",
            MatchPhase.MatchOver => match.Winner is TeamSide winner ? $"Match over: {AutoRefControls.TeamTitle(match, winner)} wins" : "Match over: nobody left",
            _ => "Stopped"
        };

        private static string ScoreText(Match match) =>
            $"{AutoRefControls.TeamTitle(match, TeamSide.A)} {match.ScoreA} : {match.ScoreB} {AutoRefControls.TeamTitle(match, TeamSide.B)}";

        private static bool IsHeld(Match match) => match.Phase == MatchPhase.Paused && match.GraceRemaining <= 0f;

        private static string SignedClock(float seconds) => seconds < 0f ? "-" + Countdown(-seconds) : DisplayFormat.Clock(seconds);

        private static string Countdown(float seconds) => DisplayFormat.Clock(Mathf.Ceil(seconds));
    }
}
