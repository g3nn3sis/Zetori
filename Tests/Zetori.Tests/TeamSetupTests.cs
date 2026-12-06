// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.AutoRef.Rules;

namespace Zetori.Tests
{
    public sealed class TeamSetupTests
    {
        private readonly TeamSetup setup = new TeamSetup();
        private readonly RecordingOutput output = new RecordingOutput();

        private static TeamDetection Unready => TeamDetector.Detect(new[]
        {
            new Contestant("a", "Alice", new RefColor(1f, 1f, 1f)),
            new Contestant("b", "Bob", new RefColor(1f, 1f, 1f))
        }, 0.15f);

        private static TeamDetection Ready => TeamDetector.Detect(new[]
        {
            new Contestant("a", "Alice", new RefColor(1f, 1f, 1f)),
            new Contestant("b", "Bob", new RefColor(0f, 0.2f, 1f))
        }, 0.15f);

        [Fact]
        public void RemindsImmediatelyAndEveryTwentySeconds()
        {
            setup.Start();

            Assert.False(setup.Tick(Unready, 100f, output));
            Assert.Equal(RefLines.ChooseTeamColors, Assert.Single(output.Directions));
            Assert.False(setup.Tick(Unready, 119.99f, output));
            Assert.Single(output.Directions);
            Assert.False(setup.Tick(Unready, 120f, output));
            Assert.Equal(2, output.Directions.Count);
            Assert.False(setup.Tick(Unready, 139.99f, output));
            Assert.Equal(2, output.Directions.Count);
            Assert.False(setup.Tick(Unready, 140f, output));
            Assert.Equal(3, output.Directions.Count);
            Assert.True(setup.Waiting);
        }

        private static TeamDetection Uneven => TeamDetector.Detect(new[]
        {
            new Contestant("a", "Alice", new RefColor(1f, 1f, 1f)),
            new Contestant("b", "Bob", new RefColor(1f, 1f, 1f)),
            new Contestant("c", "Cara", new RefColor(1f, 1f, 1f)),
            new Contestant("d", "Dan", new RefColor(0f, 0.2f, 1f)),
            new Contestant("e", "Eve", new RefColor(0f, 0.2f, 1f))
        }, 0.15f);

        [Fact]
        public void UnevenTeamsAreToldAtOnceAndTheOldReminderIsWithdrawn()
        {
            setup.Start();
            setup.Tick(Unready, 100f, output);

            Assert.False(setup.Tick(Uneven, 101f, output));
            Assert.Equal(new[] { RefLines.ChooseTeamColors, Uneven.Reminder }, output.Directions);
            Assert.Equal(RefLines.ChooseTeamColors, Assert.Single(output.Withdrawn));

            Assert.True(setup.Tick(Ready, 102f, output));
            Assert.Equal(new[] { RefLines.ChooseTeamColors, Uneven.Reminder }, output.Withdrawn);
        }

        [Fact]
        public void AlreadyReadyTeamsStartWithoutReminder()
        {
            setup.Start();

            Assert.True(setup.Tick(Ready, 100f, output));
            Assert.False(setup.Waiting);
            Assert.Empty(output.Directions);
            Assert.False(setup.Tick(Ready, 101f, output));
        }

        [Theory]
        [InlineData(101f)]
        [InlineData(120f)]
        public void StartsAsSoonAsColorsBecomeDistinctAndWithdrawsReminder(float readyAt)
        {
            setup.Start();
            setup.Tick(Unready, 100f, output);

            Assert.True(setup.Tick(Ready, readyAt, output));
            Assert.False(setup.Waiting);
            Assert.Single(output.Directions);
            Assert.Equal(RefLines.ChooseTeamColors, Assert.Single(output.Withdrawn));
            Assert.False(setup.Tick(Ready, 140f, output));
            Assert.Single(output.Withdrawn);
        }

        [Fact]
        public void StoppedSetupNeitherRemindsNorStarts()
        {
            setup.Start();
            setup.Tick(Unready, 100f, output);
            setup.Stop();

            Assert.False(setup.Waiting);
            Assert.False(setup.Tick(Unready, 120f, output));
            Assert.False(setup.Tick(Ready, 121f, output));
            Assert.Single(output.Directions);
        }

        [Fact]
        public void RestartRemindsImmediately()
        {
            setup.Start();
            setup.Tick(Unready, 100f, output);
            setup.Stop();
            setup.Start();

            Assert.False(setup.Tick(Unready, 101f, output));
            Assert.Equal(2, output.Directions.Count);
        }

        [Fact]
        public void RepeatedStartDoesNotResetReminderTimer()
        {
            setup.Start();
            setup.Tick(Unready, 100f, output);
            setup.Start();

            Assert.False(setup.Tick(Unready, 101f, output));
            Assert.Single(output.Directions);
        }

        [Fact]
        public void SetupWaitsForStartRequest()
        {
            Assert.False(setup.Tick(Unready, 100f, output));
            Assert.False(setup.Tick(Ready, 101f, output));
            Assert.Empty(output.Directions);
        }

        private sealed class RecordingOutput : IRefereeOutput
        {
            public List<string> Directions { get; } = new List<string>();

            public List<string> Withdrawn { get; } = new List<string>();

            public void Direct(string line) => Directions.Add(line);

            public void Withdraw(string line) => Withdrawn.Add(line);

            public void Say(string line) => throw new InvalidOperationException();

            public void Call(string line) => throw new InvalidOperationException();

            public void Cue(string line) => throw new InvalidOperationException();

            public void SetTagged(IReadOnlyCollection<string> keys) => throw new InvalidOperationException();

            public void Tag(string key) => throw new InvalidOperationException();

            public void Freeze(string key) => throw new InvalidOperationException();

            public void ShowClock(float seconds) => throw new InvalidOperationException();

            public void SetScore(int a, int b) => throw new InvalidOperationException();

            public void Mark(RefereeMark mark, int round) => throw new InvalidOperationException();
        }
    }
}
