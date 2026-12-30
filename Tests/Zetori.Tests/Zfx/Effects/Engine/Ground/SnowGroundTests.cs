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
        [InlineData("snowstep", true)]
        [InlineData("snowglobehit", false)]
        [InlineData("crystalhandtap", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void OnlySurfacesThatSoundLikeSnowKeepPrints(string? sound, bool snow) => Assert.Equal(snow, SnowGround.Is(sound));

        [Fact]
        public void PrintsFillBackInSoonerWhenThereAreMany()
        {
            Assert.True(SnowGround.PrintSeconds(0f) > 20f);
            Assert.True(SnowGround.PrintSeconds(0.5f) < SnowGround.PrintSeconds(0.1f));
            Assert.InRange(SnowGround.PrintSeconds(1f), 1f, 10f);
        }
    }
}
