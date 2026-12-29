// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Zfx.Effects.Engine.Glows;

namespace Zetori.Tests.Zfx.Effects.Engine
{
    public sealed class GlowFadeTests
    {
        [Fact]
        public void AFlashFadesFromFullToNothing()
        {
            Assert.Equal(1f, GlowFade.At(0f, 2f));
            Assert.InRange(GlowFade.At(1f, 2f), 0.01f, 0.5f);
            Assert.Equal(0f, GlowFade.At(2f, 2f));
        }

        [Theory]
        [InlineData(0f, 0f)]
        [InlineData(5f, 0f)]
        [InlineData(-1f, 1f)]
        public void AnEmptySlotIsDark(float age, float life) => Assert.Equal(0f, GlowFade.At(age, life));
    }
}
