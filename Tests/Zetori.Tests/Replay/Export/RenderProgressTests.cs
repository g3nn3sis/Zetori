// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Export;

namespace Zetori.Tests.Replay.Export
{
    public sealed class RenderProgressTests
    {
        [Fact]
        public void HasNoEstimateBeforeTheFirstMeasurement()
        {
            var progress = new RenderProgress(600, 60);

            Assert.Null(progress.RemainingSeconds);
            Assert.Equal(0.0, progress.Speed);
            Assert.Equal(0.0, progress.Fraction);
        }

        [Fact]
        public void ASteadyRateGivesSpeedAndRemainingTime()
        {
            var progress = new RenderProgress(600, 60);
            for (int i = 1; i <= 10; i++) progress.Advance(i * 30, 1.0);

            Assert.Equal(300, progress.Frame);
            Assert.Equal(0.5, progress.Fraction);
            Assert.Equal(10.0, progress.ElapsedSeconds, 9);
            Assert.Equal(30.0, progress.FramesPerSecond, 9);
            Assert.Equal(0.5, progress.Speed, 9);
            Assert.Equal(10.0, progress.RemainingSeconds!.Value, 9);
        }

        [Fact]
        public void ASingleSlowStepOnlyNudgesTheEstimate()
        {
            var progress = new RenderProgress(6000, 60);
            for (int i = 1; i <= 20; i++) progress.Advance(i * 60, 1.0);
            progress.Advance(1200, 1.0);

            Assert.InRange(progress.FramesPerSecond, 45.0, 55.0);
        }

        [Fact]
        public void FramesReportedWithoutTimeCountTowardsTheNextMeasurement()
        {
            var progress = new RenderProgress(100, 60);
            progress.Advance(10, 0.0);
            progress.Advance(20, 1.0);

            Assert.Equal(20.0, progress.FramesPerSecond, 9);
        }

        [Fact]
        public void TheFrameStaysWithinTheRenderAndNeverGoesBack()
        {
            var progress = new RenderProgress(100, 60);
            progress.Advance(150, 2.0);
            progress.Advance(5, 1.0);

            Assert.Equal(100, progress.Frame);
            Assert.Equal(1.0, progress.Fraction);
            Assert.Equal(0.0, progress.RemainingSeconds);
        }
    }
}
