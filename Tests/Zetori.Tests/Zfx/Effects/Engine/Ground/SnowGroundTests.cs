// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Zfx.Effects.Engine.Ground;

namespace Zetori.Tests.Zfx.Effects.Engine.Ground
{
    public sealed class SnowGroundTests
    {
        [Theory]
        [InlineData(1f, 1f, 1f, true)]
        [InlineData(0.86f, 0.92f, 1f, true)]
        [InlineData(0.44f, 0.33f, 0.21f, false)]
        [InlineData(0.6f, 0.6f, 0.6f, false)]
        [InlineData(1f, 0.95f, 0.8f, false)]
        [InlineData(0.6f, 0.8f, 1f, false)]
        public void OnlySnowKeepsPrints(float red, float green, float blue, bool snow) => Assert.Equal(snow, SnowGround.Is(red, green, blue));

        [Fact]
        public void PrintsFillBackInSoonerWhenThereAreMany()
        {
            Assert.True(SnowGround.PrintSeconds(0f) > 20f);
            Assert.True(SnowGround.PrintSeconds(0.5f) < SnowGround.PrintSeconds(0.1f));
            Assert.InRange(SnowGround.PrintSeconds(1f), 1f, 10f);
        }
    }
}
