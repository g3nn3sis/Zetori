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
        public void NextAdvances() => Assert.Equal(HudStyle.Broadcast, HudStyles.Next(HudStyle.Classic, 1));

        [Fact]
        public void NextWrapsForward() => Assert.Equal(HudStyle.Classic, HudStyles.Next(HudStyle.Glass, 1));

        [Fact]
        public void NextWrapsBackward() => Assert.Equal(HudStyle.Glass, HudStyles.Next(HudStyle.Classic, -1));

        [Fact]
        public void GlassIsOfferedForEveryOverlay()
        {
            Assert.Contains(HudStyle.Glass, HudStyles.Shared);
            Assert.Contains(HudStyle.Glass, HudStyles.ForScoreboard);
        }

        [Fact]
        public void SavedStylesKeepTheirValues() =>
            Assert.Equal(new[] { 0, 1, 2, 3 }, new[] { (int)HudStyle.Classic, (int)HudStyle.Broadcast, (int)HudStyle.League, (int)HudStyle.Glass });

        [Fact]
        public void NameIsEnumName() => Assert.Equal("Broadcast", HudStyles.Name(HudStyle.Broadcast));
    }
}
