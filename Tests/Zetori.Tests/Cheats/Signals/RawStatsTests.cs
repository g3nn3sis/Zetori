// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Cheats.Signals;

namespace Zetori.Tests.Cheats.Signals
{
    public sealed class RawStatsTests
    {
        private const long Ordinary = 0x0000_005A_0048_0028;

        [Fact]
        public void KnownNumbersAreReadFromTheirBits()
        {
            var stats = new RawStats(Ordinary, 0x2008);
            Assert.Equal(40, stats.Ping);
            Assert.Equal(72, stats.Fps);
            Assert.Equal(90, stats.TargetFps);
            Assert.Equal(0x2008, stats.NamedFlags);
        }

        [Fact]
        public void OrdinaryStatsLeaveTheUnusedBitsEmpty()
        {
            var stats = new RawStats(Ordinary, 0x3FFF);
            Assert.Equal(0, stats.UnusedStats);
            Assert.Equal(0, stats.UnusedFlags);
        }

        [Fact]
        public void BitsTheGameIgnoresAreReported()
        {
            var stats = new RawStats(unchecked((long)0x8004_005A_0048_0028), unchecked((int)0x8000_4008));
            Assert.Equal(0x8004, stats.UnusedStats);
            Assert.Equal(0x20001, stats.UnusedFlags);
            Assert.Equal(0x0008, stats.NamedFlags);
        }

        [Fact]
        public void AnUncappedTargetFrameRateDoesNotFillTheUnusedBits()
        {
            var stats = new RawStats(0x0000_FFFF_0048_0028, 0);
            Assert.Equal(-1, stats.TargetFps);
            Assert.Equal(0, stats.UnusedStats);
        }

        [Fact]
        public void PingAndFrameRateAreNotSettings()
        {
            Assert.True(new RawStats(Ordinary, 8).SameSettings(new RawStats(0x0000_005A_0047_0031, 8)));
        }

        [Theory]
        [InlineData(0x0000_0078_0048_0028, 8)]
        [InlineData(0x0001_005A_0048_0028, 8)]
        [InlineData(Ordinary, 12)]
        [InlineData(Ordinary, 0x4008)]
        public void ANewRefreshRateFlagOrUnusedBitIsADifferentSetting(long packed, int flags)
        {
            Assert.False(new RawStats(Ordinary, 8).SameSettings(new RawStats(packed, flags)));
        }

        [Fact]
        public void TheDescriptionShowsTheWholeNumbersAndTheUnusedBits()
        {
            var stats = new RawStats(0x0004_005A_0048_0028, 0x4008);
            Assert.Equal(
                "stats 0x0004005A00480028, flags 0x00004008, unused stats 0x0004, unused flags 0x00001, ping 40, FPS 72, target FPS 90",
                stats.ToString());
        }
    }
}
