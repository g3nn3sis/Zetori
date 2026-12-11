// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Shared.Dynamics;

namespace Zetori.Tests.Shared.Dynamics
{
    public sealed class EasingTests
    {
        [Theory]
        [InlineData(-3f, 0f)]
        [InlineData(0.25f, 0.25f)]
        [InlineData(7f, 1f)]
        public void Clamp01StaysInsideTheUnitRange(float input, float expected) =>
            Assert.Equal(expected, Easing.Clamp01(input));

        [Fact]
        public void CurvesStartAtZeroAndEndAtOne()
        {
            Assert.Equal(0f, Easing.OutCubic(0f), 0.0001f);
            Assert.Equal(1f, Easing.OutCubic(1f), 0.0001f);
            Assert.Equal(0f, Easing.InCubic(0f), 0.0001f);
            Assert.Equal(1f, Easing.InCubic(1f), 0.0001f);
            Assert.Equal(0f, Easing.SmoothStep(0f), 0.0001f);
            Assert.Equal(1f, Easing.SmoothStep(1f), 0.0001f);
            Assert.Equal(0f, Easing.OutBack(0f), 0.0001f);
            Assert.Equal(1f, Easing.OutBack(1f), 0.0001f);
        }

        [Fact]
        public void OutBackOvershootsBeforeSettling() =>
            Assert.True(Easing.OutBack(0.7f) > 1f);

        [Fact]
        public void OutCubicNeverExceedsOneAndLeadsLinear()
        {
            Assert.True(Easing.OutCubic(0.5f) > 0.5f);
            Assert.True(Easing.OutCubic(0.99f) <= 1f);
        }

        [Fact]
        public void ApproachMovesPartwayAndNeverPastTheTarget()
        {
            float next = Easing.Approach(0f, 1f, 10f, 0.05f);
            Assert.InRange(next, 0.01f, 0.99f);
            Assert.Equal(1f, Easing.Approach(1f, 1f, 10f, 0.05f), 0.0001f);
        }

        [Fact]
        public void BlendGrowsWithTimeAndRate()
        {
            Assert.Equal(0f, Easing.Blend(8f, 0f), 0.0001f);
            Assert.True(Easing.Blend(8f, 0.1f) > Easing.Blend(8f, 0.05f));
            Assert.True(Easing.Blend(16f, 0.05f) > Easing.Blend(8f, 0.05f));
        }
    }
}
