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
        public void NameIsEnumName() => Assert.Equal("Glass", HudStyles.Name(HudStyle.Glass));

        [Fact]
        public void EveryOverlayOffersGlassFirst()
        {
            Assert.Equal(new[] { HudStyle.Glass, HudStyle.Classic }, HudStyles.Shared);
            Assert.Equal(new[] { HudStyle.Glass, HudStyle.Classic, HudStyle.League }, HudStyles.ForScoreboard);
        }
    }
}
