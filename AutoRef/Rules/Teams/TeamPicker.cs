// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;
using System.Collections.Generic;
using System.Linq;
using Zetori.AutoRef.Rules.Colors;

namespace Zetori.AutoRef.Rules.Teams
{
    internal static class TeamPicker
    {
        private const string NeedPlayers = "Put at least one player on each team.";
        private const string NameSeparator = ", ";

        public static TeamDetection Pick(IReadOnlyList<Contestant> players, TeamRules rules)
        {
            var playing = players.Count(player => PinOf(rules, player) != TeamPin.Out);
            if (playing < rules.PlayersNeeded)
                return WaitingForPlayers(players, playing, rules.PlayersNeeded);

            var pinnedA = PinnedTo(players, rules, TeamPin.A);
            var pinnedB = PinnedTo(players, rules, TeamPin.B);
            var free = players.Where(player => !rules.Pins.ContainsKey(player.Key)).ToList();
            var split = rules.Source switch
            {
                TeamSource.Colour => ColourTeams.Split(free, rules.Tolerance, pinnedA, pinnedB),
                TeamSource.Conditions => ByConditions(free, rules),
                _ => TeamSplit.Unsorted(free)
            };
            var a = pinnedA.Concat(split.A).ToList();
            var b = pinnedB.Concat(split.B).ToList();
            var unassigned = players.Where(player => PinOf(rules, player) == TeamPin.Out || split.Unassigned.Contains(player)).ToList();
            var colorA = TeamColor(split.A, a);
            var colorB = TeamColor(split.B, b);

            if (split.Problem.Length > 0)
                return new TeamDetection(split.Problem, split.Reminder, a, b, unassigned, colorA, colorB);

            if (a.Count == 0 || b.Count == 0)
                return new TeamDetection(rules.Source == TeamSource.Colour ? ColourTeams.NeedTwoTeams : NeedPlayers, Reminder(rules), a, b, unassigned, colorA, colorB);

            var nameA = Named(rules.NameA, colorA);
            var nameB = Named(rules.NameB, colorB);
            if (string.Equals(nameA, nameB, StringComparison.OrdinalIgnoreCase))
                return SameNames(rules, nameA, a, b, unassigned, colorA, colorB);

            var sizeProblem = WrongSize(nameA, a.Count, rules.PlayersA) ?? WrongSize(nameB, b.Count, rules.PlayersB);
            if (sizeProblem != null)
                return new TeamDetection(sizeProblem, sizeProblem, a, b, unassigned, colorA, colorB);

            if (rules.EvenTeams && a.Count != b.Count)
            {
                var line = RefLines.UnevenTeams(nameA, a.Count, nameB, b.Count);
                return new TeamDetection(line, line, a, b, unassigned, colorA, colorB);
            }

            return new TeamDetection(string.Empty, string.Empty, a, b, unassigned, colorA, colorB);
        }

        public static string Named(string custom, RefColor color) => custom.Trim().Length > 0 ? custom.Trim() : ColorNames.Of(color);

        private static TeamDetection WaitingForPlayers(IReadOnlyList<Contestant> players, int playing, int needed) =>
            new TeamDetection(RefLines.PlayersHere(playing, needed), RefLines.WaitingForPlayers, Array.Empty<Contestant>(), Array.Empty<Contestant>(), players, default, default);

        private static string? WrongSize(string name, int players, int wanted) =>
            wanted > 0 && players != wanted ? RefLines.WrongTeamSize(name, players, wanted) : null;

        private static TeamDetection SameNames(TeamRules rules, string name, IReadOnlyList<Contestant> a, IReadOnlyList<Contestant> b, IReadOnlyList<Contestant> unassigned, RefColor colorA, RefColor colorB)
        {
            if (rules.Source == TeamSource.Colour && rules.NameA.Trim().Length == 0 && rules.NameB.Trim().Length == 0)
                return new TeamDetection($"Both teams read as {name}. Ask one team to change colour.", RefLines.ChooseTeamColors, Array.Empty<Contestant>(), Array.Empty<Contestant>(), unassigned, default, default);

            return new TeamDetection($"Both teams are called {name}. Give the teams different names.", RefLines.PickingTeams, a, b, unassigned, colorA, colorB);
        }

        private static TeamSplit ByConditions(IReadOnlyList<Contestant> free, TeamRules rules)
        {
            var a = new List<Contestant>();
            var b = new List<Contestant>();
            var unassigned = new List<Contestant>();
            var both = new List<Contestant>();
            foreach (var player in free)
            {
                var inA = rules.ConditionsA.Any(condition => condition.Matches(player));
                var inB = rules.ConditionsB.Any(condition => condition.Matches(player));
                if (inA && inB)
                    both.Add(player);
                if (inA == inB)
                    unassigned.Add(player);
                else if (inA)
                    a.Add(player);
                else
                    b.Add(player);
            }

            if (both.Count == 0)
                return new TeamSplit(a, b, unassigned);

            return new TeamSplit(a, b, unassigned, $"{string.Join(NameSeparator, both.Select(player => player.Name))} match both teams' conditions.", RefLines.PickingTeams);
        }

        private static List<Contestant> PinnedTo(IReadOnlyList<Contestant> players, TeamRules rules, TeamPin pin) =>
            players.Where(player => PinOf(rules, player) == pin).ToList();

        private static TeamPin? PinOf(TeamRules rules, Contestant player) => rules.Pins.TryGetValue(player.Key, out var pin) ? pin : (TeamPin?)null;

        private static RefColor TeamColor(IReadOnlyList<Contestant> sorted, IReadOnlyList<Contestant> team)
        {
            if (sorted.Count > 0)
                return ColourTeams.ColorOf(sorted);

            return team.Count > 0 ? ColourTeams.ColorOf(team) : default;
        }

        private static string Reminder(TeamRules rules) => rules.Source == TeamSource.Colour ? RefLines.ChooseTeamColors : RefLines.PickingTeams;
    }
}
