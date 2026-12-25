// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.AutoRef.Rules;
using Zetori.AutoRef.Rules.Colors;
using Zetori.AutoRef.Rules.Teams;
using Zetori.AutoRef.Rules.Warnings;

namespace Zetori.Tests.AutoRef.Rules
{
    public sealed class MatchTests
    {
        private const float Settled = 3.5f;
        private const float HeadStartOver = 13.5f;

        private static readonly RefColor White = new RefColor(1f, 1f, 1f);
        private static readonly RefColor Yellow = new RefColor(1f, 1f, 0f);
        private static readonly RefColor Red = new RefColor(1f, 0f, 0f);

        private readonly RecordingOutput output = new RecordingOutput();
        private Match match;

        public MatchTests()
        {
            match = NewMatch(new MatchSettings());
        }

        [Fact]
        public void StartTagsChasersAndWaitsForPositions()
        {
            var players = new[] { AtTable("a1"), OnConcrete("a2"), AtTable("b1"), OnConcrete("b2") };
            match.Start(Field(0f, true, players));

            Assert.Equal(new[] { "b1", "b2" }, output.Tagged.Last());
            Assert.Equal(MatchPhase.Positioning, match.Phase);
            Assert.Equal(new[] { "a1", "b2" }, match.OutOfPlace);
            Assert.Equal(1, output.Count(RefLines.GoToConcrete("a1")));
            Assert.Equal(1, output.Count(RefLines.GoToTable("b2")));

            match.Tick(Field(4f, true, players));
            Assert.Equal(1, output.Count(RefLines.GoToConcrete("a1")));

            match.Tick(Field(8.1f, true, players));
            Assert.Equal(2, output.Count(RefLines.GoToConcrete("a1")));
            Assert.Equal(2, output.Count(RefLines.GoToTable("b2")));
        }

        [Fact]
        public void CallsRunnersRunAfterSettle()
        {
            Start();
            match.Tick(Field(2.9f, true, Placed(TeamSide.A)));
            Assert.Equal(0, output.Count("Runners Run"));
            Assert.Equal(MatchPhase.Positioning, match.Phase);
            Assert.Empty(match.OutOfPlace);

            match.Tick(Field(3.1f, true, Placed(TeamSide.A)));
            Assert.Equal(1, output.Count("Runners Run"));
            Assert.Equal(MatchPhase.HeadStart, match.Phase);
            Assert.Equal(-10f, output.Clocks.Last());

            match.Tick(Field(3.6f, true, Placed(TeamSide.A)));
            Assert.Equal(1, output.Count("Runners Run"));
            Assert.Equal(-9.5f, output.Clocks.Last(), 3);
        }

        [Fact]
        public void SomeoneOutOfPlaceRestartsSettle()
        {
            Start();
            var strayed = new[] { OnConcrete("a1"), OnConcrete("a2"), AtTable("b1"), OnConcrete("b2") };
            match.Tick(Field(0.5f, true, strayed));
            match.Tick(Field(2.5f, true, strayed));
            match.Tick(Field(3.1f, true, Placed(TeamSide.A)));
            Assert.Equal(MatchPhase.Positioning, match.Phase);

            match.Tick(Field(6.2f, true, Placed(TeamSide.A)));
            Assert.Equal(MatchPhase.HeadStart, match.Phase);
        }

        [Fact]
        public void RunnersRunWaitsWhileTheVoiceIsBusy()
        {
            match.Start(Field(0f, true, Placed(TeamSide.A)));
            match.Tick(Busy(2.5f, Placed(TeamSide.A)));
            match.Tick(Busy(10f, Placed(TeamSide.A)));
            Assert.Equal(0, output.Count(RefLines.RunnersRun));
            Assert.Equal(MatchPhase.Positioning, match.Phase);
            Assert.Empty(match.OutOfPlace);
        }

        [Fact]
        public void DirectionsAreWithdrawnOncePlayersReachTheirPlace()
        {
            match.Start(Field(0f, true, OnConcrete("a1"), AtTable("a2"), AtTable("b1"), AtTable("b2")));
            Assert.Contains(RefLines.GoToConcrete("a2"), output.Directions);

            match.Tick(Field(1f, true, Placed(TeamSide.A)));
            Assert.Equal(new[] { RefLines.GoToConcrete("a2") }, output.Withdrawn);

            match.Tick(Field(1.5f, true, Placed(TeamSide.A)));
            Assert.Single(output.Withdrawn);
        }

        [Fact]
        public void SettleRestartsAfterTheVoiceGoesIdle()
        {
            match.Start(Field(0f, true, Placed(TeamSide.A)));
            match.Tick(Busy(1.5f, Placed(TeamSide.A)));
            match.Tick(Field(3f, true, Placed(TeamSide.A)));
            match.Tick(Field(5.9f, true, Placed(TeamSide.A)));
            Assert.Equal(MatchPhase.Positioning, match.Phase);

            match.Tick(Field(6.1f, true, Placed(TeamSide.A)));
            Assert.Equal(MatchPhase.HeadStart, match.Phase);
            Assert.Equal(1, output.Count(RefLines.RunnersRun));
        }

        [Fact]
        public void StartingCallsAreUrgentAndPositioningLinesAreDirections()
        {
            match.Start(Field(0f, true, AtTable("a1"), OnConcrete("a2"), AtTable("b1"), AtTable("b2")));
            GoLive(1f);

            Assert.Equal(new[] { RefLines.RunnersRun, RefLines.TaggersTag }, SpokenCalls());
            Assert.Contains(RefLines.Roles("white", "yellow"), output.Directions);
            Assert.Contains(RefLines.GoToConcrete("a1"), output.Directions);
            Assert.DoesNotContain(RefLines.Roles("white", "yellow"), output.Calls);
        }

        [Fact]
        public void TimecapAndHalfTimeAreUrgent()
        {
            var live = GoLive(0f);
            match.Tick(Field(live + 180f, true, Placed(TeamSide.A)));

            Assert.Equal(new[] { RefLines.RunnersRun, RefLines.TaggersTag, RefLines.Timecap, RefLines.RanFor("white", 180f) }, SpokenCalls());
        }

        [Fact]
        public void TaggersTagReassertsTheTaggedPlayers()
        {
            Start();
            match.Tick(Field(Settled, true, Placed(TeamSide.A)));
            var taggedCalls = output.Tagged.Count;

            match.Tick(Field(HeadStartOver, true, Placed(TeamSide.A)));
            Assert.Equal(MatchPhase.Live, match.Phase);
            Assert.Equal(taggedCalls + 1, output.Tagged.Count);
            Assert.Equal(new[] { "b1", "b2" }, output.Tagged.Last());
        }

        [Fact]
        public void PreparesEveryKnownCall()
        {
            var lines = match.LinesToPrepare;

            Assert.Contains(RefLines.RunnersRun, lines);
            Assert.Contains(RefLines.TaggersTag, lines);
            Assert.Contains(RefLines.Timecap, lines);
            Assert.Contains(RefLines.Roles("white", "yellow"), lines);
            Assert.Contains(RefLines.Roles("yellow", "white"), lines);
            foreach (var key in new[] { "a1", "a2", "b1", "b2" })
            {
                Assert.Contains(RefLines.GoToTable(key), lines);
                Assert.Contains(RefLines.GoToConcrete(key), lines);
            }
            Assert.Equal(lines.Count, lines.Distinct().Count());
        }

