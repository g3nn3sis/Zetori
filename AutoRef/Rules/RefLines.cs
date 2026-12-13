// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;
using System.Globalization;

namespace Zetori.AutoRef.Rules
{
    internal static class RefLines
    {
        public const string RunnersRun = "Runners Run";
        public const string TaggersTag = "Taggers Tag";
        public const string Timecap = "Timecap";
        public const string ChooseTeamColors = "Please get into distinct color codes for your teams. Everyone on the same team should use the same color code, and each team must use a different color.";
        public const string PickingTeams = "The referee is picking the teams, please wait";
        public const string WaitingForPlayers = "Waiting for more players to join before picking teams";
        public const string FalseStartReason = "False start";
        public const string RefereeWarningReason = "Referee warning";

        private const int SecondsPerMinute = 60;

        public static string CountDown(int number) => number.ToString();

        public static string Roles(string runners, string taggers) => $"{runners} team runs, {taggers} team tags";

        public static string GoToTable(string name) => $"{name}, go to the table";

        public static string GoToConcrete(string name) => $"{name}, go to the concrete";

        public static string JoinedLate(string name) => $"{name}, the match has already started, please leave";

        public static string TeamWarning(string reason, string name, string team, int warnings, int allowed) => $"{reason}, {name}. Warning {warnings} of {allowed} for {team} team";

        public static string PlayerWarning(string reason, string name, int warnings, int allowed) => $"{reason}, {name}. Warning {warnings} of {allowed}";

        public static string Noted(string reason, string name) => $"{reason}, {name}";

        public static string TagDistance(string reason, float distance) => $"{reason} from {distance.ToString("0.0", CultureInfo.InvariantCulture)} units";

        public static string PlayerBlocked(string reason, string name) => $"{reason}, {name} is blocked";

        public static string TooManyWarnings(string team) => $"{team} team has too many warnings";

        public static string PlayerTooManyWarnings(string name) => $"{name} has too many warnings";

        public static string PenaltyRound(string team) => $"Penalty round to {team} team";

        public static string SitsOut(string name) => $"{name} sits out the rest of the match";

        public static string SitsOutHalf(string name) => $"{name} sits out the rest of this half";

        public static string BackIn(string name) => $"{name} is back in";

        public static string NobodyLeftThisHalf(string team) => $"{team} team has nobody left this half";

        public static string TimePenalty(string team, float seconds) => $"{Seconds(seconds)} off {team} team's run";

        public static string AfterPenalties(string team, float seconds) => $"{team} team's time after penalties is {Duration(seconds)}";

        public static string PlayerReturns(string name) => $"{name} may play again from the next half";

        public static string WarningRevoked(string name) => $"Warning taken back from {name}";

        public static string RanFor(string team, float seconds) => $"{team} team ran for {Duration(seconds)}";

        public static string Replay(int round, float tieWindow) => $"Times within {Seconds(tieWindow)}, round {round} is replayed";

        public static string HalfRestarted() => "The referee restarts the half";

        public static string HalfEnded() => "The referee ends the half";

        public static string ScoreCorrected() => "Score corrected";

        public static string UnevenTeams(string teamA, int playersA, string teamB, int playersB) =>
            $"Teams are uneven, {teamA} has {Players(playersA)} and {teamB} has {Players(playersB)}. Even out the teams to start";

        public static string PlayersHere(int playing, int needed) => $"Waiting for players, {playing} of {needed} are here.";

        public static string WrongTeamSize(string team, int players, int wanted) =>
            $"{team} team has {Players(players)} but plays with {Players(wanted)}. Fix the teams to start";

        public static string RoundUndone(int round) => $"Round {round} result undone, the round is played again";

        public static string RoundWinner(string team, int round) => $"{team} team wins round {round}";

        public static string Score(string leader, int leaderScore, string trailer, int trailerScore) => $"{leaderScore} to {leader}, {trailerScore} to {trailer}";

        public static string Winning(string team) => $"{team} is winning";

        public static string Tied() => "The match is tied";

        public static string MatchWinner(string team) => $"{team} team wins the match";

        public static string Forfeit(string team) => $"{team} team wins by forfeit";

        public static string Forfeited(string team, string reason) => reason.Length == 0 ? $"{team} team forfeits" : $"{team} team forfeits, {reason}";

        public static string NobodyLeft() => "No players left, the match is over";

        public static string Left(string name, float graceSeconds) => $"{name} left, {Duration(graceSeconds)} to rejoin";

        public static string GraceLeft(float seconds) => $"{Duration(seconds)} left to rejoin";

        public static string ShortHanded() => "Grace period over, playing short-handed";

        public static string SubIn(string incoming, string outgoing, string team) => $"{incoming} subs in for {outgoing}, {team} team";

        public static string SubNextHalf(string incoming, string outgoing) => $"{incoming} subs in for {outgoing} next half";

        public static string SubOff(string incoming, string outgoing) => $"{incoming} will not sub in for {outgoing}";

        public static string RejoinForMaster() => "Everyone leave and rejoin the room so the referee can control tagging";

        private static string Duration(float seconds)
        {
            var whole = Math.Max(0, (int)Math.Floor(seconds));
            var minutes = whole / SecondsPerMinute;
            var remainder = whole % SecondsPerMinute;
            if (minutes == 0)
                return Count(remainder, "second");

            return remainder == 0 ? Count(minutes, "minute") : $"{Count(minutes, "minute")} {Count(remainder, "second")}";
        }

        private static string Players(int count) => Count(count, "player");

        private static string Seconds(float seconds) =>
            seconds == Math.Floor(seconds) ? Duration(seconds) : $"{seconds.ToString("0.#", CultureInfo.InvariantCulture)} seconds";

        private static string Count(int amount, string unit) => amount == 1 ? $"1 {unit}" : $"{amount} {unit}s";
    }
}
