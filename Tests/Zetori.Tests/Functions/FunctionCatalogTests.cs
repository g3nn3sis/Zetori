// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Functions;
using Zetori.UI;

namespace Zetori.Tests.Functions
{
    public sealed class FunctionCatalogTests
    {
        private static readonly PanelId[] AlwaysShown =
        {
            PanelId.Main, PanelId.Functions, PanelId.Presets, PanelId.PlayerSettings, PanelId.Theme, PanelId.Notifications, PanelId.Keybinds
        };

        private static IEnumerable<PanelId> Panels => Enumerable.Range(0, (int)PanelId.Count).Select(i => (PanelId)i);

        [Fact]
        public void CatalogListsEveryFunctionInOrder()
        {
            Assert.Equal(Enumerable.Range(0, (int)FunctionId.Count), FunctionCatalog.All.Select(function => (int)function.Id));
            Assert.All(FunctionCatalog.All, function => Assert.NotEmpty(function.Description));
            Assert.Equal(FunctionCatalog.All.Count, FunctionCatalog.All.Select(function => function.Name).Distinct().Count());
        }

        [Fact]
        public void GeneralControlsStayWhenNothingIsLoaded()
        {
            var shown = Panels.Where(panel => FunctionCatalog.Shows(panel, _ => false));
            Assert.Equal(AlwaysShown.OrderBy(id => id), shown);
        }

        [Fact]
        public void EveryPanelShowsWhenEverythingIsLoaded() =>
            Assert.All(Panels, panel => Assert.True(FunctionCatalog.Shows(panel, _ => true)));

        [Theory]
        [InlineData((int)FunctionId.Camera)]
        [InlineData((int)FunctionId.VrCamera)]
        [InlineData((int)FunctionId.Replay)]
        public void CaptureShowsWithAnyFunctionThatUsesIt(int function) =>
            Assert.True(FunctionCatalog.Shows(PanelId.Capture, id => id == (FunctionId)function));

        [Fact]
        public void CastingPanelsNeedCasting()
        {
            Assert.False(FunctionCatalog.Shows(PanelId.Leaderboard, id => id != FunctionId.Casting));
            Assert.True(FunctionCatalog.Shows(PanelId.Leaderboard, id => id == FunctionId.Casting));
        }
    }
}
