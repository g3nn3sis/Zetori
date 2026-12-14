// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.History.Profile;

namespace Zetori.Tests.History.Profile
{
    public sealed class PlayHistoryTests
    {
        private static SessionRecord Round(int tags) =>
            new SessionRecord(new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc).AddDays(tags),
                600, tags, 2, 100.5, 120 - tags, tags);

        [Fact]
        public void PreviousBestsSurviveRecentHistoryLimit()
        {
            var history = new PlayHistory();
            for (int i = 1; i <= 7; i++) history = history.WithSession(Round(i));

            Assert.Equal(new[] { 7, 6, 5, 4, 3 }, history.Recent.Select(session => session.Tags));
            Assert.Equal(28, history.Lifetime.Tags);
            Assert.Equal(14, history.Lifetime.Tagged);
            Assert.Equal(703.5, history.Lifetime.Distance);
            Assert.Equal(4200d, history.Lifetime.Seconds);
            Assert.Equal(119f, history.Lifetime.BestRun);
            Assert.Equal(7f, history.Lifetime.TopSpeed);
            Assert.Equal(24d, history.Lifetime.TagsPerHour);
        }

        [Fact]
        public void EmptySessionDoesNotCreateHistory()
        {
            var history = new PlayHistory();
            Assert.Same(history, history.WithSession(default));
            Assert.Equal(0d, history.Lifetime.TagsPerHour);
        }

        [Fact]
        public void CheckpointsReplaceCurrentSessionWithoutDoubleCounting()
        {
            string path = Path.GetTempFileName();
            try
            {
                var history = new PlayHistory().WithSession(Round(1));
                history.WithSession(Round(2)).Save(path);
                history.WithSession(Round(3)).Save(path);
                var restored = PlayHistory.Load(path);
                Assert.Equal(4, restored.Lifetime.Tags);
                Assert.Equal(2, restored.Recent.Count);
                Assert.Equal(Round(3), restored.Recent[0]);
                Assert.Equal(Round(1), restored.Recent[1]);
                Assert.Single(history.Recent);
            }
            finally
            {
                File.Delete(path);
            }
        }

        [Fact]
        public void ClearingProfileErasesHistoryAndAllowsFreshSaves()
        {
            string path = Path.GetTempFileName();
            try
            {
                new PlayHistory().WithSession(Round(3)).Save(path);
                var cleared = PlayHistory.Clear(path);
                Assert.False(File.Exists(path));
                Assert.Empty(cleared.Recent);
                Assert.Equal(0, cleared.Lifetime.Tags);
                cleared.WithSession(Round(1)).Save(path);
                Assert.Equal(1, PlayHistory.Load(path).Lifetime.Tags);
            }
            finally
            {
                File.Delete(path);
            }
        }

        [Theory]
        [InlineData(0, "", 10)]
        [InlineData(9, "", 10)]
        [InlineData(10, "Bronze", 100)]
        [InlineData(100, "Silver", 1000)]
        [InlineData(1000, "Gold", 1000)]
        [InlineData(1001, "Gold", 1000)]
        public void TaggerAdvancesAtExactThreshold(int tags, string earned, int target)
        {
            var record = new SessionRecord(DateTime.UtcNow, 600, tags, 0, 0, 0, 0);
            var badge = BadgeProgress.Tagger(record);
            Assert.Equal(earned, badge.Earned);
            Assert.Equal(target, badge.Target);
            Assert.Equal(Math.Min(1f, (float)tags / target), badge.Fraction);
        }

        [Fact]
        public void ExplorerUsesTotalDistanceButSurvivorNeedsOneContinuousRun()
        {
            var record = new SessionRecord(DateTime.UtcNow, 600, 0, 0, 500, 60, 0);
            var lifetime = record.Combine(record);
            Assert.Equal("Bronze", BadgeProgress.Explorer(lifetime).Earned);
            Assert.Equal("Bronze", BadgeProgress.Survivor(lifetime).Earned);
            Assert.Equal(0.5f, BadgeProgress.Survivor(lifetime).Fraction);
        }

        [Fact]
        public void UnsupportedAndTruncatedProfilesAreRejectedWithoutOverwrite()
        {
            string path = Path.GetTempFileName();
            try
            {
                File.WriteAllBytes(path, BitConverter.GetBytes(2));
                Assert.Throws<InvalidDataException>(() => PlayHistory.Load(path));
                Assert.Equal(BitConverter.GetBytes(2), File.ReadAllBytes(path));
                File.WriteAllBytes(path, BitConverter.GetBytes(1));
                Assert.Throws<EndOfStreamException>(() => PlayHistory.Load(path));
            }
            finally
            {
                File.Delete(path);
            }
        }
    }
}
