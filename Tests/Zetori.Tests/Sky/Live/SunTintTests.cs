// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Sky.Live;

namespace Zetori.Tests.Sky.Live
{
    public sealed class SunTintTests
    {
        [Fact]
        public void ALowSunIsOrangeAndAHighSunIsNearlyWhite()
        {
            (float _, float lowGreen, float lowBlue) = SunTint.At(0.02f);
            (float _, float highGreen, float highBlue) = SunTint.At(1f);
            Assert.InRange(lowGreen, 0.25f, 0.6f);
            Assert.True(lowBlue < lowGreen);
            Assert.True(highGreen > 0.9f);
            Assert.True(highBlue > 0.75f);
        }

        [Fact]
        public void ASunBelowTheHorizonKeepsTheHorizonColour() => Assert.Equal(SunTint.At(0f), SunTint.At(-0.5f));
    }
}
