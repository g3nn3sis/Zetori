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
        public void NextWrapsForward() => Assert.Equal(HudStyle.Classic, HudStyles.Next(HudStyle.Broadcast, 1));

        [Fact]
        public void NextWrapsBackward() => Assert.Equal(HudStyle.Broadcast, HudStyles.Next(HudStyle.Classic, -1));

        [Fact]
        public void NameIsEnumName() => Assert.Equal("Broadcast", HudStyles.Name(HudStyle.Broadcast));
    }
}
