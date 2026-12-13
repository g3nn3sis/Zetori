// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.AutoRef.Rules;
using Zetori.AutoRef.Rules.Colors;
using Zetori.AutoRef.Rules.Conditions;
using Zetori.AutoRef.Rules.Teams;

namespace Zetori.Tests.AutoRef.Rules.Teams
{
    public sealed class TeamPickerTests
    {
        private static readonly RefColor White = new RefColor(1f, 1f, 1f);
        private static readonly RefColor Blue = new RefColor(0f, 0.2f, 1f);

        private static Contestant P(string key, float r, float g, float b) => new Contestant(key, key, new RefColor(r, g, b));

        [Fact]
        public void TwoByTwoIsReady()
        {
            var detection = TeamPicker.Pick(new[] { P("a", 1, 1, 1), P("b", 0, 0.2f, 1), P("c", 0.95f, 1, 1), P("d", 0, 0.25f, 1) }, TeamRules.ByColour(0.15f));
            Assert.True(detection.Ready);
            Assert.Equal(new[] { "b", "d" }, detection.A.Select(c => c.Key));
            Assert.Equal(new[] { "a", "c" }, detection.B.Select(c => c.Key));
        }

        [Fact]
        public void OneByOneIsReady()
        {
            var detection = TeamPicker.Pick(new[] { P("a", 1, 1, 1), P("b", 0, 0.2f, 1) }, TeamRules.ByColour(0.15f));
            Assert.True(detection.Ready);
            Assert.Equal("b", Assert.Single(detection.A).Key);
            Assert.Equal("a", Assert.Single(detection.B).Key);
            Assert.Empty(detection.Unassigned);
        }

        [Fact]
        public void TwoPlayersInOneColourAreNotReady()
        {
            var detection = TeamPicker.Pick(new[] { P("a", 1, 1, 1), P("b", 1, 1, 1) }, TeamRules.ByColour(0.15f));
            Assert.False(detection.Ready);
            Assert.NotEmpty(detection.Problem);
        }

        [Fact]
        public void LoneColourIsUnassigned()
        {
            var detection = TeamPicker.Pick(new[] { P("a", 1, 1, 1), P("b", 1, 1, 1), P("c", 0, 0.2f, 1), P("d", 0, 0.2f, 1), P("e", 1, 0, 0) }, TeamRules.ByColour(0.15f));
            Assert.True(detection.Ready);
            Assert.Empty(detection.Reminder);
            Assert.Equal("e", Assert.Single(detection.Unassigned).Key);
        }

        [Fact]
        public void OneTeamOfTwoIsNotReady()
        {
            var detection = TeamPicker.Pick(new[] { P("a", 1, 1, 1), P("b", 1, 1, 1), P("c", 0, 0.2f, 1) }, TeamRules.ByColour(0.15f));
            Assert.False(detection.Ready);
            Assert.NotEmpty(detection.Problem);
        }

        [Fact]
        public void ThreeTeamsIsNotReady()
        {
            var detection = TeamPicker.Pick(new[] { P("a", 1, 1, 1), P("b", 1, 1, 1), P("c", 0, 0.2f, 1), P("d", 0, 0.2f, 1), P("e", 1, 0, 0), P("f", 1, 0, 0) }, TeamRules.ByColour(0.15f));
            Assert.False(detection.Ready);
            Assert.NotEmpty(detection.Problem);
        }

        [Fact]
        public void TeamsWithTheSameColourNameAreNotReady()
        {
            var detection = TeamPicker.Pick(new[] { P("a", 0, 0.2f, 1), P("b", 0, 0, 0.6f), P("c", 0, 0.2f, 1), P("d", 0, 0, 0.6f) }, TeamRules.ByColour(0.15f));
            Assert.False(detection.Ready);
            Assert.Equal("Both teams read as blue. Ask one team to change colour.", detection.Problem);
        }

