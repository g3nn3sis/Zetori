// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Sky.Live;

namespace Zetori.Tests.Sky.Live
{
    public sealed class SkyClockTests
    {
        private const float Frame = 1f / 60f;

        [Fact]
        public void StartsWhereTheGameIs()
        {
            var clock = new SkyClock();
            clock.Advance(0.7f, 12, Frame);
            Assert.Equal(0.7f, clock.Turn);
            Assert.Equal(12, clock.Plan.Night);
        }

        [Fact]
        public void AJumpGlidesTheShortWayAndArrives()
        {
            var clock = new SkyClock();
            clock.Advance(0.9f, 1, Frame);
            clock.Advance(0.1f, 1, Frame);
            Assert.InRange(clock.Turn, 0.9f, 1f);
            Assert.False(clock.Settled);
            for (int i = 0; i < 600; i++) clock.Advance(0.1f, 1, Frame);
            Assert.Equal(0.1f, clock.Turn, 3);
            Assert.True(clock.Settled);
        }

        [Fact]
        public void TheStarsNeverChangeWhileTheyAreOut()
        {
            var clock = new SkyClock();
            clock.Advance(0.75f, 1, Frame);
            clock.Advance(0.75f, 2, Frame);
            Assert.Equal(1, clock.Plan.Night);
            for (int i = 0; i < 600; i++) clock.Advance(0.2f, 2, Frame);
            Assert.Equal(2, clock.Plan.Night);
        }
    }
}
