// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Cheats.Signals;

namespace Zetori.Tests.Cheats.Signals
{
    public sealed class RawStatsWatchTests
    {
        private static readonly RawStats Plain = new RawStats(0x0000_005A_0048_0028, 0);
        private static readonly RawStats Tweaked = new RawStats(0x0000_005A_0048_0028, 8);

        [Fact]
        public void TheFirstStatsAreNew()
        {
            Assert.True(new RawStatsWatch().IsNew(0f, Plain));
        }

        [Fact]
        public void RepeatedSettingsAreNotNew()
        {
            var watch = new RawStatsWatch();
            watch.IsNew(0f, Plain);
            Assert.False(watch.IsNew(60f, new RawStats(0x0000_005A_0047_0031, 0)));
        }

        [Fact]
        public void ChangedSettingsAreNew()
        {
            var watch = new RawStatsWatch();
            watch.IsNew(0f, Plain);
            Assert.True(watch.IsNew(5f, Tweaked));
        }

        [Fact]
        public void AChangeRightAfterAnotherWaitsForTheInterval()
        {
            var watch = new RawStatsWatch();
            watch.IsNew(0f, Plain);
            Assert.False(watch.IsNew(RawStatsWatch.IntervalSeconds * 0.5f, Tweaked));
            Assert.True(watch.IsNew(RawStatsWatch.IntervalSeconds, Tweaked));
        }

        [Fact]
        public void ResettingMakesTheSameSettingsNewAgain()
        {
            var watch = new RawStatsWatch();
            watch.IsNew(10f, Plain);
            watch.Reset();
            Assert.True(watch.IsNew(10f, Plain));
        }
    }
}
