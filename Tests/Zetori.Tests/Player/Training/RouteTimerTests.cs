// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Player.Training;

namespace Zetori.Tests.Player.Training
{
    public sealed class RouteTimerTests
    {
        [Fact]
        public void FinishRequiresLeavingStartAndOnlyCountsOnce()
        {
            var timer = new RouteTimer();
            timer.Advance(1f, 10f, 0f, 10f);
            Assert.Equal(0f, timer.BestTime);
            timer.Advance(1f, 1f, 9f, 10f);
            Assert.True(timer.Ready);
            Assert.False(timer.Running);
            timer.Advance(1f, 4f, 6f, 10f);
            timer.Advance(2f, 9f, 1f, 10f);
            timer.Advance(4f, 10f, 0f, 10f);
            Assert.Equal(3f, timer.LastTime);
            Assert.True(timer.Record);
            Assert.Null(timer.Pace);
        }

        [Fact]
        public void SplitsCompareAgainstFastestWholeRun()
        {
            var timer = new RouteTimer();
            timer.Advance(1f, 0f, 10f, 10f);
            timer.Advance(2f, 5f, 5f, 10f);
            timer.Advance(2f, 10f, 0f, 10f);
            timer.Advance(1f, 0f, 10f, 10f);
            timer.Advance(1f, 5f, 5f, 10f);
            Assert.Equal(-1f, timer.Pace);
            timer.Advance(4f, 10f, 0f, 10f);
            Assert.Equal(1f, timer.Pace);
            Assert.False(timer.Record);
            Assert.Equal(4f, timer.BestTime);
            timer.Advance(1f, 0f, 10f, 10f);
            timer.Advance(1f, 5f, 5f, 10f);
            Assert.Equal(-1f, timer.Pace);
            timer.Advance(2f, 10f, 0f, 10f);
            Assert.True(timer.Record);
            Assert.Equal(3f, timer.BestTime);
        }

        [Fact]
        public void ReturningToStartRestartsAndCancelDisarms()
        {
            var timer = new RouteTimer();
            timer.Advance(1f, 0f, 10f, 10f);
            timer.Advance(2f, 7f, 3f, 10f);
            timer.Advance(1f, 0f, 10f, 10f);
            Assert.Equal(0f, timer.Elapsed);
            Assert.Equal(0, timer.Stage);
            Assert.True(timer.Ready);
            timer.Cancel();
            timer.Advance(2f, 10f, 0f, 10f);
            Assert.False(timer.Ready);
            Assert.Equal(0f, timer.BestTime);
        }
    }
}
