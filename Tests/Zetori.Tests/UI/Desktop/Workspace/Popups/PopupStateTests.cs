// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Desktop.Workspace.Popups;

namespace Zetori.Tests.UI.Desktop.Workspace.Popups
{
    public sealed class PopupStateTests
    {
        private static readonly (float X, float Y, float Width, float Height) Anchor = (100, 50, 120, 20);

        [Theory]
        [InlineData(50, 160, 72, 160)]
        [InlineData(500, 160, 338, 160)]
        [InlineData(200, 900, 222, 374)]
        [InlineData(300, 900, 4, 294)]
        public void MenusOpenBelowUnlessThereIsMoreRoomAbove(float y, float height, float top, float shown)
        {
            Assert.Equal((100, top, 120, shown), PopupPlacement.Place((100, y, 120, 20), 120, height, 800, 600));
        }

        [Fact]
        public void MenusStayBetweenTheSidesOfTheScreen()
        {
            Assert.Equal(676, PopupPlacement.Place((760, 50, 20, 20), 120, 160, 800, 600).X);
            Assert.Equal(4, PopupPlacement.Place((-30, 50, 20, 20), 120, 160, 800, 600).X);
            Assert.Equal((4, 4, 92, 44), PopupPlacement.Place(Anchor, 300, 160, 100, 100));
        }

        [Fact]
        public void PicksReachTheirOwnerOnce()
        {
            var state = new PopupState();
            object owner = new(), other = new();
            state.Open(owner, 1);
            Assert.True(state.Keep(owner, Anchor, new[] { "Low", "High" }, 0, 1));
            Assert.False(state.Keep(other, Anchor, new[] { "Low", "High" }, 0, 1));
            state.Pick(1, 1);
            Assert.False(state.IsOpen);
            Assert.False(state.Take(other, out _));
            Assert.True(state.Take(owner, out int index));
            Assert.Equal(1, index);
            Assert.False(state.Take(owner, out _));
        }

        [Fact]
        public void PicksOutsideAShrunkenListAreIgnored()
        {
            var state = new PopupState();
            object owner = new();
            state.Open(owner, 1);
            state.Keep(owner, Anchor, new[] { "Low", "Medium", "High" }, 0, 1);
            state.Keep(owner, Anchor, new[] { "Low" }, 0, 2);
            state.Pick(2, 2);
            state.Pick(-1, 2);
            Assert.False(state.Take(owner, out _));
            Assert.True(state.IsOpen);
            Assert.False(state.Keep(owner, Anchor, Array.Empty<string>(), 0, 3));
            Assert.False(state.IsOpen);
        }

        [Fact]
        public void ListsCloseWhenTheirControlDisappearsOrMoves()
        {
            var state = new PopupState();
            object owner = new();
            string[] options = { "Low", "High" };
            state.Open(owner, 1);
            state.Keep(owner, null, options, 0, 1);
            Assert.Null(state.Anchor);
            state.Keep(owner, Anchor, options, 0, 2);
            state.Advance(3);
            Assert.True(state.IsOpen);
            state.Advance(4);
            Assert.False(state.IsOpen);
            state.Open(owner, 5);
            state.Keep(owner, Anchor, options, 0, 5);
            Assert.True(state.Keep(owner, (105, 50, 120, 20), options, 0, 6));
            Assert.Equal(105, state.Anchor!.Value.X);
            Assert.False(state.Keep(owner, (110, 50, 120, 20), options, 0, 7));
        }

        [Fact]
        public void APickWaitsForItsControlOnlyBriefly()
        {
            var state = new PopupState();
            object owner = new();
            state.Open(owner, 1);
            state.Keep(owner, Anchor, new[] { "Low", "High" }, 0, 1);
            state.Pick(1, 1);
            state.Advance(2);
            state.Advance(3);
            Assert.False(state.Take(owner, out _));
        }

        [Fact]
        public void EntriesRunOnceAfterTheMenuCloses()
        {
            int runs = 0;
            var entries = new[]
            {
                new MenuEntry("Copy", () => runs++),
                MenuEntry.Separator()
            };
            var state = new PopupState();
            state.Open(entries, Anchor);
            state.Advance(1);
            state.Advance(9);
            Assert.True(state.IsOpen);
            state.Pick(1, 9);
            Assert.True(state.IsOpen);
            state.Pick(0, 9);
            Assert.False(state.IsOpen);
            Assert.Equal(0, runs);
            Assert.Same(entries[0], state.TakeEntry());
            Assert.Null(state.TakeEntry());
        }

        [Fact]
        public void APressOutsideClosesMenusExceptTheOneItOpened()
        {
            var state = new PopupState();
            state.Open(new[] { new MenuEntry("Copy", () => { }) }, null);
            state.Advance(4);
            state.Press(4);
            Assert.True(state.IsOpen);
            state.Advance(5);
            state.Press(5);
            Assert.False(state.IsOpen);
        }

        [Fact]
        public void AMenuOpenedByAPressSurvivesThatPress()
        {
            var state = new PopupState();
            state.Open(new[] { new MenuEntry("Copy", () => { }) }, null);
            state.Press(7);
            Assert.True(state.IsOpen);
            state.Press(8);
            Assert.False(state.IsOpen);
        }

        [Fact]
        public void ClosedMenusKeepInputUntilTheFrameIsOver()
        {
            var state = new PopupState();
            Assert.False(state.Blocks);
            state.Open(new[] { new MenuEntry("Copy", () => { }) }, null);
            state.Advance(1);
            state.Close();
            Assert.True(state.Blocks);
            state.Advance(2);
            Assert.True(state.Blocks);
            state.Advance(3);
            Assert.False(state.Blocks);
        }
    }
}
