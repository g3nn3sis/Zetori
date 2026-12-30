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
        private readonly AppRoute route = new AppRoute();

        [Fact]
        public void EveryPanelHasAPage()
        {
            for (int i = 0; i < (int)PanelId.Count; i++)
            {
                AppView view = AppMap.ViewOf((PanelId)i);
                Assert.Contains(view, AppMap.Views(AppMap.PageOf(view)));
                Assert.True(view != AppView.Home || (PanelId)i is PanelId.Main or PanelId.MapLoader, $"{(PanelId)i} has no page of its own");
            }
        }

        [Fact]
        public void EveryViewIsOnOnePageAndHasATitle()
        {
            var placed = AppMap.Pages.SelectMany(AppMap.Views).ToArray();
            Assert.Equal((AppView[])Enum.GetValues(typeof(AppView)), placed.OrderBy(view => view));
            Assert.All(placed, view => Assert.NotEmpty(AppMap.Title(view)));
        }

        [Fact]
        public void ViewsThatShowAPanelShowTheirOwn()
        {
            foreach (AppView view in (AppView[])Enum.GetValues(typeof(AppView)))
                if (AppMap.PanelOf(view) is { } panel) Assert.Equal(view, AppMap.ViewOf(panel, view == AppView.FineTune));
        }

        [Fact]
        public void AFoundShaderSettingOpensFineTuning() =>
            Assert.Equal((AppView.Light, AppView.FineTune), (AppMap.ViewOf(PanelId.Zfx), AppMap.ViewOf(PanelId.Zfx, true)));

        [Fact]
        public void APageOpensOnTheTabYouLeft()
        {
            route.Open(AppView.Sky);
            route.Open(AppPageId.Home);
            route.Open(AppPageId.Looks);
            Assert.Equal(AppView.Sky, route.View);
        }

        [Fact]
        public void LeavingTheWardrobeGoesBack()
        {
            route.Open(AppView.Keys);
            route.Open(AppView.Wardrobe);
            route.Leave();
            Assert.Equal(AppView.Keys, route.View);
        }

        [Fact]
        public void ATabThatGoesAwayFallsBackToItsPage()
        {
            route.Open(AppView.Rules);
            route.KeepWithin(view => view is not (AppView.Teams or AppView.Rules or AppView.Flags));
            Assert.Equal(AppView.Live, route.View);
        }

        [Theory]
        [InlineData("Keys", (int)AppView.Keys)]
        [InlineData("", (int)AppView.Home)]
        [InlineData("Gone", (int)AppView.Home)]
        [InlineData("999", (int)AppView.Home)]
        public void TheLastPageComesBack(string saved, int expected)
        {
            route.Restore(saved);
            Assert.Equal((AppView)expected, route.View);
        }

        [Fact]
        public void TheWardrobeIsNotTheRememberedPage()
        {
            route.Open(AppView.Wardrobe);
            Assert.Equal("Home", route.Format());
        }
    }
}
