// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Export;

namespace Zetori.Tests.Replay.Export
{
    public sealed class ExportResolutionTests
    {
        [Theory]
        [InlineData(ExportAspect.Landscape, 720, 1280, 720)]
        [InlineData(ExportAspect.Landscape, 2160, 3840, 2160)]
        [InlineData(ExportAspect.Portrait, 1080, 1080, 1920)]
        [InlineData(ExportAspect.Square, 1440, 1440, 1440)]
        [InlineData(ExportAspect.Tall, 1080, 1080, 1350)]
        public void NamesAPictureSizeForEveryShapeAndTier(object aspect, int tier, int width, int height)
        {
            (int Width, int Height) size = ExportResolution.Size((ExportAspect)aspect, tier);

            Assert.Equal((width, height), size);
            Assert.True(ExportResolution.TryMatch(size.Width, size.Height, out ExportAspect found, out int matched));
            Assert.Equal(((ExportAspect)aspect, tier), (found, matched));
        }

        [Fact]
        public void ReportsAnyOtherSizeAsCustom() => Assert.False(ExportResolution.TryMatch(1234, 800, out _, out _));
    }
}
