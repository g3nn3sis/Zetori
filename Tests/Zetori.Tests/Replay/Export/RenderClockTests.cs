// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Export;

namespace Zetori.Tests.Replay.Export
{
    public sealed class RenderClockTests
    {
        [Theory]
        [InlineData(0.0, 1.0, 60, 60)]
        [InlineData(0.0, 1.001, 60, 61)]
        [InlineData(10.0, 11.5, 24, 36)]
        [InlineData(0.0, 0.1f, 60, 6)]
        [InlineData(5.0, 5.0, 60, 0)]
        [InlineData(5.0, 4.0, 60, 0)]
        [InlineData(double.NaN, 4.0, 60, 0)]
        public void CountsTheFramesOfARange(double start, double end, int fps, int frames) =>
            Assert.Equal(frames, RenderClock.FramesIn(new RenderRange(start, end), fps));

        [Fact]
        public void FrameTimesComeFromTheIndexAndDoNotDrift()
        {
            var clock = new RenderClock(new[] { new RenderRange(7.25, 3607.25) }, 120, 0);

            Assert.Equal(432000, clock.TotalFrames);
            Assert.Equal(3600.0, clock.Duration);
            Assert.Equal(7.25 + 431999 / 120.0, clock.Frame(431999).ReplayTime);
            Assert.Equal(431999 / 120.0, clock.Frame(431999).OutputTime);
        }

        [Fact]
        public void SeveralRangesPlayInTheGivenOrderAndStartSegments()
        {
            var ranges = new[] { new RenderRange(10.0, 11.0), new RenderRange(3.0, 3.0), new RenderRange(2.0, 2.5) };
            var clock = new RenderClock(ranges, 30, 0);

            Assert.Equal(2, clock.SegmentCount);
            Assert.Equal(45, clock.TotalFrames);
            Assert.Equal(30, clock.FirstFrame(1));
            Assert.Equal(15, clock.FrameCount(1));
            Assert.Equal(new[] { 0, 30 }, Enumerable.Range(0, clock.TotalFrames).Where(index => clock.Frame(index).StartsSegment));
            Assert.Equal(10.0 + 29 / 30.0, clock.Frame(29).ReplayTime);
            Assert.Equal(2.0, clock.Frame(30).ReplayTime);
            Assert.Equal(1, clock.Frame(30).Segment);
            Assert.Equal(1.0, clock.Frame(30).OutputTime);
        }

        [Fact]
        public void WarmUpFramesLeadIntoEachSegmentWithoutGoingBelowZero()
        {
            var clock = new RenderClock(new[] { new RenderRange(0.02, 1.0), new RenderRange(5.0, 6.0) }, 50, 3);

            Assert.Equal(0.0, clock.WarmUpTime(0, 0));
            Assert.Equal(5.0 - 3 / 50.0, clock.WarmUpTime(1, 0));
            Assert.Equal(5.0 - 1 / 50.0, clock.WarmUpTime(1, 2));
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.WarmUpTime(1, 3));
        }

        [Fact]
        public void ZfxAsksForALongerWarmUp()
        {
            RenderClock plain = RenderClock.For(ExportJobs.Job());
            RenderClock zfx = RenderClock.For(ExportJobs.Job(builder => builder.Options = RenderOptions.Zfx));

            Assert.Equal(RenderClock.SettleWarmUpFrames, plain.WarmUpFrames);
            Assert.Equal(RenderClock.TemporalWarmUpFrames, zfx.WarmUpFrames);
            Assert.Equal(600, plain.TotalFrames);
        }

        [Fact]
        public void RejectsFramesAndRatesThatDoNotExist()
        {
            var clock = new RenderClock(new[] { new RenderRange(0.0, 1.0) }, 24, 0);

            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Frame(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Frame(24));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RenderClock(Array.Empty<RenderRange>(), 0, 0));
        }

        [Fact]
        public void KeepsOneSampleOnTheFrameAndAFrameApart()
        {
            var clock = new RenderClock(new[] { new RenderRange(0.0, 1.0) }, 60, 0);

            Assert.Equal(0.0, clock.SampleOffset(0, 1));
            Assert.Equal(1.0 / 60.0, clock.SampleStep(0, 1), 9);
        }

        [Fact]
        public void SpreadsMotionBlurSamplesOverHalfAFrame()
        {
            var clock = new RenderClock(new[] { new RenderRange(0.0, 1.0) }, 50, 0);

            Assert.Equal(0.0075, clock.SampleOffset(3, 4), 9);
            Assert.Equal(0.0025, clock.SampleStep(0, 4), 9);
            Assert.Equal(0.02, clock.SampleStep(0, 4) + clock.SampleStep(1, 4) + clock.SampleStep(2, 4) + clock.SampleStep(3, 4), 9);
        }
    }
}