        [Fact]
        public void PlayerOrderDoesNotChangeTheTeams()
        {
            var players = new[] { P("a", 1, 1, 1), P("b", 0, 0.2f, 1), P("c", 0.9f, 0.9f, 0.9f), P("d", 0, 0.25f, 1), P("e", 0.8f, 0.8f, 0.8f), P("f", 0, 0.3f, 1) };
            var forward = TeamPicker.Pick(players, TeamRules.ByColour(0.2f));
            var backward = TeamPicker.Pick(players.Reverse().ToArray(), TeamRules.ByColour(0.2f));

            Assert.True(forward.Ready);
            Assert.Equal(new[] { "a", "c", "e" }, forward.B.Select(c => c.Key));
            Assert.Equal(forward.A.Select(c => c.Key).OrderBy(k => k), backward.A.Select(c => c.Key).OrderBy(k => k));
            Assert.Equal(forward.B.Select(c => c.Key).OrderBy(k => k), backward.B.Select(c => c.Key).OrderBy(k => k));
        }

        [Fact]
        public void UnevenTeamsAreNotReadyButStillShown()
        {
            var detection = TeamPicker.Pick(new[] { P("a", 1, 1, 1), P("b", 1, 1, 1), P("c", 1, 1, 1), P("d", 0, 0.2f, 1), P("e", 0, 0.2f, 1) }, TeamRules.ByColour(0.15f));

            Assert.False(detection.Ready);
            Assert.Equal(new[] { "d", "e" }, detection.A.Select(c => c.Key));
            Assert.Equal(new[] { "a", "b", "c" }, detection.B.Select(c => c.Key));
            Assert.Equal(RefLines.UnevenTeams("blue", 2, "white", 3), detection.Problem);
            Assert.Equal(detection.Problem, detection.Reminder);
            Assert.Equal("Teams are uneven, blue has 2 players and white has 3 players. Even out the teams to start", detection.Problem);
        }

        [Fact]
        public void NamesNearestColour()
        {
            Assert.Equal("white", ColorNames.Of(White));
            Assert.Equal("blue", ColorNames.Of(Blue));
        }

        [Fact]
        public void PinnedPlayerJoinsTheTeamDespiteTheirColour()
        {
            var players = new[] { P("a", 1, 1, 1), P("b", 1, 1, 1), P("c", 0, 0.2f, 1), P("d", 0, 0.2f, 1), P("e", 1, 0, 0), P("f", 1, 0, 0) };
            var pins = new Dictionary<string, TeamPin> { ["e"] = TeamPin.A, ["f"] = TeamPin.B };

            var detection = TeamPicker.Pick(players, TeamRules.ByColour(0.15f).WithPins(pins));

            Assert.True(detection.Ready);
            Assert.Equal(new[] { "e", "c", "d" }, detection.A.Select(c => c.Key));
            Assert.Equal(new[] { "f", "a", "b" }, detection.B.Select(c => c.Key));
        }

        [Fact]
        public void PinnedColoursDecideWhichGroupIsTeamA()
        {
            var players = new[] { P("p1", 1, 0, 0), P("p2", 0, 0.2f, 1), P("r1", 1, 0, 0), P("r2", 1, 0, 0), P("b1", 0, 0.2f, 1), P("b2", 0, 0.2f, 1) };
            var pins = new Dictionary<string, TeamPin> { ["p1"] = TeamPin.A, ["p2"] = TeamPin.B };

            var detection = TeamPicker.Pick(players, TeamRules.ByColour(0.15f).WithPins(pins));

            Assert.True(detection.Ready);
            Assert.Equal(new[] { "p1", "r1", "r2" }, detection.A.Select(c => c.Key));
            Assert.Equal(new[] { "p2", "b1", "b2" }, detection.B.Select(c => c.Key));
        }

        [Fact]
        public void PlayerPinnedOutSpectates()
        {
            var players = new[] { P("a", 1, 1, 1), P("b", 1, 1, 1), P("c", 0, 0.2f, 1), P("d", 0, 0.2f, 1), P("e", 1, 1, 1) };
            var pins = new Dictionary<string, TeamPin> { ["e"] = TeamPin.Out };

            var detection = TeamPicker.Pick(players, TeamRules.ByColour(0.15f).WithPins(pins));

            Assert.True(detection.Ready);
            Assert.Equal("e", Assert.Single(detection.Unassigned).Key);
        }

