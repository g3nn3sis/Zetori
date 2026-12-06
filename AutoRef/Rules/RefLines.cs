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

        private const int SecondsPerMinute = 60;

        public static string CountDown(int number) => number.ToString();

        public static string Roles(string runners, string taggers) => $"{runners} team runs, {taggers} team tags";

        public static string GoToTable(string name) => $"{name}, go to the table";

        public static string GoToConcrete(string name) => $"{name}, go to the concrete";

        public static string JoinedLate(string name) => $"{name}, the match has already started, please leave";

        public static string FalseStart(string name, string team, int warnings, int allowed) => $"False start, {name}. Warning {warnings} of {allowed} for {team} team";

        public static string TooManyWarnings(string team) => $"{team} team has too many warnings";

        public static string RanFor(string team, float seconds) => $"{team} team ran for {Duration(seconds)}";

        public static string Replay(int round, float tieWindow) => $"Times within {Seconds(tieWindow)}, round {round} is replayed";

        public static string HalfRestarted() => "The referee restarts the half";

        public static string HalfEnded() => "The referee ends the half";

        public static string ScoreCorrected() => "Score corrected";

        public static string UnevenTeams(string teamA, int playersA, string teamB, int playersB) =>
            $"Teams are uneven, {teamA} has {Players(playersA)} and {teamB} has {Players(playersB)}. Even out the teams to start";

        public static string RoundUndone(int round) => $"Round {round} result undone, the round is played again";

        public static string RoundWinner(string team, int round) => $"{team} team wins round {round}";

        public static string Score(string leader, int leaderScore, string trailer, int trailerScore) => $"{leaderScore} to {leader}, {trailerScore} to {trailer}";

        public static string Winning(string team) => $"{team} is winning";

        public static string Tied() => "The match is tied";

        public static string MatchWinner(string team) => $"{team} team wins the match";

        public static string Forfeit(string team) => $"{team} team wins by forfeit";

        public static string NobodyLeft() => "No players left, the match is over";

        public static string Left(string name, float graceSeconds) => $"{name} left, {Duration(graceSeconds)} to rejoin";

        public static string GraceLeft(float seconds) => $"{Duration(seconds)} left to rejoin";

        public static string ShortHanded() => "Grace period over, playing short-handed";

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
