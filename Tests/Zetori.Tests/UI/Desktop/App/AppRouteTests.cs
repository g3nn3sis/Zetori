// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI;
using Zetori.UI.Desktop.App;

namespace Zetori.Tests.UI.Desktop.App
{
    public sealed class AppRouteTests
    {
        private readonly AppRoute route = new AppRoute(PanelCatalog.Groups);

        private static bool Everything(PanelId id) => true;

        [Fact]
        public void EveryPanelOpensInItsOwnSection()
        {
            for (int i = 0; i < (int)PanelId.Count; i++)
            {
                var id = (PanelId)i;
                route.OpenPanel(id);
                Assert.Contains(id, route.Current.Panels);
                Assert.Contains(id, route.Shown(false, Everything));
                Assert.Equal(new[] { id }, route.Shown(true, Everything));
            }
        }

        [Fact]
        public void EverySectionHasADescription() =>
            Assert.All(PanelCatalog.Groups, group => Assert.NotEmpty(AppSections.Description(group.Title)));

        [Fact]
        public void TheWardrobeFillsThePageAndGoesBackToWhereYouWere()
        {
            route.OpenPanel(PanelId.Sky);
            route.OpenPanel(PanelId.Wardrobe);
            Assert.Equal(new[] { PanelId.Wardrobe }, route.Shown(false, Everything));
            route.Back();
            Assert.Equal(PanelId.Sky, route.Panel);
            route.OpenSection(0);
            Assert.DoesNotContain(PanelId.Wardrobe, route.Shown(false, Everything));
        }

        [Fact]
        public void HiddenPanelsAreLeftOut()
        {
            route.OpenSection(4);
            Assert.DoesNotContain(route.Shown(false, id => !PanelCatalog.IsAutoRefPart(id)), PanelCatalog.IsAutoRefPart);
            Assert.Equal(new[] { PanelId.TagManager }, route.Shown(true, id => id != PanelId.AutoRef));
        }

        [Fact]
        public void TheLastPageComesBack()
        {
            route.OpenPanel(PanelId.Keybinds);
            var next = new AppRoute(PanelCatalog.Groups);
            next.Restore(route.Format());
            Assert.Equal(PanelId.Keybinds, next.Panel);
            route.OpenSection(3);
            next.Restore(route.Format());
            Assert.Equal((3, null), (next.Section, next.Panel));
        }

        [Theory]
        [InlineData("")]
        [InlineData("Gone")]
        [InlineData("999")]
        public void AnUnknownPageOpensTheFirstSection(string saved)
        {
            route.OpenPanel(PanelId.Keybinds);
            route.Restore(saved);
            Assert.Equal((0, null), (route.Section, route.Panel));
        }

        [Fact]
        public void TheWardrobeIsNotTheRememberedPage()
        {
            route.OpenPanel(PanelId.Wardrobe);
            Assert.Equal("Play", route.Format());
        }
    }
}