        [Fact]
        public void TaggerLeavingTableIsFalseStart()
        {
            Start();
            match.Tick(Field(Settled, true, Placed(TeamSide.A)));
            Assert.Equal(MatchPhase.HeadStart, match.Phase);

            var strayed = new[] { Elsewhere("a1"), Elsewhere("a2"), Elsewhere("b1"), AtTable("b2") };
            match.Tick(Field(5f, true, strayed));
            match.Tick(Field(6.9f, true, strayed));
            Assert.Equal(0, output.Count(RefLines.TeamWarning(RefLines.FalseStartReason, "b1", "yellow", 1, 2)));
            Assert.Equal(MatchPhase.HeadStart, match.Phase);

            match.Tick(Field(7f, true, strayed));
            match.Tick(Field(8f, true, strayed));
            Assert.Equal(1, output.Count(RefLines.TeamWarning(RefLines.FalseStartReason, "b1", "yellow", 1, 2)));
            Assert.Equal(MatchPhase.HeadStart, match.Phase);

            match.Tick(Field(HeadStartOver, true, Placed(TeamSide.A)));
            Assert.Equal(MatchPhase.Live, match.Phase);
        }

        [Fact]
        public void FalseStartsBeyondTheWarningsForfeitTheMatch()
        {
            Start();
            match.Tick(Field(Settled, true, Placed(TeamSide.A)));
            Assert.Equal(MatchPhase.HeadStart, match.Phase);
            var strayed = new[] { Elsewhere("a1"), Elsewhere("a2"), Elsewhere("b1"), AtTable("b2") };
            var time = 4f;
            for (var warning = 1; warning <= 3; warning++)
            {
                match.Tick(Field(time, true, Placed(TeamSide.A)));
                match.Tick(Field(time + 0.5f, true, strayed));
                match.Tick(Field(time + 2.6f, true, strayed));
                if (warning <= 2)
                {
                    Assert.Equal(MatchPhase.HeadStart, match.Phase);
                    Assert.Equal(1, output.Count(RefLines.TeamWarning(RefLines.FalseStartReason, "b1", "yellow", warning, 2)));
                }

                time += 3f;
            }

            Assert.Equal(MatchPhase.MatchOver, match.Phase);
            Assert.Equal(TeamSide.A, match.Winner);
            Assert.Equal(1, output.Count(RefLines.TooManyWarnings("yellow")));
            Assert.Equal(1, output.Count(RefLines.Forfeit("white")));
        }

        [Theory]
        [InlineData(5f, 0)]
        [InlineData(2f, 1)]
        public void LeavingWithinTheLeewayIsNotFalseStart(float leeway, int warnings)
        {
            match.UpdateSettings(new MatchSettings { FalseStartLeeway = leeway });
            Start();
            match.Tick(Field(Settled, true, Placed(TeamSide.A)));
            var strayed = new[] { OnConcrete("a1"), OnConcrete("a2"), Elsewhere("b1"), AtTable("b2") };
            match.Tick(Field(HeadStartOver - 4f, true, strayed));
            match.Tick(Field(HeadStartOver - 1.5f, true, strayed));

            Assert.Equal(MatchPhase.HeadStart, match.Phase);
            Assert.Equal(warnings, output.Count(RefLines.TeamWarning(RefLines.FalseStartReason, "b1", "yellow", 1, 2)));
        }

        [Fact]
        public void BriefDropFromTableIsNotFalseStart()
        {
            Start();
            match.Tick(Field(Settled, true, Placed(TeamSide.A)));
            var dropped = new[] { OnConcrete("a1"), OnConcrete("a2"), Elsewhere("b1"), AtTable("b2") };
            match.Tick(Field(5f, true, dropped));
            match.Tick(Field(5.9f, true, Placed(TeamSide.A)));
            match.Tick(Field(6.5f, true, dropped));
            match.Tick(Field(7.4f, true, dropped));

            Assert.Equal(MatchPhase.HeadStart, match.Phase);
            Assert.Equal(0, output.Count(RefLines.TeamWarning(RefLines.FalseStartReason, "b1", "yellow", 1, 2)));
        }

        [Fact]
        public void RunnersMayLeaveConcreteDuringHeadStart()
        {
            Start();
            match.Tick(Field(Settled, true, Placed(TeamSide.A)));
            match.Tick(Field(5f, true, Elsewhere("a1"), Elsewhere("a2"), AtTable("b1"), AtTable("b2")));

            Assert.Equal(MatchPhase.HeadStart, match.Phase);
            Assert.Equal(1, output.Count("Runners Run"));
        }

        [Fact]
        public void TaggersTagAfterHeadStart()
        {
            Start();
            match.Tick(Field(Settled, true, Placed(TeamSide.A)));
            match.Tick(Field(12.4f, true, Placed(TeamSide.A)));
            Assert.Equal(MatchPhase.HeadStart, match.Phase);
            Assert.False(Allows("a1", "b1"));

            match.Tick(Field(HeadStartOver, true, Placed(TeamSide.A)));
            Assert.Equal(1, output.Count("Taggers Tag"));
            Assert.Equal(MatchPhase.Live, match.Phase);
            Assert.Equal(0f, output.Clocks.Last());
            Assert.True(Allows("a1", "b1"));
            Assert.True(Allows("a2", "b2"));
            Assert.False(Allows("b1", "a1"));
            Assert.False(Allows("a1", "a2"));
            Assert.False(Allows("b1", "b2"));
            Assert.False(Allows("a1", "referee"));
        }

        [Fact]
        public void HalfEndsWhenAllRunnersTagged()
        {
            var live = GoLive(0f);
            match.Tick(Field(live + 50f, true, Elsewhere("a1", true), Elsewhere("a2"), Elsewhere("b1"), Elsewhere("b2")));
            Assert.Equal(MatchPhase.Live, match.Phase);
            Assert.Equal(TeamSide.A, match.Running);

            match.Tick(Field(live + 95f, true, RunnersTagged(TeamSide.A)));
            Assert.Equal(1, output.Count(RefLines.RanFor("white", 95f)));
            Assert.Equal(TeamSide.B, match.Running);
            Assert.Equal(new[] { "a1", "a2" }, output.Tagged.Last());
            Assert.Equal(MatchPhase.Positioning, match.Phase);
            Assert.Equal(1, match.Round);
        }

        [Fact]
        public void TimecapEndsHalfAt180()
        {
            var live = GoLive(0f);
            match.Tick(Field(live + 179.9f, true, Placed(TeamSide.A)));
            Assert.Equal(0, output.Count("Timecap"));
            Assert.Equal(MatchPhase.Live, match.Phase);

            match.Tick(Field(live + 180f, true, Placed(TeamSide.A)));
            Assert.Equal(1, output.Count("Timecap"));
            Assert.Equal(1, output.Count(RefLines.RanFor("white", 180f)));
            Assert.Equal(180f, output.Clocks.Last());
            Assert.Equal(TeamSide.B, match.Running);
        }

        [Fact]
        public void BothTimecapReplaysRound()
        {
            var time = PlayHalf(0f, 180f);
            PlayHalf(time, 180f);

            Assert.Equal(2, output.Count("Timecap"));
            Assert.Equal(1, output.Count(RefLines.Replay(1, 2f)));
            Assert.Equal(0, match.ScoreA);
            Assert.Equal(0, match.ScoreB);
            Assert.All(output.Scores, score => Assert.Equal((0, 0), score));
            Assert.Equal(1, match.Round);
            Assert.Equal(TeamSide.A, match.Running);
            Assert.Equal(new[] { "b1", "b2" }, output.Tagged.Last());
            Assert.Equal(MatchPhase.Positioning, match.Phase);
        }

        [Fact]
        public void TimesWithinTwoSecondsReplayRound()
        {
            var time = PlayHalf(0f, 95f);
            PlayHalf(time, 97f);

            Assert.Equal(1, output.Count(RefLines.Replay(1, 2f)));
            Assert.Equal(1, match.Round);
            Assert.Equal(TeamSide.A, match.Running);
        }

