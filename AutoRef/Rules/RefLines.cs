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

        private const int SecondsPerMinute = 60;
        private const int TenthsPerSecond = 10;
        private const int TenthsPerMinute = SecondsPerMinute * TenthsPerSecond;
        private const string TenthsFormat = "0.#";

        public static string Roles(string runners, string taggers) => $"{runners} team runs, {taggers} team tags";

        public static string GoToTable(string name) => $"{name}, go to the table";

        public static string GoToSlab(string name) => $"{name}, go to the slab";

        public static string FalseStart(string name) => $"False start, {name}";

        public static string RanFor(string team, float seconds) => $"{team} team ran for {HalfTime(seconds)}";

        public static string Replay(int round) => $"Times within two seconds, round {round} is replayed";

        public static string RoundWinner(string team, int round) => $"{team} team wins round {round}";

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

        private static string HalfTime(float seconds)
        {
            var tenths = Math.Max(0, (int)Math.Round(seconds * (double)TenthsPerSecond, MidpointRounding.AwayFromZero));
            var minutes = tenths / TenthsPerMinute;
            var remainder = tenths % TenthsPerMinute;
            if (minutes == 0)
                return Tenths(remainder);

            return remainder == 0 ? Count(minutes, "minute") : $"{Count(minutes, "minute")} {Tenths(remainder)}";
        }

        private static string Tenths(int tenths)
        {
            if (tenths == TenthsPerSecond)
                return Count(1, "second");

            var seconds = ((double)tenths / TenthsPerSecond).ToString(TenthsFormat, CultureInfo.InvariantCulture);
            return $"{seconds} seconds";
        }

        private static string Count(int amount, string unit) => amount == 1 ? $"1 {unit}" : $"{amount} {unit}s";
    }
}
