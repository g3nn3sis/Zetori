// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Functions;
using Zetori.History.Social;
using Zetori.UI.Sections;
using Zetori.UI;
using Zetori.UI.InGame.Pages;

namespace Zetori.Tests.UI
{
    public sealed class HeadsetSectionsTests
    {
        [Fact]
        public void EverySectionHasItsOwnTitleAndADescription()
        {
            var sections = Enumerable.Range(0, (int)SectionId.Count).Select(i => (SectionId)i).ToArray();
            Assert.Equal(sections.Length, sections.Select(SectionCatalog.Title).Distinct(StringComparer.OrdinalIgnoreCase).Count());
            Assert.All(sections, id => Assert.NotEmpty(SectionCatalog.Description(id)));
        }

        [Fact]
        public void HeadsetTabsHoldEveryHeadsetSectionOnce()
        {
            var headsetSections = Enumerable.Range(0, (int)SectionId.Count).Select(i => (SectionId)i)
                .Where(id => !SectionCatalog.DesktopOnly(id) && !SectionCatalog.IsAutoRefPart(id));
            var tabbed = InGameHomeTabs.All.SelectMany(tab => tab.Sections).OrderBy(id => id);
            Assert.Equal(headsetSections, tabbed);
        }

        [Fact]
        public void HeadsetTabsStayShortEnoughForTheRail()
        {
            Assert.InRange(InGameHomeTabs.All.Length, 1, 8);
            Assert.All(InGameHomeTabs.All, tab => Assert.InRange(tab.Sections.Length, 1, 5));
        }

        [Fact]
        public void KeyboardFlightIsTheOnlyThingAHeadsetSessionDropsFromTheWindow()
        {
            var dropped = Enumerable.Range(0, (int)SectionId.Count).Select(i => (SectionId)i)
                .Where(id => (SectionCatalog.Reach(id) & FunctionReach.Headset) == 0).ToArray();
            Assert.Equal(new[] { SectionId.Wasd, SectionId.FreecamCamera }, dropped);
            Assert.All(dropped, id => Assert.True(SectionCatalog.DesktopOnly(id)));
        }

        [Fact]
        public void CheatAlertsIsTheOnlySectionADesktopSessionDrops()
        {
            var dropped = Enumerable.Range(0, (int)SectionId.Count).Select(i => (SectionId)i)
                .Where(id => (SectionCatalog.Reach(id) & FunctionReach.Desktop) == 0);
            Assert.Equal(new[] { SectionId.CheatAlerts }, dropped);
        }

        [Theory]
        [InlineData((int)SectionId.Performance)]
        [InlineData((int)SectionId.Replay)]
        [InlineData((int)SectionId.LookPresets)]
        [InlineData((int)SectionId.ZfxEffects)]
        public void SectionsAvailableInTheHeadset(int index)
        {
            var id = (SectionId)index;
            Assert.False(SectionCatalog.DesktopOnly(id));
            Assert.False(SectionCatalog.Unmarked(id));
        }

        [Fact]
        public void PinsUseExactIds()
        {
            SessionPins.Toggle("abc");
            SessionPins.Toggle(null);
            Assert.True(SessionPins.Contains("abc"));
            Assert.False(SessionPins.Contains("ABC"));
            Assert.False(SessionPins.Contains(null));
            SessionPins.Toggle("abc");
            Assert.False(SessionPins.Contains("abc"));
        }
    }
}
