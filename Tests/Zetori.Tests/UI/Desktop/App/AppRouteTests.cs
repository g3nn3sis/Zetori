// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Sections;
using Zetori.UI;
using Zetori.UI.Desktop.App;
using Zetori.UI.Search;

namespace Zetori.Tests.UI.Desktop.App
{
    public sealed class AppRouteTests
    {
        private readonly AppRoute route = new AppRoute();

        [Fact]
        public void EverySectionHasAPage()
        {
            for (int i = 0; i < (int)SectionId.Count; i++)
            {
                AppView view = AppMap.ViewOf((SectionId)i);
                Assert.Contains(view, AppMap.Views(AppMap.PageOf(view)));
                Assert.True(view != AppView.Home || (SectionId)i is SectionId.Main or SectionId.MapLoader, $"{(SectionId)i} has no page of its own");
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
        public void ViewsThatShowASectionShowTheirOwn()
        {
            foreach (AppView view in (AppView[])Enum.GetValues(typeof(AppView)))
                if (AppMap.FormOf(view) is { } section) Assert.Equal(AppMap.PageOf(view), AppMap.PageOf(AppMap.ViewOf(section)));
        }

        [Fact]
        public void SearchIsNotAPlaceInTheSidebar() => Assert.DoesNotContain(AppPageId.Search, AppMap.Pages);

        [Fact]
        public void TheSidebarGroupsItsPages() =>
            Assert.Equal(new[] { AppPageId.Live, AppPageId.Replays, AppPageId.Graphics, AppPageId.Wardrobe }, AppMap.Pages.Where(AppMap.StartsGroup));

        [Fact]
        public void PlayersComeRightBelowHome() => Assert.Equal(new[] { AppPageId.Home, AppPageId.Players }, AppMap.Pages.Take(2));

        [Fact]
        public void SettingsHoldsNoFeatures()
        {
            Assert.Equal(AppPageId.Presets, AppMap.PageOf(AppMap.ViewOf(SectionId.Presets)));
            Assert.Equal(AppPageId.Players, AppMap.PageOf(AppMap.ViewOf(SectionId.CheatAlerts)));
            Assert.Equal(AppPageId.Movement, AppMap.PageOf(AppMap.ViewOf(SectionId.Wasd)));
        }

        [Fact]
        public void APageWhoseFirstTabIsGoneOpensTheNext()
        {
            route.Open(AppView.Shaders);
            route.KeepWithin(view => view != AppView.Shaders);
            Assert.Equal(AppView.Effects, route.View);
        }

        [Theory]
        [InlineData("camera", (int)AppPageId.Camera)]
        [InlineData("fov", (int)AppPageId.Camera)]
        [InlineData("field of view", (int)AppPageId.Camera)]
        [InlineData("orbit", (int)AppPageId.Camera)]
        [InlineData("freecam", (int)AppPageId.Camera)]
        [InlineData("vertical", (int)AppPageId.Camera)]
        [InlineData("letterbox", (int)AppPageId.Camera)]
        [InlineData("obs", (int)AppPageId.Streaming)]
        [InlineData("discord", (int)AppPageId.Streaming)]
        [InlineData("shaders", (int)AppPageId.Graphics)]
        [InlineData("bloom", (int)AppPageId.Graphics)]
        [InlineData("fire", (int)AppPageId.Graphics)]
        [InlineData("time", (int)AppPageId.Sky)]
        [InlineData("rain", (int)AppPageId.Sky)]
        [InlineData("nametags", (int)AppPageId.Overlays)]
        [InlineData("cosmetics", (int)AppPageId.Wardrobe)]
        [InlineData("wasd", (int)AppPageId.Movement)]
        [InlineData("autoref", (int)AppPageId.Match)]
        [InlineData("soundboard", (int)AppPageId.Sound)]
        [InlineData("mp4", (int)AppPageId.Replays)]
        [InlineData("opacity", (int)AppPageId.Settings)]
        [InlineData("keybinds", (int)AppPageId.Settings)]
        [InlineData("fps", (int)AppPageId.Settings)]
        public void TheWordYouLookForLeadsToItsPage(string word, int page)
        {
            AppView best = AppMap.Pages.SelectMany(AppMap.Views)
                .OrderByDescending(view => SearchRank.Of(AppMap.Sought(view), AppMap.Title(AppMap.PageOf(view)), AppMap.About(view), word, SearchRank.Terms(word))).First();
            Assert.Equal((AppPageId)page, AppMap.PageOf(best));
        }

        [Fact]
        public void EveryPageSaysWhatItHolds() => Assert.All(AppMap.Pages, page => Assert.NotEmpty(AppMap.About(page)));

        [Theory]
        [InlineData((int)AppView.Streaming, "Streaming")]
        [InlineData((int)AppView.Framing, "Camera, Framing")]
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
            route.Open(AppPageId.Graphics);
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
