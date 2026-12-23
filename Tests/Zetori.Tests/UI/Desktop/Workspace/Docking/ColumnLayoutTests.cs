// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Desktop.Workspace.Docking;

namespace Zetori.Tests.UI.Desktop.Workspace.Docking
{
    public sealed class ColumnLayoutTests
    {
        private const float Low = ColumnLayout.BottomRow;

        [Theory]
        [InlineData(618, 166, 3)]
        [InlineData(498, 166, 3)]
        [InlineData(618, 246, 3)]
        [InlineData(824, 286, 3)]
        [InlineData(320, 166, 2)]
        public void SavedColumnsAcceptPreviousAndCurrentPitch(float offset, float stride, int column)
        {
            Assert.Equal(column, ColumnLayout.SavedColumn(offset, stride));
        }

        private static ColumnLayout Grid()
        {
            var layout = new ColumnLayout(3, 4);
            layout.Arrange(new[] { 0, 0, 1, 2 }, new[] { 2f, 1f, Low, Low + 1 });
            return layout;
        }

        [Fact]
        public void AWindowHandedOverKeepsItsPlace()
        {
            var layout = Grid();
            layout.SetHidden(2, true);
            layout.Replace(2, 0);
            Assert.Equal(new[] { 1 }, layout.Stacked(0));
            Assert.Equal(new[] { 0 }, layout.Order(1, true));
            layout.SetHidden(2, false);
            Assert.Equal(new[] { 0, 2 }, layout.Order(1, true));
            layout.Replace(1, 0);
            Assert.Equal(new[] { 0, 1 }, layout.Order(0, false));
            Assert.False(layout.IsBottomDocked(0));
        }

        [Fact]
        public void APanelIsFoundInItsStackCountingOnlyVisibleNeighbours()
        {
            var layout = Grid();
            Assert.Equal((0, 1, false), layout.Find(0));
            Assert.Equal((2, 0, true), layout.Find(3));
            layout.SetHidden(1, true);
            Assert.Equal((0, 0, false), layout.Find(0));
            layout.Lift(0);
            Assert.Equal(-1, layout.Find(0).Lane);
        }

        private static ColumnLayout Sides(int[] lanes)
        {
            var layout = new ColumnLayout(lanes.Length, lanes.Length);
            layout.Arrange(lanes, new float[lanes.Length]);
            return layout;
        }

        private static void One(ColumnLayout layout) => layout.FitColumns(160, Even(layout), 160, false);

        private static float[] Even(ColumnLayout layout, float width = 160) =>
            Enumerable.Repeat(width, layout.ColumnCapacity * 2).ToArray();

        [Fact]
        public void RightColumnsDockFromTheRightEdgeAndFoldBackOnNarrowScreens()
        {
            var layout = Sides(new[] { 0, 3, 4 });
            float[] widths = Even(layout), sizes = { 30, 30, 30 };
            layout.FitColumns(584, widths, 160, true);
            Assert.Equal((1, 2), (layout.LeftColumns, layout.RightColumns));
            Assert.Equal(432, layout.LaneX(3, 600));
            Assert.Equal(266, layout.LaneX(4, 600));
            Assert.Equal(3, layout.DropTarget(560, 8, 30, 600, 500, sizes).Lane);
            Assert.Equal(4, layout.DropTarget(300, 8, 30, 600, 500, sizes).Lane);
            Assert.Equal(0, layout.DropTarget(180, 8, 30, 600, 500, sizes).Lane);
            Assert.False(layout.Folded);
            layout.FitColumns(400, widths, 160, true);
            Assert.Equal((1, 1), (layout.LeftColumns, layout.RightColumns));
            Assert.Equal(new[] { 1, 2 }, layout.Stacked(3));
            Assert.True(layout.Folded);
            layout.FitColumns(200, widths, 160, true);
            Assert.Equal((1, 0), (layout.LeftColumns, layout.RightColumns));
            Assert.Equal(new[] { 0, 1, 2 }, layout.Stacked(0));
        }

        [Fact]
        public void TheSideWithMoreColumnsFoldsFirst()
        {
            var layout = Sides(new[] { 0, 1, 2, 4 });
            layout.FitColumns(500, Even(layout), 160, true);
            Assert.Equal(new[] { 1, 2 }, layout.Stacked(1));
            Assert.Equal(new[] { 3 }, layout.Stacked(4));
            layout = Sides(new[] { 0, 1, 4, 5 });
            layout.FitColumns(500, Even(layout), 160, true);
            Assert.Equal(new[] { 2, 3 }, layout.Stacked(4));
            Assert.Equal((2, 1), (layout.LeftColumns, layout.RightColumns));
        }

