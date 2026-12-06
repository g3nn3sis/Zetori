// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.AutoRef.Rules;

namespace Zetori.Tests
{
    public sealed class TeamDetectorTests
    {
        private static readonly RefColor White = new RefColor(1f, 1f, 1f);
        private static readonly RefColor Blue = new RefColor(0f, 0.2f, 1f);

        private static Contestant P(string key, float r, float g, float b) => new Contestant(key, key, new RefColor(r, g, b));

        [Fact]
        public void TwoByTwoIsReady()
        {
            var detection = TeamDetector.Detect(new[] { P("a", 1, 1, 1), P("b", 0, 0.2f, 1), P("c", 0.95f, 1, 1), P("d", 0, 0.25f, 1) }, 0.15f);
            Assert.True(detection.Ready);
            Assert.Equal(new[] { "b", "d" }, detection.A.Select(c => c.Key));
            Assert.Equal(new[] { "a", "c" }, detection.B.Select(c => c.Key));
        }

        [Fact]
        public void OneByOneIsReady()
        {
            var detection = TeamDetector.Detect(new[] { P("a", 1, 1, 1), P("b", 0, 0.2f, 1) }, 0.15f);
            Assert.True(detection.Ready);
            Assert.Equal("b", Assert.Single(detection.A).Key);
            Assert.Equal("a", Assert.Single(detection.B).Key);
            Assert.Empty(detection.Unassigned);
        }

        [Fact]
        public void TwoPlayersInOneColourAreNotReady()
        {
            var detection = TeamDetector.Detect(new[] { P("a", 1, 1, 1), P("b", 1, 1, 1) }, 0.15f);
            Assert.False(detection.Ready);
            Assert.NotEmpty(detection.Problem);
        }

        [Fact]
        public void LoneColourIsUnassigned()
        {
            var detection = TeamDetector.Detect(new[] { P("a", 1, 1, 1), P("b", 1, 1, 1), P("c", 0, 0.2f, 1), P("d", 0, 0.2f, 1), P("e", 1, 0, 0) }, 0.15f);
            Assert.True(detection.Ready);
            Assert.Empty(detection.Reminder);
            Assert.Equal("e", Assert.Single(detection.Unassigned).Key);
        }

        [Fact]
        public void OneTeamOfTwoIsNotReady()
        {
            var detection = TeamDetector.Detect(new[] { P("a", 1, 1, 1), P("b", 1, 1, 1), P("c", 0, 0.2f, 1) }, 0.15f);
            Assert.False(detection.Ready);
            Assert.NotEmpty(detection.Problem);
        }

        [Fact]
        public void ThreeTeamsIsNotReady()
        {
            var detection = TeamDetector.Detect(new[] { P("a", 1, 1, 1), P("b", 1, 1, 1), P("c", 0, 0.2f, 1), P("d", 0, 0.2f, 1), P("e", 1, 0, 0), P("f", 1, 0, 0) }, 0.15f);
            Assert.False(detection.Ready);
            Assert.NotEmpty(detection.Problem);
        }

        [Fact]
        public void TeamsWithTheSameColourNameAreNotReady()
        {
            var detection = TeamDetector.Detect(new[] { P("a", 0, 0.2f, 1), P("b", 0, 0, 0.6f), P("c", 0, 0.2f, 1), P("d", 0, 0, 0.6f) }, 0.15f);
            Assert.False(detection.Ready);
            Assert.Equal("Both teams read as blue. Ask one team to change colour.", detection.Problem);
        }

        [Fact]
        public void PlayerOrderDoesNotChangeTheTeams()
        {
            var players = new[] { P("a", 1, 1, 1), P("b", 0, 0.2f, 1), P("c", 0.9f, 0.9f, 0.9f), P("d", 0, 0.25f, 1), P("e", 0.8f, 0.8f, 0.8f), P("f", 0, 0.3f, 1) };
            var forward = TeamDetector.Detect(players, 0.2f);
            var backward = TeamDetector.Detect(players.Reverse().ToArray(), 0.2f);

            Assert.True(forward.Ready);
            Assert.Equal(new[] { "a", "c", "e" }, forward.B.Select(c => c.Key));
            Assert.Equal(forward.A.Select(c => c.Key).OrderBy(k => k), backward.A.Select(c => c.Key).OrderBy(k => k));
            Assert.Equal(forward.B.Select(c => c.Key).OrderBy(k => k), backward.B.Select(c => c.Key).OrderBy(k => k));
        }

        [Fact]
        public void UnevenTeamsAreNotReadyButStillShown()
        {
            var detection = TeamDetector.Detect(new[] { P("a", 1, 1, 1), P("b", 1, 1, 1), P("c", 1, 1, 1), P("d", 0, 0.2f, 1), P("e", 0, 0.2f, 1) }, 0.15f);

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
    }
}
