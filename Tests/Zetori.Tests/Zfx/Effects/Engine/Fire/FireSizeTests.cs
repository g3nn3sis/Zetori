// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Zfx.Effects.Engine.Fire;

namespace Zetori.Tests.Zfx.Effects.Engine.Fire
{
    public sealed class FireSizeTests
    {
        private const float ForestCampfire = 0.7f;

        [Fact]
        public void TheForestCampfireIsAboutAMetreTall() => Assert.InRange(FireSize.Height(0.237f, 0.236f, 0.233f), 0.8f, 1.1f);

        [Fact]
        public void TheCrossedFlamesOfOneCampfireAreOneFire() => Assert.True(FireSize.IsSameFire(0.06f, ForestCampfire));

        [Fact]
        public void CampfiresApartFromEachOtherStaySeparate() => Assert.False(FireSize.IsSameFire(1.5f, ForestCampfire));
    }
}