        [Fact]
        public void OneColourFillsTheSideWithoutPins()
        {
            var players = new[] { P("a", 1, 1, 1), P("b", 1, 1, 1), P("c", 1, 1, 1), P("d", 1, 1, 1) };
            var pins = new Dictionary<string, TeamPin> { ["c"] = TeamPin.A, ["d"] = TeamPin.A };

            var detection = TeamPicker.Pick(players, Named("Red", "Blue").WithPins(pins));

            Assert.True(detection.Ready);
            Assert.Equal(new[] { "a", "b" }, detection.B.Select(c => c.Key));
        }

        [Fact]
        public void PinsOnBothSidesAnchorTheColours()
        {
            var players = new[] { P("a", 1, 1, 1), P("b", 0, 0.2f, 1), P("c", 0.95f, 1, 1), P("d", 0, 0.25f, 1), P("e", 1, 0, 0) };
            var pins = new Dictionary<string, TeamPin> { ["a"] = TeamPin.B, ["b"] = TeamPin.A };

            var detection = TeamPicker.Pick(players, TeamRules.ByColour(0.15f).WithPins(pins));

            Assert.True(detection.Ready);
            Assert.Equal(new[] { "b", "d" }, detection.A.Select(c => c.Key));
            Assert.Equal(new[] { "a", "c" }, detection.B.Select(c => c.Key));
            Assert.Equal("e", Assert.Single(detection.Unassigned).Key);
        }

        [Fact]
        public void UnevenTeamsAreReadyWhenEvenTeamsAreOff()
        {
            var players = new[] { P("a", 1, 1, 1), P("b", 1, 1, 1), P("c", 1, 1, 1), P("d", 0, 0.2f, 1), P("e", 0, 0.2f, 1) };
            var rules = new TeamRules(TeamSource.Colour, 0.15f, Array.Empty<PlayerCondition>(), Array.Empty<PlayerCondition>(), false, string.Empty, string.Empty);

            Assert.True(TeamPicker.Pick(players, rules).Ready);
        }

        [Fact]
        public void ManualTeamsComeOnlyFromPins()
        {
            var players = new[] { P("a", 1, 1, 1), P("b", 1, 1, 1), P("c", 1, 1, 1) };
            var rules = new TeamRules(TeamSource.Manual, 0.15f, Array.Empty<PlayerCondition>(), Array.Empty<PlayerCondition>(), true, "Apex", "Nova");

            var unpicked = TeamPicker.Pick(players, rules);
            Assert.False(unpicked.Ready);
            Assert.Equal(RefLines.PickingTeams, unpicked.Reminder);
            Assert.Equal(3, unpicked.Unassigned.Count);

            var picked = TeamPicker.Pick(players, rules.WithPins(new Dictionary<string, TeamPin> { ["a"] = TeamPin.A, ["b"] = TeamPin.B }));
            Assert.True(picked.Ready);
            Assert.Equal("c", Assert.Single(picked.Unassigned).Key);
        }

        [Fact]
        public void ConditionsSortPlayersByName()
        {
            var players = new[] { P("[AX] Sam", 1, 1, 1), P("[NV] Kim", 1, 1, 1), P("[AX] Lee", 1, 1, 1), P("[NV] Jo", 1, 1, 1), P("Guest", 1, 1, 1) };
            var rules = new TeamRules(TeamSource.Conditions, 0.15f,
                new[] { new PlayerCondition(PlayerProperty.Name, Comparison.StartsWith, "[ax]") },
                new[] { new PlayerCondition(PlayerProperty.Name, Comparison.StartsWith, "[NV]") },
                true, "Apex", "Nova");

            var detection = TeamPicker.Pick(players, rules);

            Assert.True(detection.Ready);
            Assert.Equal(new[] { "[AX] Sam", "[AX] Lee" }, detection.A.Select(c => c.Key));
            Assert.Equal(new[] { "[NV] Kim", "[NV] Jo" }, detection.B.Select(c => c.Key));
            Assert.Equal("Guest", Assert.Single(detection.Unassigned).Key);
        }