        [Fact]
        public void RoundWinnerScoresAndRolesKeepSwapping()
        {
            var time = PlayHalf(0f, 95f);
            PlayHalf(time, 60f);

            Assert.Equal(1, match.ScoreA);
            Assert.Equal(0, match.ScoreB);
            Assert.Equal((1, 0), output.Scores.Last());
            Assert.Equal(1, output.Count(RefLines.RoundWinner("white", 1)));
            Assert.Equal(1, output.Count("1 to white, 0 to yellow"));
            Assert.Equal(1, output.Count("white is winning"));
            Assert.Equal(2, match.Round);
            Assert.Equal(TeamSide.A, match.Running);
            Assert.Equal(new[] { "b1", "b2" }, output.Tagged.Last());
            Assert.Equal(MatchPhase.Positioning, match.Phase);
        }

        [Fact]
        public void FirstTeamToTheTargetScoreWins()
        {
            var time = PlayHalf(0f, 95f);
            time = PlayHalf(time, 60f);
            time = PlayHalf(time, 95f);
            time = PlayHalf(time, 60f);
            Assert.NotEqual(MatchPhase.MatchOver, match.Phase);

            time = PlayHalf(time, 95f);
            PlayHalf(time, 60f);

            Assert.Equal(MatchPhase.MatchOver, match.Phase);
            Assert.Equal(TeamSide.A, match.Winner);
            Assert.Equal((3, 0), output.Scores.Last());
            Assert.Equal(1, output.Count(RefLines.MatchWinner("white")));
            Assert.Equal(3, match.Round);
        }

        [Fact]
        public void AnnouncesATiedScore()
        {
            var time = PlayHalf(0f, 95f);
            time = PlayHalf(time, 60f);
            time = PlayHalf(time, 60f);
            PlayHalf(time, 95f);

            Assert.Equal((1, 1), output.Scores.Last());
            Assert.Equal(1, output.Count("1 to white, 1 to yellow"));
            Assert.Equal(1, output.Count(RefLines.Tied()));
        }

        [Fact]
        public void DiscardedSecondHalfKeepsFirstHalfTime()
        {
            var time = PlayHalf(0f, 95f);
            var live = GoLive(time);
            match.Tick(Field(live + 30f, false, Placed(TeamSide.B)));
            Assert.Equal(MatchPhase.NeedMaster, match.Phase);

            match.Tick(Field(live + 31f, true, Placed(TeamSide.B)));
            PlayHalf(live + 31f, 60f);
            Assert.Equal(1, match.ScoreA);
            Assert.Equal(2, match.Round);
        }

        [Fact]
        public void DepartureWaitsGraceThenShortHanded()
        {
            Start();
            match.Tick(Field(1f, true, Placed(TeamSide.A, "a2")));
            Assert.Equal(MatchPhase.Paused, match.Phase);
            Assert.Equal(1, output.Count(RefLines.Left("a2", 300f)));
            Assert.Equal(300f, match.GraceRemaining);
            Assert.False(Allows("a1", "b1"));

            match.Tick(Field(300f, true, Placed(TeamSide.A, "a2")));
            Assert.Equal(MatchPhase.Paused, match.Phase);
            Assert.Equal(0, output.Count(RefLines.ShortHanded()));

            match.Tick(Field(301.1f, true, Placed(TeamSide.A, "a2")));
            Assert.Equal(1, output.Count(RefLines.ShortHanded()));
            Assert.Equal(MatchPhase.Positioning, match.Phase);
            Assert.Equal(0f, match.GraceRemaining);

            GoLive(302f, "a2");
            Assert.Equal(MatchPhase.Live, match.Phase);
            Assert.True(Allows("a1", "b1"));
            Assert.False(Allows("a2", "b1"));
        }

        [Fact]
        public void AnnouncesGraceRemainingEachMinute()
        {
            Start();
            match.Tick(Field(1f, true, Placed(TeamSide.A, "a2")));
            match.Tick(Field(30f, true, Placed(TeamSide.A, "a2")));
            Assert.Equal(0, output.Count(RefLines.GraceLeft(240f)));

            match.Tick(Field(61.5f, true, Placed(TeamSide.A, "a2")));
            Assert.Equal(1, output.Count(RefLines.GraceLeft(240f)));

            match.Tick(Field(90f, true, Placed(TeamSide.A, "a2")));
            Assert.Equal(1, output.Count(RefLines.GraceLeft(240f)));
            Assert.Equal(0, output.Count(RefLines.GraceLeft(180f)));

            match.Tick(Field(121.5f, true, Placed(TeamSide.A, "a2")));
            Assert.Equal(1, output.Count(RefLines.GraceLeft(180f)));
        }

        [Fact]
        public void SecondDepartureDoesNotExtendGrace()
        {
            Start();
            match.Tick(Field(1f, true, Placed(TeamSide.A, "a2")));
            match.Tick(Field(100f, true, Placed(TeamSide.A, "a2", "b2")));
            Assert.Equal(1, output.Count(RefLines.Left("b2", 201f)));
            Assert.Equal(201f, match.GraceRemaining);

            match.Tick(Field(300.9f, true, Placed(TeamSide.A, "a2", "b2")));
            Assert.Equal(MatchPhase.Paused, match.Phase);

            match.Tick(Field(301.1f, true, Placed(TeamSide.A, "a2", "b2")));
            Assert.Equal(1, output.Count(RefLines.ShortHanded()));
            Assert.Equal(MatchPhase.Positioning, match.Phase);

            GoLive(302f, "a2", "b2");
            Assert.Equal(MatchPhase.Live, match.Phase);
            Assert.True(Allows("a1", "b1"));
            Assert.False(Allows("a1", "b2"));
        }

        [Fact]
        public void DepartureAfterWaitEndedGetsFullGrace()
        {
            Start();
            match.Tick(Field(1f, true, Placed(TeamSide.A, "a2")));
            match.Tick(Field(10f, false, Placed(TeamSide.A, "a2")));
            Assert.Equal(MatchPhase.NeedMaster, match.Phase);

            match.Tick(Field(200f, false, Placed(TeamSide.A, "b2")));
            match.Tick(Field(401f, true, Placed(TeamSide.A, "b2")));
            Assert.Equal(MatchPhase.Paused, match.Phase);
            Assert.Equal(1, output.Count(RefLines.Left("b2", 300f)));
            Assert.Equal(300f, match.GraceRemaining);

            match.Tick(Field(402f, true, Placed(TeamSide.A, "b2")));
            Assert.Equal(MatchPhase.Paused, match.Phase);
            Assert.Equal(0, output.Count(RefLines.ShortHanded()));
        }

        [Fact]
        public void PlayerWhoReturnsAndLeavesAgainIsAnnouncedAgain()
        {
            Start();
            match.Tick(Field(1f, true, Placed(TeamSide.A, "a2", "b2")));
            Assert.Equal(1, output.Count(RefLines.Left("a2", 300f)));

            match.Tick(Field(50f, true, Placed(TeamSide.A, "b2")));
            Assert.Equal(MatchPhase.Paused, match.Phase);

            match.Tick(Field(100f, true, Placed(TeamSide.A, "a2", "b2")));
            Assert.Equal(1, output.Count(RefLines.Left("a2", 201f)));
            Assert.Equal(201f, match.GraceRemaining);
        }

        [Fact]
        public void ReturnWithinGraceRestartsHalf()
        {
            Start();
            match.Tick(Field(1f, true, Placed(TeamSide.A, "a2")));
            Assert.Equal(MatchPhase.Paused, match.Phase);
            Assert.False(Allows("a1", "b1"));
            Assert.Empty(output.Tagged.Last());
            var taggedCalls = output.Tagged.Count;

            match.Tick(Field(100f, true, OnConcrete("a1"), Elsewhere("a2"), AtTable("b1"), AtTable("b2")));
            Assert.Equal(MatchPhase.Positioning, match.Phase);
            Assert.Equal(0, output.Count(RefLines.ShortHanded()));
            Assert.Equal(TeamSide.A, match.Running);
            Assert.Equal(taggedCalls + 1, output.Tagged.Count);
            Assert.Equal(new[] { "b1", "b2" }, output.Tagged.Last());
            Assert.Equal(new[] { "a2" }, match.OutOfPlace);
            Assert.Equal(0, match.ScoreA);
            Assert.Equal(0, match.ScoreB);
            Assert.Equal(0f, match.Clock);
        }

