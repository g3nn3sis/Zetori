// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Zfx.Effects.Engine.Ground;

namespace Zetori.Tests.Zfx.Effects.Engine.Ground
{
    public sealed class RainRateTests
    {
        [Fact]
        public void DryWeatherLandsNothing() => Assert.Equal(0f, RainRate.PerSecond(0f, 1f, 1f));

        [Fact]
        public void HeavierRainLandsMoreUpToALimit()
        {
            Assert.True(RainRate.PerSecond(1f, 1f, 1f) > RainRate.PerSecond(0.4f, 1f, 1f));
            Assert.Equal(RainRate.PerSecond(1f, 50f, 1f), RainRate.PerSecond(1f, 90f, 1f));
        }
    }
}
