// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Player.Performance;

namespace Zetori.Tests.Player.Performance
{
    public sealed class FrameHistoryTests
    {
        private readonly FrameHistory history = new FrameHistory();

        [Fact]
        public void IgnoresInvalidFramesAndRestartsAfterPause()
        {
            Record(100, 0.01f);
            history.Record(float.NaN);
            history.Record(0f);
            Assert.Equal(1, history.Count);
            Assert.Equal(100f, history.LowFps, 3);
            history.Record(2f);
            Assert.Equal(0, history.Count);
            Assert.Equal(0f, history.PeakMs);
        }

        [Fact]
        public void ReportsSlowestPercentByDuration()
        {
            Record(100, 0.01f);
            Record(94, 0.01f);
            history.Record(0.04f);
            history.Record(0.02f);
            Assert.Equal(2, history.Count);
            Assert.Equal(2, history.Spikes);
            Assert.Equal(40f, history.PeakMs, 3);
            Assert.Equal(1000f / 30f, history.LowFps, 3);
        }

        [Fact]
        public void DropsOldSpikesAndRetainsNewestSamplesAcrossWraps()
        {
            Record(21000, 0.01f);
            history.Record(0.1f);
            Record(90, 0.01f);
            Record(900, 0.01f);
            Assert.Equal(1, history.Spikes);
            Record(50, 0.02f);
            Assert.Equal(10, history.Count);
            Assert.Equal(20f, history.MeanMs(0), 3);
            Assert.Equal(10f, history.MeanMs(9), 3);
            Assert.Equal(50, history.Spikes);
            Assert.Equal(20f, history.PeakMs, 3);
        }

        private void Record(int count, float duration)
        {
            for (int i = 0; i < count; i++) history.Record(duration);
        }
    }
}
