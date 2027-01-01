// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Hud;

namespace Zetori.Tests.Hud
{
    public sealed class HudStylesTests
    {
        [Fact]
        public void NextAdvances() => Assert.Equal(HudStyle.Classic, HudStyles.Next(HudStyle.Glass, 1));

        [Fact]
        public void NextWrapsForward() => Assert.Equal(HudStyle.Glass, HudStyles.Next(HudStyle.Classic, 1));

        [Fact]
        public void NextWrapsBackward() => Assert.Equal(HudStyle.Classic, HudStyles.Next(HudStyle.Glass, -1));

        [Fact]
        public void NameIsEnumName() => Assert.Equal("Glass", HudStyles.Name(HudStyle.Glass));

        [Fact]
        public void EveryOverlayOffersGlassFirst()
        {
            Assert.Equal(new[] { HudStyle.Glass, HudStyle.Classic }, HudStyles.Shared);
            Assert.Equal(new[] { HudStyle.Glass, HudStyle.Classic, HudStyle.League }, HudStyles.ForScoreboard);
        }
    }
}
