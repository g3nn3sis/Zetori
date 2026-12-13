// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.AutoRef.Rules;
using Zetori.AutoRef.Rules.Colors;
using Zetori.AutoRef.Rules.Teams;

namespace Zetori.Tests.AutoRef.Rules
{
    public sealed class RefereeSessionTests
    {
        private static readonly RefColor White = new RefColor(1f, 1f, 1f);
        private static readonly RefColor Yellow = new RefColor(1f, 1f, 0f);

        private readonly FakeHost host = new FakeHost();
        private readonly RefereeSession session;

        public RefereeSessionTests()
        {
            session = new RefereeSession(host, new SilentOutput());
            host.Players.AddRange(new[] { Player("a1", White), Player("a2", White), Player("b1", Yellow), Player("b2", Yellow) });
            host.Field = Positions(TeamSide.A);
        }

        [Fact]
        public void DisabledSessionDoesNotStart()
        {
            session.StartMatch();

            Assert.False(session.IsRunning);
            Assert.Equal("AutoRef is off.", session.Blocker);
        }

        [Fact]
        public void CannotEnableOutsideAPrivateRoom()
        {
            host.InPrivateRoom = false;

            session.Enable();

            Assert.False(session.Enabled);
        }

        [Fact]
        public void JoiningAPublicRoomDisables()
        {
            Begin();
            host.Room = "public";
            host.InPrivateRoom = false;

            session.Update(host.Now);

            Assert.False(session.Enabled);
            Assert.False(session.IsRunning);
        }

        [Fact]
        public void LeavingTheRoomKeepsItEnabled()
        {
            session.Enable();
            host.Room = string.Empty;
            host.InPrivateRoom = false;

            session.Update(host.Now);

            Assert.True(session.Enabled);
        }

        [Fact]
        public void BlockedSessionDoesNotStart()
        {
            session.Enable();
            host.Blocker = "AutoRef only works in Forest.";

            session.StartMatch();

            Assert.False(session.IsRunning);
            Assert.Equal(0, host.Engagements);
        }

        [Fact]
        public void ReadyTeamsStartTheMatchAndEngageTheGame()
        {
            Begin();

            Assert.NotNull(session.Current);
            Assert.Equal(MatchPhase.Positioning, session.Current!.Phase);
            Assert.Equal(1, host.Engagements);
            Assert.Contains(RefLines.RunnersRun, host.Prepared);
        }

        [Fact]
        public void WaitsForTeamsUntilDetectionIsReady()
        {
            host.Players.RemoveAt(3);
            session.Enable();
            session.StartMatch();
            Assert.True(session.WaitingForTeams);
            Assert.Null(session.Current);

            host.Players.Add(Player("b2", Yellow));
            Advance(1f);

            Assert.False(session.WaitingForTeams);
            Assert.NotNull(session.Current);
        }

        [Fact]
        public void WaitsForMasterBeforeStarting()
        {
            host.IsMaster = false;
            session.Enable();
            session.StartMatch();
            Assert.True(session.WaitingForMaster);

            host.IsMaster = true;
            Advance(1f);

            Assert.NotNull(session.Current);
        }

        [Fact]
        public void LeavingTheRoomStopsTheMatchAndReleasesTheGame()
        {
            Begin();

            host.Room = "elsewhere";
            Advance(1f);

            Assert.False(session.IsRunning);
            Assert.Equal(1, host.Releases);
            Assert.Null(host.AllowsTag);
        }

        [Fact]
        public void ChangingRoomClearsTheVoice()
        {
            session.Update(0f);
            var cleared = host.VoiceClears;

            host.Room = "elsewhere";
            session.Update(1f);

            Assert.Equal(cleared + 1, host.VoiceClears);
        }

        [Fact]
        public void TagHookAsksTheMatch()
        {
            Begin();

            Assert.NotNull(host.AllowsTag);
            Assert.False(host.AllowsTag!(new TagAttempt("a1", "b1", 0f)));
        }

