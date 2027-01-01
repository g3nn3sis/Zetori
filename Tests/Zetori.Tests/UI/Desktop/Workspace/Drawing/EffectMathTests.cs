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
        public void LensSurvivesWindowsSmallerThanItsBand()
        {
            for (float x = 0; x <= 10; x++)
            {
                var (u, v) = EffectMath.Bend(x, 3, 10, 6, 24, 40, 1);
                Assert.InRange(u, 0, 10);
                Assert.InRange(v, 0, 6);
            }
        }

        [Fact]
        public void RowInsetFollowsTheCorner()
        {
            Assert.Equal(12, EffectMath.RowInset(0, 12), 3);
            Assert.Equal(0, EffectMath.RowInset(12, 12));
            Assert.Equal(0, EffectMath.RowInset(5, 0));
            Assert.True(EffectMath.RowInset(2, 12) > EffectMath.RowInset(3, 12));
        }
    }
}
