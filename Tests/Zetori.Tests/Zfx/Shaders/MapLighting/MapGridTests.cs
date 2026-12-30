// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Zfx.Shaders.MapLighting;

namespace Zetori.Tests.Zfx.Shaders.MapLighting
{
    public sealed class MapGridTests
    {
        private readonly MapGrid grid = new MapGrid();

        [Fact]
        public void TheViewerStartsInTheMiddle()
        {
            Assert.True(grid.Follow(101f, 7f, -33f));
            Assert.True(grid.Jumped);
            Assert.Equal(new GridStep(30, -7, -37), grid.Origin);
        }

        [Fact]
        public void ItStaysPutForSmallMoves()
        {
            grid.Follow(0f, 0f, 0f);
            Assert.False(grid.Follow(11f, 0f, 0f));
            Assert.Equal(new GridStep(-20, -10, -20), grid.Origin);
        }

        [Fact]
        public void ItMovesInWholeProbes()
        {
            grid.Follow(0f, 0f, 0f);
            Assert.True(grid.Follow(13f, 0f, -13f));
            Assert.False(grid.Jumped);
            Assert.Equal(new GridStep(6, 0, -7), grid.Shift);
            Assert.Equal(new GridStep(-14, -10, -27), grid.Origin);
        }

        [Theory]
        [InlineData(100f, 0f)]
        [InlineData(0f, 41f)]
        public void AFarMoveIsAJump(float x, float y)
        {
            grid.Follow(0f, 0f, 0f);
            Assert.True(grid.Follow(x, y, 0f));
            Assert.True(grid.Jumped);
        }

        [Fact]
        public void ForgettingMovesItAgain()
        {
            grid.Follow(0f, 0f, 0f);
            grid.Forget();
            Assert.True(grid.Follow(0f, 0f, 0f));
            Assert.True(grid.Jumped);
        }
    }
}