        [Theory]
        [InlineData("Hazel", 1, 1f, (int)VoiceEffect.None)]
        [InlineData("", 3, 1f, (int)VoiceEffect.None)]
        [InlineData("", 1, 1.2f, (int)VoiceEffect.None)]
        [InlineData("", 1, 1f, (int)VoiceEffect.Radio)]
        public void VoiceChangePreparesTheLinesAgain(string voice, int rate, float pitch, int effect)
        {
            Begin();
            var prepared = host.Prepared.Count;

            host.Voice = new VoiceStyle(voice, rate, pitch, (VoiceEffect)effect);
            Advance(1f);

            Assert.Equal(prepared * 2, host.Prepared.Count);
        }

        [Fact]
        public void CoinTossPicksTheFirstRunnerWhenTeamsAreSet()
        {
            host.CoinToss = true;
            host.Toss = TeamSide.B;

            Begin();

            Assert.Equal(TeamSide.B, session.FirstRunner);
            Assert.Equal(TeamSide.B, session.Current!.Running);
        }

        [Fact]
        public void WithoutCoinTossTheChosenFirstRunnerStays()
        {
            host.Toss = TeamSide.B;

            Begin();

            Assert.Equal(TeamSide.A, session.Current!.Running);
        }

        [Fact]
        public void TossingTheCoinSetsTheFirstRunnerBeforeAMatch()
        {
            host.Toss = TeamSide.B;

            session.TossCoin();

            Assert.Equal(TeamSide.B, session.FirstRunner);
        }

        [Fact]
        public void FailingTickIsReportedNotThrown()
        {
            Begin();

            host.FailSnapshots = true;
            Advance(1f);

            Assert.Contains("autoref-tick", host.Reported);
            Assert.True(session.IsRunning);
        }

        [Fact]
        public void FinishedMatchReleasesTheGameAndUndoEngagesItAgain()
        {
            host.Settings.HeadStart = 1f;
            host.Settings.FirstTo = 1;
            PlayFullRound();

            Assert.Equal(MatchPhase.MatchOver, session.Current!.Phase);
            Assert.Equal(TeamSide.A, session.Current.Winner);
            Assert.False(session.IsRunning);
            Assert.Equal(1, host.Releases);

            host.Field = Positions(TeamSide.A);
            session.UndoRound();

            Assert.True(session.IsRunning);
            Assert.Equal(2, host.Engagements);
            Assert.Equal(MatchPhase.Positioning, session.Current.Phase);
        }

        [Fact]
        public void UndoIsRefusedAfterLeavingTheRoom()
        {
            host.Settings.HeadStart = 1f;
            host.Settings.FirstTo = 1;
            PlayFullRound();

            host.Room = "elsewhere";
            session.UndoRound();

            Assert.False(session.IsRunning);
            Assert.Equal(1, host.Engagements);
        }

        [Fact]
        public void NewScrimForgetsTheMatch()
        {
            Begin();
            session.FirstRunner = TeamSide.B;

            session.NewScrim();

            Assert.Null(session.Current);
            Assert.Equal(TeamSide.A, session.FirstRunner);
            Assert.False(session.Preview.Ready);
            Assert.True(host.TeamNamesCleared);
            Assert.True(host.ScoreboardCleared);
        }

        [Fact]
        public void ResetTeamsClearsEveryPick()
        {
            session.Enable();
            session.Pin("a1", TeamPin.B);
            session.Pin("b1", TeamPin.Out);
            Advance(0f);
            Assert.Contains(session.Preview.B, player => player.Key == "a1");

            session.ResetTeams();
            Advance(0.1f);

            Assert.Empty(session.Pins);
            Assert.Contains(session.Preview.A, player => player.Key == "a1");
            Assert.Contains(session.Preview.B, player => player.Key == "b1");
        }

        [Fact]
        public void ResetTeamsIsRefusedOnceTeamsAreLocked()
        {
            session.Enable();
            session.Pin("a1", TeamPin.A);
            session.StartMatch();
            Assert.True(session.TeamsLocked);

            session.ResetTeams();

            Assert.Equal(TeamPin.A, session.Pins["a1"]);
        }

        private void PlayFullRound()
        {
            Begin();
            Advance(1f);
            Advance(4.1f);
            Advance(5.2f);
            Advance(15.2f, Out("a1", true), Out("a2", true), Out("b1"), Out("b2"));
            Advance(16f, Positions(TeamSide.B));
            Advance(19.1f);
            Advance(20.2f);
            Advance(21.2f, Out("a1"), Out("a2"), Out("b1", true), Out("b2", true));
        }

