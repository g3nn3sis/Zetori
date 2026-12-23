// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Zfx.Effects;

namespace Zetori.Tests.Zfx.Effects
{
    public sealed class ColorStrengthTests
    {
        [Fact]
        public void WhiteAndBlackKeepTheirStrength()
        {
            Assert.Equal(1f, ColorStrength.Of(1f, 1f, 1f), 3);
            Assert.Equal(0f, ColorStrength.Of(0f, 0f, 0f), 3);
        }

        [Fact]
        public void AFlamesCoreStaysBrighterThanItsEdge() =>
            Assert.True(ColorStrength.Of(1f, 0.9f, 0.3f) > ColorStrength.Of(1f, 0.2f, 0f));

        [Fact]
        public void PureColorsStayVisible() => Assert.True(ColorStrength.Of(0f, 0f, 1f) > 0.6f);

        [Fact]
        public void GlowAboveWhiteIsKept() => Assert.Equal(3f, ColorStrength.Of(3f, 3f, 3f), 3);
    }
}
