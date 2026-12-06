// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;
using System.Collections.Generic;
using System.Linq;

namespace Zetori.AutoRef.Rules
{
    internal static class TeamDetector
    {
        private const string NeedTwoTeams = "Need two colours with at least two players each, or just two players for a 1v1.";
        private const string TooManyTeams = "More than two team colours: give extra players another colour.";

        public static TeamDetection Detect(IReadOnlyList<Contestant> players, float tolerance)
        {
            var groups = Group(players, tolerance);
            var isDuel = players.Count == 2 && groups.Count == 2;
            var smallestTeam = isDuel ? 1 : 2;
            var teams = groups.Where(g => g.Count >= smallestTeam).OrderBy(g => ColorNames.Of(ColorOf(g)), StringComparer.Ordinal).ToList();
            var unassigned = players.Where(player => groups.Any(g => g.Count < smallestTeam && g.Contains(player))).ToList();

            if (teams.Count != 2)
                return Failure(teams.Count < 2 ? NeedTwoTeams : TooManyTeams, unassigned);

            var colorA = ColorOf(teams[0]);
            var colorB = ColorOf(teams[1]);
            var nameA = ColorNames.Of(colorA);
            if (nameA == ColorNames.Of(colorB))
                return Failure(SameColourName(nameA), unassigned);

            if (teams[0].Count != teams[1].Count)
                return Uneven(teams[0], teams[1], unassigned, colorA, colorB);

            return new TeamDetection(string.Empty, string.Empty, teams[0], teams[1], unassigned, colorA, colorB);
        }

        private static List<List<Contestant>> Group(IReadOnlyList<Contestant> players, float tolerance)
        {
            var groups = new List<List<Contestant>>();
            foreach (var player in players)
            {
                var merged = new List<Contestant> { player };
                foreach (var near in groups.FindAll(g => g.Exists(member => member.Color.DistanceTo(player.Color) <= tolerance)))
                {
                    merged.AddRange(near);
                    groups.Remove(near);
                }

                groups.Add(merged);
            }

            return groups.Select(g => players.Where(g.Contains).ToList()).ToList();
        }

        private static RefColor ColorOf(IReadOnlyList<Contestant> team) => RefColor.Average(team.Select(player => player.Color).ToList());

        private static string SameColourName(string name) => $"Both teams read as {name}. Ask one team to change colour.";

        private static TeamDetection Uneven(IReadOnlyList<Contestant> a, IReadOnlyList<Contestant> b, IReadOnlyList<Contestant> unassigned, RefColor colorA, RefColor colorB)
        {
            var line = RefLines.UnevenTeams(ColorNames.Of(colorA), a.Count, ColorNames.Of(colorB), b.Count);
            return new TeamDetection(line, line, a, b, unassigned, colorA, colorB);
        }

        private static TeamDetection Failure(string problem, IReadOnlyList<Contestant> unassigned)
        {
            return new TeamDetection(problem, RefLines.ChooseTeamColors, new List<Contestant>(), new List<Contestant>(), unassigned, default, default);
        }
    }
}