        [Fact]
        public void PlayerMatchingBothTeamsBlocksTheStart()
        {
            var players = new[] { P("a", 1, 1, 1), P("b", 0, 0.2f, 1) };
            var everyone = new[] { new PlayerCondition(PlayerProperty.Name, Comparison.Contains, "a") };
            var rules = new TeamRules(TeamSource.Conditions, 0.15f, everyone, new[] { new PlayerCondition(PlayerProperty.Colour, Comparison.Is, "white") }, true, "Apex", "Nova");

            var detection = TeamPicker.Pick(players, rules);

            Assert.False(detection.Ready);
            Assert.Equal("a match both teams' conditions.", detection.Problem);
        }

        [Fact]
        public void CustomNamesThatClashAreNotReady()
        {
            var players = new[] { P("a", 1, 1, 1), P("b", 0, 0.2f, 1) };

            var detection = TeamPicker.Pick(players, Named("Apex", "apex"));

            Assert.False(detection.Ready);
            Assert.Equal("Both teams are called Apex. Give the teams different names.", detection.Problem);
        }

        [Fact]
        public void WaitsForEnoughPlayersBeforePickingTeams()
        {
            var players = new[] { P("a", 1, 1, 1), P("b", 1, 1, 1), P("c", 0, 0.2f, 1) };

            var detection = TeamPicker.Pick(players, Sized(2, 2));

            Assert.False(detection.Ready);
            Assert.Equal("Waiting for players, 3 of 4 are here.", detection.Problem);
            Assert.Equal(RefLines.WaitingForPlayers, detection.Reminder);
            Assert.Empty(detection.A);
            Assert.Empty(detection.B);
            Assert.Equal(3, detection.Unassigned.Count);
        }

        [Fact]
        public void PlayersSittingOutDoNotCountTowardsTeamSizes()
        {
            var players = new[] { P("a", 1, 1, 1), P("b", 1, 1, 1), P("c", 0, 0.2f, 1), P("d", 0, 0.2f, 1) };

            var detection = TeamPicker.Pick(players, Sized(2, 2).WithPins(new Dictionary<string, TeamPin> { ["d"] = TeamPin.Out }));

            Assert.Equal("Waiting for players, 3 of 4 are here.", detection.Problem);
        }

        [Fact]
        public void EnoughPlayersPicksTeams()
        {
            var players = new[] { P("a", 1, 1, 1), P("b", 1, 1, 1), P("c", 0, 0.2f, 1), P("d", 0, 0.2f, 1), P("e", 1, 0, 0) };

            Assert.True(TeamPicker.Pick(players, Sized(2, 2)).Ready);
        }

        [Fact]
        public void TeamWithTheWrongSizeIsNotReady()
        {
            var players = new[] { P("a", 1, 1, 1), P("b", 1, 1, 1), P("c", 1, 1, 1), P("d", 0, 0.2f, 1) };

            var detection = TeamPicker.Pick(players, Sized(3, 1));

            Assert.False(detection.Ready);
            Assert.Equal("blue team has 1 player but plays with 3 players. Fix the teams to start", detection.Problem);
        }

        [Fact]
        public void OneTeamSizeStillNeedsAPlayerOnTheOtherTeam()
        {
            Assert.Equal(3, Sized(2, 0).PlayersNeeded);
            Assert.Equal(0, Sized(0, 0).PlayersNeeded);
        }

        private static TeamRules Sized(int a, int b) =>
            new TeamRules(TeamSource.Colour, 0.15f, Array.Empty<PlayerCondition>(), Array.Empty<PlayerCondition>(), false, string.Empty, string.Empty, a, b);

        private static TeamRules Named(string a, string b) =>
            new TeamRules(TeamSource.Colour, 0.15f, Array.Empty<PlayerCondition>(), Array.Empty<PlayerCondition>(), true, a, b);
    }
}