        [Fact]
        public void SubPreparesTheSubsVoiceLines()
        {
            Begin();
            host.Players.Add(Player("c1", White));
            host.Field = Positions(TeamSide.A).Append(new PlayerSnapshot("c1", false, false, false, "c1")).ToArray();

            session.Substitute("c1", "a2");

            Assert.True(session.Current!.IsOnRoster("c1"));
            Assert.Contains(RefLines.GoToTable("c1"), host.Prepared);
        }

        private void Begin()
        {
            session.Enable();
            session.StartMatch();
        }

        private void Advance(float now, params PlayerSnapshot[] field)
        {
            if (field.Length > 0)
                host.Field = field;
            host.Now = now;
            session.Update(now);
        }

        private static PlayerSnapshot[] Positions(TeamSide running)
        {
            return new[]
            {
                Placed("a1", running == TeamSide.A),
                Placed("a2", running == TeamSide.A),
                Placed("b1", running == TeamSide.B),
                Placed("b2", running == TeamSide.B)
            };
        }

        private static PlayerSnapshot Placed(string key, bool runs) => new PlayerSnapshot(key, !runs, runs, false, key);

        private static PlayerSnapshot Out(string key, bool tagged = false) => new PlayerSnapshot(key, false, false, tagged, key);

        private static Contestant Player(string key, RefColor color) => new Contestant(key, key, color);

        private sealed class FakeHost : IRefereeHost
        {
            public List<Contestant> Players { get; } = new List<Contestant>();

            public PlayerSnapshot[] Field { get; set; } = Array.Empty<PlayerSnapshot>();

            public MatchSettings Settings { get; } = new MatchSettings();

            public List<string> Prepared { get; } = new List<string>();

            public List<string> Reported { get; } = new List<string>();

            public Func<TagAttempt, bool>? AllowsTag { get; private set; }

            public int Engagements { get; private set; }

            public int Releases { get; private set; }

            public int VoiceClears { get; private set; }

            public bool TeamNamesCleared { get; private set; }

            public bool ScoreboardCleared { get; private set; }

            public bool FailSnapshots { get; set; }

            public float Now { get; set; }

            public string Room { get; set; } = "scrim";

            public string? Blocker { get; set; }

            public bool IsMaster { get; set; } = true;

            public bool InPrivateRoom { get; set; } = true;

            public TeamRules TeamRules => TeamRules.ByColour(0.1f);

            public VoiceStyle Voice { get; set; } = new VoiceStyle(string.Empty, 1, 1f, VoiceEffect.None);

            public bool CoinToss { get; set; }

            public TeamSide Toss { get; set; } = TeamSide.A;

            public TeamSide TossCoin() => Toss;

            MatchSettings IRefereeHost.Settings() => Settings;

            public IReadOnlyList<Contestant> Contestants() => Players.ToList();

            public FieldSnapshot Snapshot(float now)
            {
                if (FailSnapshots)
                    throw new InvalidOperationException("No rigs.");
                return new FieldSnapshot(now, IsMaster, false, Field.ToDictionary(player => player.Key));
            }

            public void PrepareLine(string line) => Prepared.Add(line);

            public void ClearVoice() => VoiceClears++;

            public void ClearTeamNames() => TeamNamesCleared = true;

            public void ClearScoreboard() => ScoreboardCleared = true;

            public void Engage(string nameA, string nameB, int scoreA, int scoreB, Func<TagAttempt, bool> allowsTag)
            {
                Engagements++;
                AllowsTag = allowsTag;
            }

            public void Release()
            {
                Releases++;
                AllowsTag = null;
            }

            public void Report(Exception error, string context) => Reported.Add(context);

            public void ReportOnce(string key, Exception error, string context) => Reported.Add(key);
        }

        private sealed class SilentOutput : IRefereeOutput
        {
            public void Say(string line) { }

            public void Direct(string line) { }

            public void Call(string line) { }

            public void Cue(string line) { }

            public void Withdraw(string line) { }

            public void SetTagged(IReadOnlyCollection<string> keys) { }

            public void Tag(string key) { }

            public void Freeze(string key) { }

            public void ShowClock(float seconds) { }

            public void SetScore(int a, int b) { }

            public void Mark(RefereeMark mark, int round) { }
        }
    }
}
