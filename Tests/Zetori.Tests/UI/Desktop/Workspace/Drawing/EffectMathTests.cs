// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Desktop.Workspace.Drawing;

namespace Zetori.Tests.UI.Desktop.Workspace.Drawing
{
    public sealed class EffectMathTests
    {
        [Fact]
        public void BlurReachGrowsWithoutJumpingBetweenLevels()
        {
            Assert.Equal((0, 0f), EffectMath.Blur(0));
            Assert.Equal((0, 0f), EffectMath.Blur(float.NaN));
            float before = 0;
            for (float pixels = 0.5f; pixels <= 128; pixels += 0.5f)
            {
                var (levels, spread) = EffectMath.Blur(pixels);
                float reach = spread * (1 << levels);
                Assert.InRange(levels, 1, EffectMath.MaximumBlurLevels);
                Assert.InRange(spread, 0.01f, 2);
                Assert.True(reach >= before);
                Assert.Equal(pixels, reach, 3);
                before = reach;
            }
            Assert.Equal((EffectMath.MaximumBlurLevels, 2f), EffectMath.Blur(5000));
        }

        [Fact]
        public void LensBendsEdgesInwardAndLeavesTheMiddleAlone()
        {
            Assert.Equal((100f, 60f), EffectMath.Bend(100, 60, 200, 120, 12, 20, 1));
            Assert.Equal((0f, 60f), EffectMath.Bend(0, 60, 200, 120, 12, 20, 0));
            var left = EffectMath.Bend(0, 60, 200, 120, 12, 20, 1);
            var right = EffectMath.Bend(200, 60, 200, 120, 12, 20, 1);
            Assert.Equal(20, left.X, 3);
            Assert.Equal(60, left.Y, 3);
            Assert.Equal(180, right.X, 3);
            var corner = EffectMath.Bend(4, 4, 200, 120, 12, 20, 0.5f);
            Assert.Equal(corner.X, corner.Y, 3);
            Assert.True(corner.X > 4);
        }

        [Fact]
        public void LensSurvivesPanelsSmallerThanItsBand()
        {
            for (float x = 0; x <= 10; x++)
            {
                var (u, v) = EffectMath.Bend(x, 3, 10, 6, 24, 40, 1);
                Assert.InRange(u, 0, 10);
                Assert.InRange(v, 0, 6);
            }
        }

        [Theory]
        [InlineData(200, 100, 12)]
        [InlineData(200, 100, 0)]
        [InlineData(30, 30, 40)]
        public void PerimeterIsAClosedPathOnTheFrame(float width, float height, float radius)
        {
            const int steps = 400;
            float longest = 2 * (width + height) / steps * 1.2f;
            var before = EffectMath.Perimeter(width, height, radius, 0);
            for (int i = 1; i <= steps; i++)
            {
                var point = EffectMath.Perimeter(width, height, radius, i / (float)steps);
                Assert.InRange(point.X, -0.01f, width + 0.01f);
                Assert.InRange(point.Y, -0.01f, height + 0.01f);
                double moved = Math.Sqrt(Math.Pow(point.X - before.X, 2) + Math.Pow(point.Y - before.Y, 2));
                Assert.InRange(moved, 0, longest);
                before = point;
            }
            Assert.Equal(EffectMath.Perimeter(width, height, radius, 0.25f).X, EffectMath.Perimeter(width, height, radius, -0.75f).X, 2);
        }

        [Fact]
        public void RowInsetFollowsTheCorner()
        {
            Assert.Equal(12, EffectMath.RowInset(0, 12), 3);
            Assert.Equal(0, EffectMath.RowInset(12, 12));
            Assert.Equal(0, EffectMath.RowInset(5, 0));
            Assert.True(EffectMath.RowInset(2, 12) > EffectMath.RowInset(3, 12));
        }

        [Fact]
        public void ParticlesStayInsideAndFadeBeforeTheyWrap()
        {
            for (int index = 0; index < 22; index++)
            {
                for (float time = 0; time < 60; time += 0.37f)
                {
                    var (x, y, size, alpha) = EffectMath.Particle(index, time);
                    Assert.InRange(x, 0, 1);
                    Assert.InRange(y, 0, 1);
                    Assert.InRange(size, 0.5f, 1);
                    Assert.InRange(alpha, 0, 1);
                    if (y < 0.01f || y > 0.99f) Assert.True(alpha < 0.01f);
                }
            }
        }

        [Fact]
        public void AuroraMovesAndShowsBothColours()
        {
            float low = 1, high = 0, change = 0;
            for (float v = 0.05f; v < 1; v += 0.1f)
            {
                for (float u = 0.05f; u < 1; u += 0.1f)
                {
                    var (mix, alpha) = EffectMath.Aurora(u, v, 3);
                    Assert.InRange(mix, 0, 1);
                    Assert.InRange(alpha, 0, 1);
                    if (alpha > 0.2f) (low, high) = (Math.Min(low, mix), Math.Max(high, mix));
                    change = Math.Max(change, Math.Abs(alpha - EffectMath.Aurora(u, v, 6).Alpha));
                }
            }
            Assert.True(low < 0.1f && high > 0.9f && change > 0.1f);
        }
    }
}
