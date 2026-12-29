// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Zfx.Effects.Engine;

namespace Zetori.Tests.Zfx.Effects.Engine
{
    public sealed class EffectGrowthTests
    {
        [Theory]
        [InlineData(0f)]
        [InlineData(3f)]
        public void CloseEffectsKeepTheirSize(float distance) => Assert.Equal(1f, EffectGrowth.At(distance));

        [Fact]
        public void FarEffectsGrowUpToALimit()
        {
            Assert.InRange(EffectGrowth.At(12f), 1.1f, EffectGrowth.Most - 0.1f);
            Assert.Equal(EffectGrowth.Most, EffectGrowth.At(200f));
        }
    }
}
