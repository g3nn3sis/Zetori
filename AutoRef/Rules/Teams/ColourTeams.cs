// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;
using System.Collections.Generic;
using System.Linq;
using Zetori.AutoRef.Rules.Colors;

namespace Zetori.AutoRef.Rules.Teams
{
    internal static class ColourTeams
    {
        public const string NeedTwoTeams = "Need two colours with at least two players each, or just two players for a 1v1.";
        public const string TooManyTeams = "More than two team colours: give extra players another colour.";

        private const int SmallestTeam = 2;

        public static TeamSplit Split(IReadOnlyList<Contestant> free, float tolerance, IReadOnlyList<Contestant> pinnedA, IReadOnlyList<Contestant> pinnedB)
        {
            var groups = Group(free, tolerance);
            var teams = Teams(groups, 2);
            if (teams.Count == 2)
            {
                var (first, second) = Ordered(teams, pinnedA, pinnedB);
                return new TeamSplit(first, second, Outside(free, teams));
            }

            if (pinnedA.Count > 0 && pinnedB.Count > 0)
                return Anchored(free, tolerance, ColorOf(pinnedA), ColorOf(pinnedB));

            var single = Teams(groups, 1);
            if ((pinnedA.Count > 0 || pinnedB.Count > 0) && single.Count == 1)
            {
                return pinnedA.Count > 0
                    ? new TeamSplit(Array.Empty<Contestant>(), single[0], Outside(free, single))
                    : new TeamSplit(single[0], Array.Empty<Contestant>(), Outside(free, single));
            }

            return TeamSplit.Failed(teams.Count < 2 ? NeedTwoTeams : TooManyTeams, RefLines.ChooseTeamColors, Outside(free, teams));
        }

        public static RefColor ColorOf(IReadOnlyList<Contestant> team) => RefColor.Average(team.Select(player => player.Color).ToList());

        private static List<List<Contestant>> Teams(List<List<Contestant>> groups, int slots) =>
            (groups.Count == slots ? groups : groups.Where(group => group.Count >= SmallestTeam))
                .OrderBy(group => ColorNames.Of(ColorOf(group)), StringComparer.Ordinal)
                .ToList();

        private static (List<Contestant> A, List<Contestant> B) Ordered(List<List<Contestant>> teams, IReadOnlyList<Contestant> pinnedA, IReadOnlyList<Contestant> pinnedB)
        {
            var straight = Mismatch(teams[0], pinnedA) + Mismatch(teams[1], pinnedB);
            var swapped = Mismatch(teams[1], pinnedA) + Mismatch(teams[0], pinnedB);
            return swapped < straight ? (teams[1], teams[0]) : (teams[0], teams[1]);
        }

        private static float Mismatch(IReadOnlyList<Contestant> team, IReadOnlyList<Contestant> pinned) =>
            pinned.Count > 0 ? ColorOf(team).DistanceTo(ColorOf(pinned)) : 0f;

        private static List<Contestant> Outside(IReadOnlyList<Contestant> free, List<List<Contestant>> teams) =>
            free.Where(player => !teams.Any(team => team.Contains(player))).ToList();

        private static TeamSplit Anchored(IReadOnlyList<Contestant> free, float tolerance, RefColor colorA, RefColor colorB)
        {
            var a = new List<Contestant>();
            var b = new List<Contestant>();
            var unassigned = new List<Contestant>();
            foreach (var player in free)
            {
                var toA = player.Color.DistanceTo(colorA);
                var toB = player.Color.DistanceTo(colorB);
                if (Math.Min(toA, toB) > tolerance)
                    unassigned.Add(player);
                else if (toA <= toB)
                    a.Add(player);
                else
                    b.Add(player);
            }

            return new TeamSplit(a, b, unassigned);
        }

        private static List<List<Contestant>> Group(IReadOnlyList<Contestant> players, float tolerance)
        {
            var groups = new List<List<Contestant>>();
            foreach (var player in players)
            {
                var merged = new List<Contestant> { player };
                foreach (var near in groups.FindAll(group => group.Exists(member => member.Color.DistanceTo(player.Color) <= tolerance)))
                {
                    merged.AddRange(near);
                    groups.Remove(near);
                }

                groups.Add(merged);
            }

            return groups.Select(group => players.Where(group.Contains).ToList()).ToList();
        }
    }
}
