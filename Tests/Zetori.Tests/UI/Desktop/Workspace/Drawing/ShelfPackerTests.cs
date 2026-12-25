// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Desktop.Workspace.Drawing;

namespace Zetori.Tests.UI.Desktop.Workspace.Drawing
{
    public sealed class ShelfPackerTests
    {
        [Theory]
        [InlineData(1)]
        [InlineData(7)]
        [InlineData(60)]
        public void SpritesStayApartAndInside(int count)
        {
            var sizes = new List<(int Width, int Height)>();
            for (int i = 0; i < count; i++) sizes.Add((1 + i * 13 % 78, 1 + i * 29 % 64));

            var places = ShelfPacker.Pack(sizes, 1, out int width, out int height);

            var used = new bool[width * height];
            for (int i = 0; i < count; i++)
                for (int y = places[i].Y - 1; y < places[i].Y + sizes[i].Height + 1; y++)
                    for (int x = places[i].X - 1; x < places[i].X + sizes[i].Width + 1; x++)
                    {
                        Assert.InRange(x, 0, width - 1);
                        Assert.InRange(y, 0, height - 1);
                        Assert.False(used[y * width + x]);
                        used[y * width + x] = true;
                    }
        }

        [Fact]
        public void SidesArePowersOfTwo()
        {
            ShelfPacker.Pack(new[] { (300, 20), (10, 90) }, 1, out int width, out int height);

            Assert.Equal(0, width & (width - 1));
            Assert.Equal(0, height & (height - 1));
            Assert.True(width >= 302);
        }

        [Fact]
        public void NothingToPackGivesNoPlaces() => Assert.Empty(ShelfPacker.Pack(Array.Empty<(int, int)>(), 1, out _, out _));
    }
}
