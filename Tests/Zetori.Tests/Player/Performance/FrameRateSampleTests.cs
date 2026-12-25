// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Player.Performance;

namespace Zetori.Tests.Player.Performance
{
    public sealed class FrameRateSampleTests
    {
        [Fact]
        public void ReportsTheAverageOnceAfterAMinute()
        {
            var sample = new FrameRateSample("with the desktop panels open");
            var lines = new List<string>();
            for (int i = 0; i < 144 * 130; i++)
                if (sample.Add(1f / 144f) is string line) lines.Add(line);
            Assert.Equal("Frame rate with the desktop panels open: 144 FPS on average over 60 s.", Assert.Single(lines));
        }

        [Fact]
        public void LeavesOutLoadingPauses()
        {
            var sample = new FrameRateSample("in the headset");
            string? report = null;
            for (int i = 0; i < 72 * 61 && report == null; i++)
            {
                if (i % 500 == 0) Assert.Null(sample.Add(4f));
                report = sample.Add(1f / 72f);
            }
            Assert.Contains("72 FPS", report);
        }
    }
}