        [Fact]
        public void EmptySpaceTakesTheNearestColumnOfItsHalf()
        {
            var layout = Sides(new[] { 0, 0, 3 });
            float[] sizes = { 30, 30, 30 };
            layout.FitColumns(984, Even(layout), 160, true);
            Assert.Equal((3, 3), (layout.LeftColumns, layout.RightColumns));
            Assert.Equal(1, layout.DropTarget(250, 8, 30, 1000, 500, sizes).Lane);
            Assert.Equal(2, layout.DropTarget(490, 8, 30, 1000, 500, sizes).Lane);
            Assert.Equal(5, layout.DropTarget(510, 8, 30, 1000, 500, sizes).Lane);
            Assert.Equal(4, layout.DropTarget(740, 8, 30, 1000, 500, sizes).Lane);
            layout.FitColumns(984, Even(layout), 160, false);
            Assert.Equal((3, 0), (layout.LeftColumns, layout.RightColumns));
            Assert.Equal(2, layout.DropTarget(900, 8, 30, 1000, 500, sizes).Lane);
        }

        [Fact]
        public void WithoutRightDockingThosePanelsStackInTheLastLeftColumn()
        {
            var layout = Sides(new[] { 0, 3, 4 });
            layout.FitColumns(400, Even(layout), 160, false);
            Assert.Equal((2, 0), (layout.LeftColumns, layout.RightColumns));
            Assert.Equal(new[] { 1, 2 }, layout.Stacked(1));
            Assert.True(layout.Folded);
        }

        [Theory]
        [InlineData(100, 160)]
        [InlineData(371, 160)]
        [InlineData(372, 160)]
        [InlineData(1000, 240.5f)]
        [InlineData(5000, 160)]
        public void EvenColumnsFitAsManyAsBefore(float screen, float width)
        {
            var layout = Sides(new[] { 0, 1, 2, 3 });
            layout.FitColumns(screen - 16, Even(layout, width), width, false);
            Assert.Equal(layout.ColumnsThatFit(screen, width), layout.LeftColumns);
        }

        [Fact]
        public void WideColumnsShrinkBeforeTheyFold()
        {
            var layout = Sides(new[] { 0, 1 });
            layout.FitColumns(500, new[] { 300f, 260f, 160f, 160f }, 160, false);
            Assert.Equal(2, layout.LeftColumns);
            Assert.InRange(layout.DisplayWidths[0] + layout.DisplayWidths[1] + 6, 499.9f, 500.1f);
            Assert.True(layout.DisplayWidths[0] > layout.DisplayWidths[1] && layout.DisplayWidths[1] > 160);
            layout.FitColumns(300, new[] { 300f, 260f, 160f, 160f }, 160, false);
            Assert.Equal(1, layout.LeftColumns);
            Assert.Equal(300, layout.DisplayWidths[0]);
            layout.FitColumns(130, new[] { 300f, 260f, 160f, 160f }, 160, false);
            Assert.Equal(130, layout.DisplayWidths[0]);
        }

        [Fact]
        public void AColumnCanGrowUntilItReachesTheOthers()
        {
            var layout = Sides(new[] { 0, 1, 3 });
            layout.FitColumns(984, Even(layout), 160, true);
            Assert.Equal(652, layout.RoomFor(0, 984));
            Assert.Equal(652, layout.RoomFor(3, 984));
        }

        [Fact]
        public void CarriedPanelsVisitEveryColumnFromLeftToRight()
        {
            var layout = Sides(new[] { 0, 0, 3 });
            layout.FitColumns(984, Even(layout), 160, true);
            var visited = new List<int> { 0 };
            while (layout.Beside(visited[visited.Count - 1], 1, 1000) is int next && next != visited[visited.Count - 1]) visited.Add(next);
            Assert.Equal(new[] { 0, 1, 2, 5, 4, 3 }, visited);
            Assert.Equal(5, layout.Beside(4, -1, 1000));
            Assert.Equal(0, layout.Beside(0, -1, 1000));
            layout.FitColumns(700, Even(layout), 160, true);
            Assert.Equal(1, layout.Beside(0, 1, 716));
            Assert.Equal(4, layout.Beside(1, 1, 716));
            Assert.Equal(3, layout.Beside(4, 1, 716));
        }

        [Fact]
        public void CarriedPanelsPassFromTheTopStackIntoTheBottomOne()
        {
            var layout = new ColumnLayout(1, 4);
            layout.Arrange(new int[4], new[] { 0f, 1f, Low, Low + 1 });
            layout.Step(0, 1);
            Assert.Equal((0, 1, false), layout.Find(0));
            layout.Step(0, 1);
            Assert.Equal((0, 0, true), layout.Find(0));
            layout.Step(0, 1);
            layout.Step(0, 1);
            layout.Step(0, 1);
            Assert.Equal((0, 2, true), layout.Find(0));
            for (int i = 0; i < 3; i++) layout.Step(0, -1);
            Assert.Equal((0, 1, false), layout.Find(0));
        }

