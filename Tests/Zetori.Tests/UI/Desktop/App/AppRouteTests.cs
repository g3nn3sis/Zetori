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
            var placed = AppMap.Pages.Append(AppPageId.Search).SelectMany(AppMap.Views).ToArray();
            Assert.Equal((AppView[])Enum.GetValues(typeof(AppView)), placed.OrderBy(view => view));
            Assert.All(placed, view => Assert.NotEmpty(AppMap.Title(view)));
        }

        [Fact]
        public void ViewsThatShowAPanelShowTheirOwn()
        {
            foreach (AppView view in (AppView[])Enum.GetValues(typeof(AppView)))
                if (AppMap.FormOf(view) is { } panel) Assert.Equal(AppMap.PageOf(view), AppMap.PageOf(AppMap.ViewOf(panel)));
        }

        [Fact]
        public void SearchIsNotAPlaceInTheSidebar() => Assert.DoesNotContain(AppPageId.Search, AppMap.Pages);

        [Fact]
        public void TheSidebarGroupsItsPages() =>
            Assert.Equal(new[] { AppPageId.Live, AppPageId.Looks, AppPageId.You }, AppMap.Pages.Where(AppMap.StartsGroup));

        [Fact]
        public void PlayersComeRightBelowHome() => Assert.Equal(new[] { AppPageId.Home, AppPageId.Players }, AppMap.Pages.Take(2));

        [Fact]
        public void SettingsHoldsNoFeatures()
        {
            Assert.Equal(AppPageId.Presets, AppMap.PageOf(AppMap.ViewOf(PanelId.Presets)));
            Assert.Equal(AppPageId.Players, AppMap.PageOf(AppMap.ViewOf(PanelId.CheatAlerts)));
            Assert.Equal(AppPageId.You, AppMap.PageOf(AppMap.ViewOf(PanelId.Wasd)));
        }

        [Fact]
        public void APageWhoseFirstTabIsGoneOpensTheNext()
        {
            route.Open(AppView.Wardrobe);
            route.KeepWithin(view => view != AppView.Wardrobe);
            Assert.Equal(AppView.Movement, route.View);
        }

        [Theory]
        [InlineData((int)AppView.Broadcast, "Broadcast")]
        [InlineData((int)AppView.Framing, "Live, Framing")]
        [InlineData((int)AppView.Score, "Match, Score")]
        public void AResultSaysWhereItIsWithoutRepeatingItself(int view, string expected) => Assert.Equal(expected, AppMap.Where((AppView)view));

        [Fact]
        public void LeavingSearchGoesBackToThePageBefore()
        {
            route.Open(AppView.Keys);
            route.Open(AppView.Search);
            Assert.Equal("Keys", route.Format());
            route.Leave();
            Assert.Equal(AppView.Keys, route.View);
        }

        [Fact]
        public void APageOpensOnTheTabYouLeft()
        {
            route.Open(AppView.Effects);
            route.Open(AppPageId.Home);
            route.Open(AppPageId.Looks);
            Assert.Equal(AppView.Effects, route.View);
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
            Assert.Equal(AppView.Score, route.View);
        }

        [Theory]
        [InlineData("Keys", (int)AppView.Keys)]
        [InlineData("", (int)AppView.Home)]
        [InlineData("Gone", (int)AppView.Home)]
        [InlineData("999", (int)AppView.Home)]
        [InlineData("Search", (int)AppView.Home)]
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
