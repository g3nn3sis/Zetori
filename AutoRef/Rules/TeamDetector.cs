// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Collections.Generic;

namespace Zetori.AutoRef.Rules
{
    internal static class TeamDetector
    {
        private const string NeedTwoTeams = "Need two colours with at least two players each, or just two players for a 1v1.";
        private const string TooManyTeams = "More than two team colours: give extra players another colour.";

        public static TeamDetection Detect(IReadOnlyList<Contestant> players, float tolerance)
        {
            var groups = new List<List<Contestant>>();
            foreach (var player in players)
            {
                var group = groups.Find(g => g[0].Color.DistanceTo(player.Color) <= tolerance);
                if (group == null)
                {
                    group = new List<Contestant>();
                    groups.Add(group);
                }

                group.Add(player);
            }

            var isDuel = players.Count == 2 && groups.Count == 2;
            var smallestTeam = isDuel ? 1 : 2;
            var teams = groups.FindAll(g => g.Count >= smallestTeam);
            var unassigned = new List<Contestant>();
            foreach (var group in groups)
            {
                if (group.Count < smallestTeam)
                    unassigned.AddRange(group);
            }

            if (teams.Count != 2)
                return Failure(teams.Count < 2 ? NeedTwoTeams : TooManyTeams, unassigned);

            var colorA = teams[0][0].Color;
            var colorB = teams[1][0].Color;
            var nameA = ColorNames.Of(colorA);
            if (nameA == ColorNames.Of(colorB))
                return Failure(SameColourName(nameA), unassigned);

            return new TeamDetection(string.Empty, teams[0], teams[1], unassigned, colorA, colorB);
        }

        private static string SameColourName(string name) => $"Both teams read as {name}. Ask one team to change colour.";

        private static TeamDetection Failure(string problem, IReadOnlyList<Contestant> unassigned)
        {
            return new TeamDetection(problem, new List<Contestant>(), new List<Contestant>(), unassigned, default, default);
        }
    }
}