        [Fact]
        public void DepartureDuringLiveHalfWaitsForItToFinishThenUntagsEveryone()
        {
            var live = GoLive(0f);
            match.Tick(Field(live + 50f, true, Placed(TeamSide.A, "a2")));
            Assert.Equal(MatchPhase.Live, match.Phase);
            Assert.True(Allows("a1", "b1"));
            Assert.Equal(0, output.Count(RefLines.Left("a2", 300f)));

            match.Tick(Field(live + 95f, true, Elsewhere("a1", true), Elsewhere("b1"), Elsewhere("b2")));
            Assert.Equal(1, output.Count(RefLines.RanFor("white", 95f)));
            Assert.Equal(MatchPhase.Paused, match.Phase);
            Assert.Equal(TeamSide.B, match.Running);
            Assert.Empty(output.Tagged.Last());
            Assert.Equal(1, output.Count(RefLines.Left("a2", 300f)));
            Assert.Equal(300f, match.GraceRemaining);

            match.Tick(Field(live + 100f, true, Placed(TeamSide.B)));
            Assert.Equal(MatchPhase.Positioning, match.Phase);
            Assert.Equal(new[] { "a1", "a2" }, output.Tagged.Last());
        }

        [Fact]
        public void DepartureDuringHeadStartLetsTheHalfGoLive()
        {
            Start();
            match.Tick(Field(Settled, true, Placed(TeamSide.A)));
            match.Tick(Field(HeadStartOver, true, Placed(TeamSide.A, "b2")));

            Assert.Equal(MatchPhase.Live, match.Phase);
            Assert.Equal(0, output.Count(RefLines.TeamWarning(RefLines.FalseStartReason, "b2", "yellow", 1, 2)));
        }

        [Fact]
        public void PlayersReturningMidHalfGetTheirTagBack()
        {
            var live = GoLive(0f);
            var oneCaught = new[] { Elsewhere("a1", true), Elsewhere("a2"), Elsewhere("b1", true), Elsewhere("b2", true) };
            match.Tick(Field(live + 10f, true, oneCaught));
            match.Tick(Field(live + 20f, true, Elsewhere("a2"), Elsewhere("b1", true)));
            match.Tick(Field(live + 30f, true, Elsewhere("a1"), Elsewhere("a2"), Elsewhere("b1", true), Elsewhere("b2")));

            Assert.Equal(MatchPhase.Live, match.Phase);
            Assert.Equal(new[] { "a1", "b1", "b2" }, output.Tagged.Last());
        }

        [Fact]
        public void ExcusedPlayerRejoinsAtNextHalf()
        {
            Start();
            match.Tick(Field(1f, true, Placed(TeamSide.A, "a2")));
            match.Tick(Field(301.1f, true, Placed(TeamSide.A, "a2")));
            var live = GoLive(302f);
            Assert.False(Allows("a2", "b1"));

            match.Tick(Field(live + 40f, true, Elsewhere("a1", true), Elsewhere("a2"), Elsewhere("b1"), Elsewhere("b2")));
            Assert.Equal(TeamSide.B, match.Running);
            Assert.Equal(new[] { "a1", "a2" }, output.Tagged.Last());
        }

        [Fact]
        public void LastPlayerGoneForfeits()
        {
            Start();
            match.Tick(Field(1f, true, OnConcrete("a1"), OnConcrete("a2")));
            Assert.Equal(MatchPhase.Paused, match.Phase);

            match.Tick(Field(301.5f, true, OnConcrete("a1"), OnConcrete("a2")));
            Assert.Equal(MatchPhase.MatchOver, match.Phase);
            Assert.Equal(TeamSide.A, match.Winner);
            Assert.Equal(1, output.Count(RefLines.Forfeit("white")));
            Assert.Equal(0, output.Count(RefLines.ShortHanded()));
        }

        [Fact]
        public void RefereeForfeitEndsTheMatchForTheOtherTeam()
        {
            Start();
            match.Forfeit(TeamSide.B, " they rage quit ");
            match.Forfeit(TeamSide.A, string.Empty);

            Assert.Equal(MatchPhase.MatchOver, match.Phase);
            Assert.Equal(TeamSide.A, match.Winner);
            Assert.Equal(1, output.Count(RefLines.Forfeited("yellow", "they rage quit")));
            Assert.Equal(1, output.Count(RefLines.Forfeit("white")));
            Assert.Equal(0, output.Count(RefLines.Forfeit("yellow")));
            Assert.False(match.CanUndoRound);
        }

        [Fact]
        public void LosingMasterMidHalfDiscardsIt()
        {
            var live = GoLive(0f);
            match.Tick(Field(live + 40f, false, Placed(TeamSide.A)));
            Assert.Equal(MatchPhase.NeedMaster, match.Phase);
            Assert.False(Allows("a1", "b1"));
            Assert.Equal(1, output.Count(RefLines.RejoinForMaster()));

            match.Tick(Field(live + 60f, false, Placed(TeamSide.A)));
            Assert.Equal(1, output.Count(RefLines.RejoinForMaster()));

            match.Tick(Field(live + 70f, false, Placed(TeamSide.A)));
            Assert.Equal(2, output.Count(RefLines.RejoinForMaster()));

            match.Tick(Field(live + 75f, true, Placed(TeamSide.A)));
            Assert.Equal(MatchPhase.Positioning, match.Phase);
            Assert.Equal(0, match.ScoreA);
            Assert.Equal(0, match.ScoreB);
            Assert.Equal(1, match.Round);
            Assert.Equal(TeamSide.A, match.Running);
            Assert.Equal(0, output.Count(RefLines.RanFor("white", 40f)));
        }

        [Fact]
        public void StartWithoutMasterWaitsForMaster()
        {
            match.Start(Field(0f, false, Placed(TeamSide.A)));
            Assert.Equal(MatchPhase.NeedMaster, match.Phase);
            Assert.Equal(1, output.Count(RefLines.RejoinForMaster()));
            Assert.Empty(output.Tagged);

            match.Tick(Field(5f, true, Placed(TeamSide.A)));
            Assert.Equal(MatchPhase.Positioning, match.Phase);
            Assert.Equal(new[] { "b1", "b2" }, output.Tagged.Last());
        }

        [Fact]
        public void PauseDiscardsHalfAndResumeRestartsIt()
        {
            var live = GoLive(0f);
            match.Pause();
            Assert.Equal(MatchPhase.Paused, match.Phase);
            Assert.False(Allows("a1", "b1"));

            match.Tick(Field(live + 1000f, true, Placed(TeamSide.A, "a2")));
            Assert.Equal(MatchPhase.Paused, match.Phase);
            Assert.Equal(0f, match.GraceRemaining);

            match.Resume(Field(live + 1001f, true, Placed(TeamSide.A)));
            Assert.Equal(MatchPhase.Positioning, match.Phase);
            Assert.Equal(TeamSide.A, match.Running);
            Assert.Equal(1, match.Round);
        }

