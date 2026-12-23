// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Desktop.Workspace.Tabs;

namespace Zetori.Tests.UI.Desktop.Workspace.Tabs
{
    public sealed class TabStripTests
    {
        [Fact]
        public void TabsShareTheStripWhileTheyFit()
        {
            TabStripLayout all = TabStrip.Fit(200, 4, 3, 48, 20);
            Assert.False(all.Overflow);
            Assert.Equal((0, 4), (all.First, all.Count));
            Assert.Equal(50, all.Width);
            Assert.False(TabStrip.Fit(20, 1, 0, 48, 20).Overflow);
        }

        [Fact]
        public void NarrowStripsKeepTheSelectedTabAndOfferTheRest()
        {
            TabStripLayout some = TabStrip.Fit(160, 6, 4, 48, 20);
            Assert.True(some.Overflow);
            Assert.Equal(2, some.Count);
            Assert.Equal(70, some.Width);
            Assert.InRange(4, some.First, some.First + some.Count - 1);
            TabStripLayout tiny = TabStrip.Fit(50, 6, 5, 48, 20);
            Assert.Equal((5, 1), (tiny.First, tiny.Count));
        }

        [Theory]
        [InlineData(2, 3, 2)]
        [InlineData(3, 3, 3)]
        [InlineData(4, 3, 3)]
        [InlineData(1, 3, 1)]
        [InlineData(5, 0, 4)]
        [InlineData(5, 9, 4)]
        public void SelectingATabInViewLeavesTheStripWhereItIs(int selected, int first, int expected) =>
            Assert.Equal(expected, TabStrip.Fit(160, 6, selected, 48, 20, first).First);

        [Fact]
        public void TabsLandInTheNearestGap()
        {
            Assert.Equal(0, TabStrip.InsertAt(-5, 50, 4));
            Assert.Equal(0, TabStrip.InsertAt(20, 50, 4));
            Assert.Equal(1, TabStrip.InsertAt(70, 50, 4));
            Assert.Equal(4, TabStrip.InsertAt(500, 50, 4));
        }
    }
}