        [Fact]
        public void OnlyColumnsWithVisiblePanelsClaimSpace()
        {
            var layout = Sides(new[] { 0, 1, 3 });
            layout.SetHidden(2, true);
            layout.FitColumns(400, Even(layout), 160, true);
            Assert.Equal((2, 0), (layout.LeftColumns, layout.RightColumns));
            Assert.Equal(new[] { 1, 2 }, layout.Stacked(1));
            layout.Arrange(new[] { 0, 1, 3 }, new float[3]);
            layout.SetHidden(2, false);
            layout.FitColumns(400, Even(layout), 160, true);
            Assert.Equal(new[] { 0, 1 }, layout.Stacked(0));
            Assert.Equal(new[] { 2 }, layout.Stacked(3));
        }

        [Fact]
        public void SavedPlacesRoundTripOnBothSides()
        {
            Assert.Equal((DockSide.Right, 1), ColumnLayout.SavedPlace(ColumnLayout.SavedX(DockSide.Right, 1, 166), 166));
            Assert.Equal(100008f, ColumnLayout.SavedX(DockSide.Right, 0, 166));
            Assert.Equal((DockSide.Left, 2), ColumnLayout.SavedPlace(340, 166));
            Assert.Equal((DockSide.Left, 3), ColumnLayout.SavedPlace(626, 166));
        }

        [Fact]
        public void RightPanelsStackAndPreviewLikeLeftOnes()
        {
            var layout = Sides(new[] { 3, 3, 0 });
            layout.FitColumns(584, Even(layout), 160, true);
            float[] heights = { 40, 60, 70 };
            var y = new float[3];
            Assert.Equal(54, layout.PlaceWithPreview(heights, 8, 400, (3, 1, false, 30), y));
            Assert.Equal(new float[] { 8, 90, 8 }, y);
        }

        [Fact]
        public void NarrowScreenKeepsSeparateDockingEdges()
        {
            var layout = Grid();
            One(layout);
            Assert.Equal(1, layout.LeftColumns);
            Assert.Equal(new[] { 1, 0 }, layout.Order(0, false));
            Assert.Equal(new[] { 2, 3 }, layout.Order(0, true));
            Assert.Empty(layout.Stacked(1));
            Assert.Empty(layout.Stacked(2));
        }

        [Fact]
        public void MovingTwiceChangesEdgeWithoutDuplicatingPanel()
        {
            var layout = Grid();
            layout.Dock(0, 1, 0, true);
            Assert.Equal(new[] { 0, 2 }, layout.Order(1, true));
            layout.Dock(0, 2, 0, false);
            Assert.False(layout.IsBottomDocked(0));
            Assert.Equal(new[] { 0, 3 }, layout.Stacked(2));
            Assert.Equal(new[] { 1, 2, 0, 3 }, Enumerable.Range(0, 3).SelectMany(layout.Stacked));
        }

        [Fact]
        public void HiddenPanelsRetainTheirStackPositions()
        {
            var layout = Grid();
            layout.SetHidden(1, true);
            Assert.Equal(0, Assert.Single(layout.Order(0, false)));
            layout.SetHidden(1, false);
            Assert.Equal(new[] { 1, 0 }, layout.Order(0, false));
        }

        [Theory]
        [InlineData(0, 100)]
        [InlineData(1, 100)]
        [InlineData(0, 400)]
        [InlineData(1, 400)]
        public void PreviewMatchesBottomDropOnEitherSideOfNeighbour(int slot, int bottom)
        {
            var layout = Grid();
            One(layout);
            layout.Lift(2);
            float[] heights = { 10, 20, 30, 40 };
            var positions = new float[4];
            float preview = layout.PlaceWithPreview(heights, 8, bottom, (0, slot, true, 30), positions);
            float neighbour = positions[3];
            layout.Dock(2, 0, slot, true);
            layout.PlaceWithPreview(heights, 8, bottom, null, positions);
            Assert.Equal(positions[2], preview);
            Assert.Equal(positions[3], neighbour);
        }

        [Fact]
        public void BottomStackMovesDownWhenVerticalSpaceRunsOut()
        {
            var layout = Grid();
            One(layout);
            var y = new float[4];
            layout.PlaceWithPreview(new float[] { 10, 20, 30, 40 }, 8, 80, null, y);
            Assert.Equal(new float[] { 34, 8, 50, 86 }, y);
        }
    }
}