        [Fact]
        public void ManualPauseSurvivesMasterLoss()
        {
            var live = GoLive(0f);
            match.Pause();
            match.Tick(Field(live + 5f, false, Placed(TeamSide.A)));
            Assert.Equal(MatchPhase.NeedMaster, match.Phase);
            Assert.Equal(1, output.Count(RefLines.RejoinForMaster()));
            var taggedCalls = output.Tagged.Count;

            match.Tick(Field(live + 10f, true, Placed(TeamSide.A)));
            Assert.Equal(MatchPhase.Paused, match.Phase);

            match.Tick(Field(live + 20f, true, Placed(TeamSide.A)));
            Assert.Equal(MatchPhase.Paused, match.Phase);
            Assert.Equal(taggedCalls, output.Tagged.Count);
            Assert.Equal(1, output.Count("Runners Run"));

            match.Resume(Field(live + 21f, true, Placed(TeamSide.A)));
            Assert.Equal(MatchPhase.Positioning, match.Phase);
            Assert.Equal(taggedCalls + 1, output.Tagged.Count);
        }

        [Fact]
        public void PauseDuringNeedMasterHoldsAfterMasterReturns()
        {
            var live = GoLive(0f);
            match.Tick(Field(live + 5f, false, Placed(TeamSide.A)));
            match.Pause();

            match.Tick(Field(live + 10f, false, Placed(TeamSide.A)));
            Assert.Equal(MatchPhase.NeedMaster, match.Phase);
            Assert.Equal(1, output.Count(RefLines.RejoinForMaster()));

            match.Tick(Field(live + 35f, false, Placed(TeamSide.A)));
            Assert.Equal(2, output.Count(RefLines.RejoinForMaster()));

            match.Tick(Field(live + 40f, true, Placed(TeamSide.A)));
            Assert.Equal(MatchPhase.Paused, match.Phase);

            match.Resume(Field(live + 41f, true, Placed(TeamSide.A)));
            Assert.Equal(MatchPhase.Positioning, match.Phase);
        }

        [Fact]
        public void StopSilencesTheReferee()
        {
            Start();
            match.Stop();
            var said = output.Said.Count;

            match.Tick(Field(5f, true, Elsewhere("a1"), Elsewhere("a2"), Elsewhere("b1"), Elsewhere("b2")));
            match.Tick(Field(50f, false));
            Assert.Equal(MatchPhase.Stopped, match.Phase);
            Assert.Equal(said, output.Said.Count);
        }

        [Fact]
        public void SpectatorsPresentAtStartAreLeftAlone()
        {
            match = NewMatch(new MatchSettings(), new Contestant("s1", "s1", Red));
            var spectator = new PlayerSnapshot("s1", false, false, false, "s1");
            match.Start(Field(0f, true, Placed(TeamSide.A).Append(spectator).ToArray()));
            match.Tick(Field(1f, true, Placed(TeamSide.A).Append(spectator).ToArray()));

            Assert.Equal(0, output.Count(RefLines.JoinedLate("s1")));
            Assert.Empty(output.ForcedTags);
            Assert.Empty(output.Frozen);
            Assert.DoesNotContain("s1", output.Tagged.Last());
        }

        [Fact]
        public void HalfTimeIsTakenFromTheLastApprovedTag()
        {
            var live = GoLive(0f);
            Assert.True(match.IsTagAllowed(new TagAttempt("a1", "b1", live + 40f)));
            Assert.True(match.IsTagAllowed(new TagAttempt("a2", "b2", live + 50.2f)));
            match.Tick(Field(live + 50.5f, true, OnConcrete("a1"), Elsewhere("a2", true), AtTable("b1"), AtTable("b2")));
            Assert.True(match.IsTagAllowed(new TagAttempt("a2", "b1", live + 51f)));
            match.Tick(Field(live + 51.9f, true, RunnersTagged(TeamSide.A)));

            Assert.Equal(1, output.Count(RefLines.RanFor("white", 50.2f)));
            Assert.Equal(50.2f, output.Clocks.Last(), 3);
        }

        [Fact]
        public void HalfTimeFollowsTheTagTheGameActuallyApplied()
        {
            var live = GoLive(0f);
            Assert.True(match.IsTagAllowed(new TagAttempt("a1", "b1", live + 40f)));
            Assert.True(match.IsTagAllowed(new TagAttempt("a1", "b1", live + 70f)));
            Assert.True(match.IsTagAllowed(new TagAttempt("a2", "b2", live + 50f)));
            match.Tick(Field(live + 70.5f, true, RunnersTagged(TeamSide.A)));

            Assert.Equal(1, output.Count(RefLines.RanFor("white", 70f)));
        }

        [Fact]
        public void ScoreCorrectionReachingFirstToEndsTheMatch()
        {
            match = NewMatch(new MatchSettings { FirstTo = 2 });
            Start();

            match.AdjustScore(TeamSide.A, 1);
            Assert.Null(match.Winner);
            Assert.NotEqual(MatchPhase.MatchOver, match.Phase);

            match.AdjustScore(TeamSide.A, 1);

            Assert.Equal(TeamSide.A, match.Winner);
            Assert.Equal(MatchPhase.MatchOver, match.Phase);
            Assert.Equal(1, output.Count(RefLines.MatchWinner("white")));
            Assert.False(match.CanAdjustScore);
        }

        [Fact]
        public void RefereeCanRestartTheHalf()
        {
            GoLive(0f);
            match.ReplayHalf(Field(20f, true, Placed(TeamSide.A)));

            Assert.Equal(1, output.Count(RefLines.HalfRestarted()));
            Assert.Equal(MatchPhase.Positioning, match.Phase);
            Assert.Equal(TeamSide.A, match.Running);
            Assert.Equal(1, match.Round);
        }

        [Fact]
        public void RefereeCanEndTheHalfNow()
        {
            var live = GoLive(0f);
            match.EndHalfNow(Field(live + 30f, true, Placed(TeamSide.A)));

            Assert.Equal(1, output.Count(RefLines.RanFor("white", 30f)));
            Assert.Equal(TeamSide.B, match.Running);
            Assert.False(match.CanEndHalf);
        }

        [Fact]
        public void RunnersSwapOnlyBeforeTheRoundsFirstHalfIsPlayed()
        {
            Start();
            Assert.True(match.CanSwapRunners);
            match.SwapRunners(Field(1f, true, Placed(TeamSide.B)));
            Assert.Equal(TeamSide.B, match.Running);
            Assert.Equal(1, output.Count(RefLines.Roles("yellow", "white")));

            PlayHalf(2f, 95f);
            Assert.Equal(TeamSide.A, match.Running);
            Assert.False(match.CanSwapRunners);
        }

        [Fact]
        public void ScoreCanBeCorrectedButNotBelowZero()
        {
            Start();
            match.AdjustScore(TeamSide.B, 1);
            match.AdjustScore(TeamSide.A, -1);

            Assert.Equal(0, match.ScoreA);
            Assert.Equal(1, match.ScoreB);
            Assert.Equal((0, 1), output.Scores.Last());
            Assert.Equal(2, output.Count(RefLines.ScoreCorrected()));
        }

        [Fact]
        public void UndoingARoundRestoresScoreRoundAndRunner()
        {
            var time = PlayHalf(0f, 95f);
            PlayHalf(time, 60f);
            Assert.Equal(2, match.Round);

            match.UndoRound(Field(500f, true, Placed(TeamSide.A)));

            Assert.Equal(1, match.Round);
            Assert.Equal(0, match.ScoreA);
            Assert.Equal((0, 0), output.Scores.Last());
            Assert.Equal(TeamSide.A, match.Running);
            Assert.Equal(MatchPhase.Positioning, match.Phase);
            Assert.Equal(1, output.Count(RefLines.RoundUndone(1)));
            Assert.False(match.CanUndoRound);
        }

        [Fact]
        public void UndoingTheDecidingRoundReopensTheMatch()
        {
            match = NewMatch(new MatchSettings { FirstTo = 1 });
            var time = PlayHalf(0f, 95f);
            PlayHalf(time, 60f);
            Assert.Equal(MatchPhase.MatchOver, match.Phase);

            match.UndoRound(Field(500f, true, Placed(TeamSide.A)));

            Assert.Null(match.Winner);
            Assert.Equal(MatchPhase.Positioning, match.Phase);
        }

