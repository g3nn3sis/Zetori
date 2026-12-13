// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Hud;

namespace Zetori.Tests.Hud
{
    public sealed class HudFitTests
    {
        private const float Screen = 1080f;
        private const float Margin = 24f;
        private const float Smallest = 0.5f;

        [Theory]
        [InlineData(1f, 400f, 24f, 1f)]
        [InlineData(1.5f, 880f, 24f, 1.1727f)]
        [InlineData(1f, 880f, 224f, 0.94545f)]
        [InlineData(1f, 880f, 1000f, 0.5f)]
        [InlineData(1.5f, 880f, -200f, 1.2f)]
        [InlineData(1.5f, 0f, 24f, 1.5f)]
        public void ScaleKeepsTheContentOnScreen(float wanted, float height, float fromEdge, float expected) =>
            Assert.Equal(expected, HudFit.Scale(wanted, height, Screen, fromEdge, Margin, Smallest), 3);
    }
}
