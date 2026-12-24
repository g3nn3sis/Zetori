// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Obs;

namespace Zetori.Tests.Obs
{
    public sealed class ObsStatusTextTests
    {
        [Theory]
        [InlineData(0.0, "Good")]
        [InlineData(0.09, "Good")]
        [InlineData(0.3, "Fair")]
        [InlineData(0.8, "Poor")]
        public void NamesTheConnectionQualityFromCongestion(double congestion, string expected) =>
            Assert.Equal(expected, ObsStatusText.Quality(congestion));

        [Fact]
        public void CountsDroppedFramesAsAShare() => Assert.Equal("6 of 240 (2.5%)", ObsStatusText.Dropped(6, 240));

        [Fact]
        public void ReportsNoShareBeforeAnyFrame() => Assert.Equal("0 of 0 (0.0%)", ObsStatusText.Dropped(0, 0));

        [Fact]
        public void ShowsFreeSpaceInTheLargestUnit() => Assert.Equal("12 GB free", ObsStatusText.FreeSpace(12288));
    }
}