        [Fact]
        public void TieWindowComesFromTheSettings()
        {
            match = NewMatch(new MatchSettings { TieWindow = 0.5f });
            var time = PlayHalf(0f, 95f);
            PlayHalf(time, 96f);

            Assert.Equal(0, output.Count(RefLines.Replay(1, 0.5f)));
            Assert.Equal(1, match.ScoreB);
        }

        [Fact]
        public void FirstRunnerOpensEveryRound()
        {
            var time = PlayHalf(0f, 95f);
            time = PlayHalf(time, 60f);
            Assert.Equal(2, match.Round);
            Assert.Equal(TeamSide.A, match.Running);

            time = PlayHalf(time, 95f);
            PlayHalf(time, 96f);
            Assert.Equal(1, output.Count(RefLines.Replay(2, 2f)));
            Assert.Equal(TeamSide.A, match.Running);
        }

        [Fact]
        public void MarksEachStepOfTheHalfForReplays()
        {
            var time = PlayHalf(0f, 95f);
            PlayHalf(time, 60f);

            Assert.Equal(new[]
            {
                RefereeMarks.Encode(RefereeMark.RunnersRun, 1), RefereeMarks.Encode(RefereeMark.TaggersTag, 1), RefereeMarks.Encode(RefereeMark.HalfOver, 1),
                RefereeMarks.Encode(RefereeMark.RunnersRun, 1), RefereeMarks.Encode(RefereeMark.TaggersTag, 1), RefereeMarks.Encode(RefereeMark.HalfOver, 1),
                RefereeMarks.Encode(RefereeMark.RoundOver, 1)
            }, output.Marks);
            Assert.Equal("Round 1: Taggers Tag", RefereeMarks.Describe(RefereeMarks.Encode(RefereeMark.TaggersTag, 1)));
        }

        [Fact]
        public void CustomTeamNamesReplaceColourNames()
        {
            match = NewMatch(new MatchSettings { NameA = " Apex " });

            Assert.Equal("Apex", match.TeamName(TeamSide.A));
            Assert.Equal("yellow", match.TeamName(TeamSide.B));
        }

        [Fact]
        public void TeamNameIsColourName()
        {
            Assert.Equal("white", match.TeamName(TeamSide.A));
            Assert.Equal("yellow", match.TeamName(TeamSide.B));
        }

        [Fact]
        public void SpeaksHalfTimesInWholeSeconds()
        {
            Assert.Equal("white team ran for 1 minute 35 seconds", RefLines.RanFor("white", 95.9f));
            Assert.Equal("yellow team ran for 48 seconds", RefLines.RanFor("yellow", 48.2f));
            Assert.Equal("white team ran for 3 minutes", RefLines.RanFor("white", 180f));
            Assert.Equal("white team ran for 2 minutes 1 second", RefLines.RanFor("white", 121f));
            Assert.Equal("white team ran for 59 seconds", RefLines.RanFor("white", 59.97f));
        }

        [Fact]
        public void SpeaksGraceInWholeSeconds()
        {
            Assert.Equal("a2 left, 5 minutes to rejoin", RefLines.Left("a2", 300f));
            Assert.Equal("3 minutes 21 seconds left to rejoin", RefLines.GraceLeft(201.7f));
        }

        [Fact]
        public void LateJoinerIsAskedToLeaveOnceAndKeptTaggedAndFrozen()
        {
            Start();
            var untagged = new PlayerSnapshot("c1", false, false, false, "c1");
            var tagged = new PlayerSnapshot("c1", false, false, true, "c1");
            match.Tick(Field(1f, true, Placed(TeamSide.A).Append(untagged).ToArray()));
            match.Tick(Field(2f, true, Placed(TeamSide.A).Append(tagged).ToArray()));
            match.Tick(Field(3.1f, true, Placed(TeamSide.A).Append(tagged).ToArray()));

            Assert.Equal(1, output.Count(RefLines.JoinedLate("c1")));
            Assert.Equal(new[] { "c1" }, output.ForcedTags);
            Assert.Equal(new[] { "c1", "c1" }, output.Frozen);
            Assert.False(Allows("a1", "c1"));
        }

        [Fact]
        public void CountsDownBeforeEachStartCall()
        {
            Start();
            var placed = Placed(TeamSide.A);
            foreach (var time in new[] { 1f, 2f, 3f, 10f, 11f, 12f, 13f })
                match.Tick(Field(time, true, placed));

            Assert.Equal(new[] { "3", "2", "1", RefLines.RunnersRun, "3", "2", "1", RefLines.TaggersTag }, output.Calls);
        }

        [Fact]
        public void PreparesTheCountdownBeforeAnyOtherLine()
        {
            Assert.Equal(new[] { "3", "2", "1" }, match.LinesToPrepare.Take(3));
        }

        [Fact]
        public void SubFillsLeaversSpotAndEndsGracePause()
        {
            Start();
            match.Tick(Field(1f, true, Placed(TeamSide.A, "a2")));
            Assert.Equal(MatchPhase.Paused, match.Phase);

            match.Substitute(Sub, "a2", Field(2f, true, With(Placed(TeamSide.A, "a2"), Elsewhere("c1"))));
            Assert.Equal(1, output.Count(RefLines.SubIn("c1", "a2", "white")));
            Assert.Contains(match.Roster, player => player.Key == "c1");
            Assert.DoesNotContain(match.Roster, player => player.Key == "a2");
            Assert.Equal(TeamSide.A, match.SideOf("c1"));

            match.Tick(Field(3f, true, With(Placed(TeamSide.A, "a2"), OnConcrete("c1"))));
            Assert.Equal(MatchPhase.Positioning, match.Phase);
            Assert.Equal(0f, match.GraceRemaining);
            Assert.Equal(0, output.Count(RefLines.ShortHanded()));
        }

        [Fact]
        public void SubDuringPositioningRestartsPositioning()
        {
            Start();
            match.Substitute(Sub, "a2", Field(1f, true, With(Placed(TeamSide.A, "a2"), Elsewhere("c1"))));

            Assert.Equal(MatchPhase.Positioning, match.Phase);
            Assert.Equal(new[] { "c1" }, match.OutOfPlace);
        }

        [Fact]
        public void SwappedOutPlayerBecomesSpectator()
        {
            Start();
            match.Substitute(Sub, "a2", Field(1f, true, With(Placed(TeamSide.A), Elsewhere("c1"))));
            match.Tick(Field(2f, true, With(Placed(TeamSide.A), OnConcrete("c1"))));
            match.Tick(Field(4f, true, With(Placed(TeamSide.A), OnConcrete("c1"))));

            Assert.Equal(0, output.Count(RefLines.JoinedLate("a2")));
            Assert.DoesNotContain("a2", output.ForcedTags);
            Assert.DoesNotContain("a2", output.Frozen);
        }

        [Fact]
        public void SubStartsWithoutPlayerWarnings()
        {
            match = NewMatch(new MatchSettings { WarningScope = WarningScope.Player });
            Start();
            match.IssueWarning("a2");
            match.Substitute(Sub, "a2", Field(1f, true, With(Placed(TeamSide.A), Elsewhere("c1"))));

            Assert.Equal(0, match.WarningsAgainst(TeamSide.A, "c1"));
            Assert.Equal(1, match.WarningsAgainst(TeamSide.A, "a2"));
            Assert.Equal("a2", match.NameOf("a2"));
        }

