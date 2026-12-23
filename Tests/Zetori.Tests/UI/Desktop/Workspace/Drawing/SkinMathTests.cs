// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Desktop.Workspace.Drawing;

namespace Zetori.Tests.UI.Desktop.Workspace.Drawing
{
    public sealed class SkinMathTests
    {
        [Theory]
        [InlineData(0, 1f, 2, 2)]
        [InlineData(12, 0.5f, 2, 6)]
        [InlineData(12, 2f, 2, 24)]
        [InlineData(0, 2f, 6, 6)]
        public void FrameCornerIsNeverSmallerThanTheBorder(int radius, float scale, int border, int expected)
        {
            Assert.Equal(expected, SkinMath.FrameCorner(radius, scale, border));
        }

        [Theory]
        [InlineData(24, 10f, 10f, 2f, 5f)]
        [InlineData(12, 100f, 24f, 1f, 12f)]
        [InlineData(12, 24f, 0f, 1f, 0f)]
        [InlineData(8, 6f, 6f, 0.5f, 2f)]
        public void CornerNeverPassesHalfTheSmallerSide(int cornerPixels, float width, float height, float scale, float expected)
        {
            Assert.Equal(expected, SkinMath.CornerUnits(cornerPixels, width, height, scale));
        }

        [Theory]
        [InlineData(0.1f, 1f, 1)]
        [InlineData(0f, 2f, 1)]
        [InlineData(12f, 0.5f, 6)]
        [InlineData(3f, 2f, 6)]
        public void PixelSizesAreAtLeastOne(float units, float scale, int expected)
        {
            Assert.Equal(expected, SkinMath.Px(units, scale));
        }

        [Theory]
        [InlineData(0.75f)]
        [InlineData(0.9f)]
        [InlineData(1f)]
        [InlineData(1.05f)]
        [InlineData(1.25f)]
        [InlineData(1.5f)]
        [InlineData(2f)]
        public void SlicesStayJoinedWhenUnityRoundsEachRectangleToPixels(float scale)
        {
            var edges = new float[4];
            for (int offset = 0; offset < 8; offset++)
            {
                float origin = 20 + offset * 0.125f;
                for (int step = 0; step < 400; step++)
                {
                    float start = step * 0.0625f, length = 53 + step * 0.37f;
                    float corner = SkinMath.CornerUnits(SkinMath.Px(8, scale), length, 16, scale);
                    SkinMath.Slice(edges, start, length, corner, scale);
                    for (int i = 0; i < 2; i++)
                        Assert.Equal(Device(edges[i], origin, scale) + Pixels(edges[i + 1] - edges[i], scale), Device(edges[i + 1], origin, scale));
                    Assert.Equal(Pixels(length, scale), Pixels(edges[3] - edges[0], scale));
                }
            }
        }

        [Theory]
        [InlineData(0f, 0f, 1f, 0f)]
        [InlineData(0.3f, 0f, 1f, 1f)]
        [InlineData(16f, 8f, 0.97f, 16f)]
        [InlineData(10f, 5f, 0f, 10f)]
        public void SlicesKeepTheirOrderAtSmallSizes(float length, float corner, float scale, float pixels)
        {
            var edges = new float[4];
            SkinMath.Slice(edges, 3, length, corner, scale);
            Assert.True(edges[0] <= edges[1] && edges[1] <= edges[2] && edges[2] <= edges[3]);
            Assert.Equal(pixels, (edges[3] - edges[0]) * (scale > 0 ? scale : 1), 3);
        }

        private static int Device(float value, float origin, float scale) => (int)Math.Floor(origin + value * scale + 0.5f);

        private static int Pixels(float length, float scale) => (int)Math.Round(length * scale);

        [Theory]
        [InlineData(226, 240, 255, true)]
        [InlineData(84, 240, 255, true)]
        [InlineData(255, 221, 0, true)]
        [InlineData(255, 0, 0, false)]
        [InlineData(145, 90, 255, false)]
        [InlineData(42, 65, 174, false)]
        public void WhiteTextTurnsDarkOnlyOnPaleAccents(int red, int green, int blue, bool dark) =>
            Assert.Equal(dark, SkinMath.NeedsDarkInk(1, SkinMath.Luminance(red / 255f, green / 255f, blue / 255f)));

        [Fact]
        public void DarkTextKeepsItsColour()
        {
            double text = SkinMath.Luminance(19 / 255f, 25 / 255f, 47 / 255f);
            Assert.False(SkinMath.NeedsDarkInk(text, 1));
            Assert.False(SkinMath.NeedsDarkInk(text, SkinMath.Luminance(42 / 255f, 65 / 255f, 174 / 255f)));
        }
    }
}