        [Fact]
        public void BenchedPlayerCannotBeSwappedOut()
        {
            match = NewMatch(new MatchSettings { WarningScope = WarningScope.Player, Warnings = 0, WarningPenalty = WarningPenalty.SitOut });
            Start();
            match.IssueWarning("a2");
            Assert.Contains("a2", match.Benched);
            Assert.False(match.CanSwapOut("a2"));

            match.Substitute(Sub, "a2", Field(1f, true, With(Placed(TeamSide.A), Elsewhere("c1"))));
            Assert.Contains(match.Roster, player => player.Key == "a2");
            Assert.False(match.IsOnRoster("c1"));
            Assert.Equal(0, output.Count(RefLines.SubIn("c1", "a2", "white")));
        }

        [Fact]
        public void SubDuringGraceKeepsWaitingForOtherLeaver()
        {
            Start();
            match.Tick(Field(1f, true, Placed(TeamSide.A, "a2", "b2")));
            match.Substitute(Sub, "a2", Field(2f, true, With(Placed(TeamSide.A, "a2", "b2"), Elsewhere("c1"))));
            match.Tick(Field(3f, true, With(Placed(TeamSide.A, "a2", "b2"), OnConcrete("c1"))));

            Assert.Equal(MatchPhase.Paused, match.Phase);
            Assert.Equal(298f, match.GraceRemaining);
        }

        [Fact]
        public void SubDuringLiveHalfWaitsForNextHalf()
        {
            var live = GoLive(0f);
            match.Substitute(Sub, "a2", Field(live + 1f, true, With(Placed(TeamSide.A), Elsewhere("c1"))));

            Assert.Equal(1, output.Count(RefLines.SubNextHalf("c1", "a2")));
            Assert.Single(match.QueuedSwaps);
            Assert.True(match.IsOnRoster("a2"));
            Assert.True(Allows("a2", "b1"));

            match.Tick(Field(live + 180f, true, With(Placed(TeamSide.A), Elsewhere("c1"))));
            Assert.Equal(1, output.Count(RefLines.SubIn("c1", "a2", "white")));
            Assert.True(match.IsOnRoster("c1"));
            Assert.False(match.IsOnRoster("a2"));
            Assert.Empty(match.QueuedSwaps);
        }

        [Fact]
        public void QueuedSubIsDroppedWhenIncomingLeaves()
        {
            var live = GoLive(0f);
            match.Substitute(Sub, "a2", Field(live + 1f, true, With(Placed(TeamSide.A), Elsewhere("c1"))));
            match.Tick(Field(live + 2f, true, Placed(TeamSide.A)));

            Assert.Equal(1, output.Count(RefLines.SubOff("c1", "a2")));
            Assert.Empty(match.QueuedSwaps);
            Assert.True(match.IsOnRoster("a2"));
        }

        [Fact]
        public void QueuedSubIsDroppedWhenOutgoingIsBenched()
        {
            match = NewMatch(new MatchSettings { WarningScope = WarningScope.Player, Warnings = 0, WarningPenalty = WarningPenalty.SitOut });
            var live = GoLive(0f);
            match.Substitute(Sub, "a2", Field(live + 1f, true, With(Placed(TeamSide.A), Elsewhere("c1"))));
            match.IssueWarning("a2");
            match.Tick(Field(live + 180f, true, With(Placed(TeamSide.A), Elsewhere("c1"))));

            Assert.Equal(1, output.Count(RefLines.SubOff("c1", "a2")));
            Assert.True(match.IsOnRoster("a2"));
            Assert.False(match.IsOnRoster("c1"));
            Assert.Empty(match.QueuedSwaps);
        }

        [Fact]
        public void SecondSubForSamePlayerIsRefused()
        {
            var live = GoLive(0f);
            match.Substitute(Sub, "a2", Field(live + 1f, true, With(Placed(TeamSide.A), Elsewhere("c1"))));

            Assert.False(match.CanSubstitute("d1", "a2"));
            Assert.False(match.CanSubstitute("c1", "b2"));
            Assert.False(match.CanSwapOut("a2"));
        }

        [Fact]
        public void CancelledSubIsForgotten()
        {
            var live = GoLive(0f);
            match.Substitute(Sub, "a2", Field(live + 1f, true, With(Placed(TeamSide.A), Elsewhere("c1"))));
            match.CancelSwap("c1");

            Assert.Empty(match.QueuedSwaps);
            Assert.Equal(1, output.Count(RefLines.SubOff("c1", "a2")));
            match.Tick(Field(live + 180f, true, With(Placed(TeamSide.A), Elsewhere("c1"))));
            Assert.Equal(1, output.Count(RefLines.SubOff("c1", "a2")));
            Assert.True(match.IsOnRoster("a2"));
            Assert.False(match.IsOnRoster("c1"));
        }

        [Fact]
        public void QueuedSubsVoiceLinesArePrepared()
        {
            var live = GoLive(0f);
            match.Substitute(Sub, "a2", Field(live + 1f, true, With(Placed(TeamSide.A), Elsewhere("c1"))));

            Assert.Contains(RefLines.GoToTable("c1"), match.LinesToPrepare);
            Assert.Contains(RefLines.GoToConcrete("c1"), match.LinesToPrepare);
        }

        [Fact]
        public void SubDuringPositioningWithoutMasterWaitsForMaster()
        {
            Start();
            match.Substitute(Sub, "a2", Field(1f, false, With(Placed(TeamSide.A, "a2"), Elsewhere("c1"))));

            Assert.True(match.IsOnRoster("c1"));
            Assert.Equal(MatchPhase.NeedMaster, match.Phase);
        }

        [Fact]
        public void QueuedSubIsDroppedWhenIncomingIsGoneAtHalfEnd()
        {
            var live = GoLive(0f);
            match.Substitute(Sub, "a2", Field(live + 1f, true, With(Placed(TeamSide.A), Elsewhere("c1"))));
            match.EndHalfNow(Field(live + 5f, true, Placed(TeamSide.A)));

            Assert.Equal(1, output.Count(RefLines.SubOff("c1", "a2")));
            Assert.True(match.IsOnRoster("a2"));
            Assert.False(match.IsOnRoster("c1"));
            Assert.Empty(match.QueuedSwaps);
        }

        [Fact]
        public void GraceDoesNotRunDownWhilePausedByTheReferee()
        {
            Start();
            var absent = Placed(TeamSide.A, "a2");
            match.Tick(Field(1f, true, absent));
            match.Pause();

            match.Resume(Field(1000f, true, absent));
            Assert.Equal(300f, match.GraceRemaining);

            match.Tick(Field(1001f, true, absent));
            Assert.Equal(0, output.Count(RefLines.ShortHanded()));
            Assert.Equal(MatchPhase.Paused, match.Phase);
        }

        [Fact]
        public void GraceDoesNotRunDownWhileWaitingForTheMaster()
        {
            Start();
            var absent = Placed(TeamSide.A, "a2");
            match.Tick(Field(1f, true, absent));
            match.Tick(Field(100f, false, absent));
            Assert.Equal(MatchPhase.NeedMaster, match.Phase);

            match.Tick(Field(1000f, true, absent));

            Assert.Equal(MatchPhase.Paused, match.Phase);
            Assert.Equal(0, output.Count(RefLines.ShortHanded()));
            Assert.True(match.GraceRemaining > 0f);
        }

        [Fact]
        public void UndoingARoundDropsItsWarnings()
        {
            match = NewMatch(new MatchSettings { WarningScope = WarningScope.Player, Warnings = 5 });
            var time = PlayHalf(0f, 95f);
            match.IssueWarning("a1");
            Assert.Single(match.Warnings);
            PlayHalf(time, 60f);

            match.UndoRound(Field(500f, true, Placed(TeamSide.A)));

            Assert.Empty(match.Warnings);
        }

        [Fact]
        public void UndoingARoundBringsBackPlayersItsWarningsSatOut()
        {
            match = NewMatch(new MatchSettings { WarningScope = WarningScope.Player, Warnings = 0, WarningPenalty = WarningPenalty.SitOut });
            var time = PlayHalf(0f, 95f);
            match.IssueWarning("a1");
            Assert.True(match.IsBenched("a1"));
            PlayHalf(time, 60f);

            match.UndoRound(Field(500f, true, Placed(TeamSide.A)));

            Assert.False(match.IsBenched("a1"));
            Assert.Equal(1, output.Count(RefLines.BackIn("a1")));
        }

        [Fact]
        public void UndoingARoundKeepsPlayersSatOutBeforeIt()
        {
            match = NewMatch(new MatchSettings { WarningScope = WarningScope.Player, Warnings = 0, WarningPenalty = WarningPenalty.SitOut });
            var time = PlayHalf(0f, 95f);
            match.IssueWarning("a1");
            time = PlayHalf(PlayHalf(PlayHalf(time, 60f), 95f), 60f);
            Assert.Equal(3, match.Round);

            match.UndoRound(Field(time + 500f, true, Placed(TeamSide.A)));

            Assert.Equal(2, match.Round);
            Assert.True(match.IsBenched("a1"));
        }

        [Fact]
        public void TakingAPointAwayNeverEndsTheMatch()
        {
            match = NewMatch(new MatchSettings { FirstTo = 4 });
            Start();
            for (int i = 0; i < 3; i++) match.AdjustScore(TeamSide.A, 1);
            match.UpdateSettings(new MatchSettings { FirstTo = 2 });

            match.AdjustScore(TeamSide.A, -1);

            Assert.Equal(2, match.ScoreA);
            Assert.NotEqual(MatchPhase.MatchOver, match.Phase);
        }

        [Fact]
        public void PausingWithdrawsPositioningDirections()
        {
            match.Start(Field(0f, true, OnConcrete("a1"), AtTable("a2"), AtTable("b1"), AtTable("b2")));
            Assert.Contains(RefLines.GoToConcrete("a2"), output.Directions);

            match.Pause();

            Assert.Equal(new[] { RefLines.GoToConcrete("a2") }, output.Withdrawn);
        }

        [Fact]
        public void DepartureWithdrawsPositioningDirections()
        {
            match.Start(Field(0f, true, OnConcrete("a1"), AtTable("a2"), AtTable("b1"), AtTable("b2")));

            match.Tick(Field(1f, true, OnConcrete("a1"), AtTable("b1"), AtTable("b2")));

            Assert.Equal(MatchPhase.Paused, match.Phase);
            Assert.Equal(new[] { RefLines.GoToConcrete("a2") }, output.Withdrawn);
        }

        [Fact]
        public void SittingAPlayerOutWithdrawsTheirDirection()
        {
            match = NewMatch(new MatchSettings { WarningScope = WarningScope.Player, Warnings = 0, WarningPenalty = WarningPenalty.SitOut });
            match.Start(Field(0f, true, OnConcrete("a1"), AtTable("a2"), AtTable("b1"), AtTable("b2")));

            match.IssueWarning("a2");

            Assert.Contains(RefLines.GoToConcrete("a2"), output.Withdrawn);
        }

        private Match NewMatch(MatchSettings settings, params Contestant[] spectators)
        {
            var players = new[]
            {
                new Contestant("a1", "a1", White),
                new Contestant("b1", "b1", Yellow),
                new Contestant("a2", "a2", White),
                new Contestant("b2", "b2", Yellow)
            }.Concat(spectators).ToList();
            return new Match(settings, TeamPicker.Pick(players, TeamRules.ByColour(0.15f)), TeamSide.A, output);
        }

        private bool Allows(string tagged, string tagger) => match.IsTagAllowed(new TagAttempt(tagged, tagger, float.PositiveInfinity));

        private IEnumerable<string> SpokenCalls() => output.Calls.Where(call => !char.IsDigit(call[0]));

        private void Start()
        {
            match.Start(Field(0f, true, Placed(TeamSide.A)));
            match.Tick(Field(0f, true, Placed(TeamSide.A)));
        }

        private float GoLive(float time, params string[] absent)
        {
            if (match.Phase == MatchPhase.Stopped)
                match.Start(Field(time, true, Placed(TeamSide.A, absent)));

            match.Tick(Field(time, true, Placed(match.Running, absent)));
            match.Tick(Field(time + Settled, true, Placed(match.Running, absent)));
            match.Tick(Field(time + HeadStartOver, true, Placed(match.Running, absent)));
            return time + HeadStartOver;
        }

        private float PlayHalf(float time, float duration)
        {
            var live = GoLive(time);
            var running = match.Running;
            var players = duration >= 180f ? Placed(running) : RunnersTagged(running);
            match.Tick(Field(live + duration, true, players));
            return live + duration + 1f;
        }

        private static FieldSnapshot Field(float now, bool master = true, params PlayerSnapshot[] players)
        {
            return new FieldSnapshot(now, master, false, players.ToDictionary(p => p.Key));
        }

        private static FieldSnapshot Busy(float now, params PlayerSnapshot[] players)
        {
            return new FieldSnapshot(now, true, true, players.ToDictionary(p => p.Key));
        }

        private static PlayerSnapshot[] Placed(TeamSide running, params string[] absent)
        {
            return All(running)
                .Where(entry => !absent.Contains(entry.Key))
                .Select(entry => entry.Runs ? OnConcrete(entry.Key) : AtTable(entry.Key))
                .ToArray();
        }

        private static PlayerSnapshot[] RunnersTagged(TeamSide running)
        {
            return All(running).Select(entry => Elsewhere(entry.Key, entry.Runs)).ToArray();
        }

        private static IEnumerable<(string Key, bool Runs)> All(TeamSide running)
        {
            yield return ("a1", running == TeamSide.A);
            yield return ("a2", running == TeamSide.A);
            yield return ("b1", running == TeamSide.B);
            yield return ("b2", running == TeamSide.B);
        }

        private static Contestant Sub => new Contestant("c1", "c1", White);

        private static PlayerSnapshot[] With(PlayerSnapshot[] players, PlayerSnapshot extra) => players.Append(extra).ToArray();

        private static PlayerSnapshot AtTable(string key) => new PlayerSnapshot(key, true, false, false);

        private static PlayerSnapshot OnConcrete(string key) => new PlayerSnapshot(key, false, true, false);

        private static PlayerSnapshot Elsewhere(string key, bool tagged = false) => new PlayerSnapshot(key, false, false, tagged);

        private sealed class RecordingOutput : IRefereeOutput
        {
            public List<string> ForcedTags { get; } = new List<string>();

            public List<string> Frozen { get; } = new List<string>();

            public void Tag(string key) => ForcedTags.Add(key);

            public void Freeze(string key) => Frozen.Add(key);

            public List<string> Said { get; } = new List<string>();

            public List<string> Directions { get; } = new List<string>();

            public List<string> Calls { get; } = new List<string>();

            public List<string> Withdrawn { get; } = new List<string>();

            public List<string[]> Tagged { get; } = new List<string[]>();

            public List<float> Clocks { get; } = new List<float>();

            public List<(int A, int B)> Scores { get; } = new List<(int A, int B)>();

            public int Count(string line) => Said.Count(said => said == line);

            public void Say(string line) => Said.Add(line);

            public void Cue(string line) => Call(line);

            public void Direct(string line)
            {
                Directions.Add(line);
                Said.Add(line);
            }

            public void Call(string line)
            {
                Calls.Add(line);
                Said.Add(line);
            }

            public void Withdraw(string line) => Withdrawn.Add(line);

            public void SetTagged(IReadOnlyCollection<string> keys) => Tagged.Add(keys.OrderBy(key => key).ToArray());

            public void ShowClock(float seconds) => Clocks.Add(seconds);

            public void SetScore(int a, int b) => Scores.Add((a, b));

            public List<int> Marks { get; } = new List<int>();

            public void Mark(RefereeMark mark, int round) => Marks.Add(RefereeMarks.Encode(mark, round));
        }
    }
}
