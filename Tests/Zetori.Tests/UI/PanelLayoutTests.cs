// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI;

namespace Zetori.Tests.UI
{
    public sealed class PanelLayoutTests
    {
        private const int PanelCount = (int)PanelId.Count;

        [Fact]
        public void HiddenPanelIsNotOrdered()
        {
            PanelLayout layout = Arranged(1, id => 0);
            layout.SetHidden(PanelId.Camera, true);
            List<PanelId> order = layout.Order(0, null);
            Assert.DoesNotContain(PanelId.Camera, order);
            Assert.Equal(PanelCount - 1, order.Count);
            layout.SetHidden(PanelId.Camera, false);
            Assert.Contains(PanelId.Camera, layout.Order(0, null));
        }

        [Fact]
        public void HiddenPanelTakesNoSlot()
        {
            PanelLayout layout = Arranged(1, id => 0);
            float[] heights = Enumerable.Repeat(20f, PanelCount).ToArray();
            layout.SetHidden(PanelId.Main, true);
            Assert.Equal(0, layout.SlotIndex(0, null, heights, 6f, 0f, 5f));
            Assert.Equal(1, layout.SlotIndex(0, null, heights, 6f, 0f, 30f));
            Assert.Equal(PanelCount - 1, layout.SlotIndex(0, null, heights, 6f, 0f, 10000f));
        }

        [Fact]
        public void WideMovesOutOfLastColumn()
        {
            PanelLayout layout = Arranged(3, id => id == PanelId.Camera || id == PanelId.Time ? 1 : 0);
            layout.SetWide(PanelId.Camera);
            layout.Fit(2);
            Assert.True(layout.Find(PanelId.Camera, out int wideColumn, out _));
            Assert.Equal(0, wideColumn);
            Assert.True(layout.Find(PanelId.Time, out int narrowColumn, out _));
            Assert.Equal(1, narrowColumn);
        }

        [Fact]
        public void WideStaysInOnlyColumn()
        {
            PanelLayout layout = Arranged(3, id => id == PanelId.Camera ? 2 : 0);
            layout.SetWide(PanelId.Camera);
            layout.Fit(1);
            Assert.True(layout.Find(PanelId.Camera, out int column, out _));
            Assert.Equal(0, column);
        }

        [Fact]
        public void ClearOfSkipsBlockedRange()
        {
            var block = new List<(float Top, float Bottom)> { (10f, 50f) };
            Assert.Equal(56f, PanelLayout.ClearOf(block, 30f, 20f, 6f));
            Assert.Equal(70f, PanelLayout.ClearOf(block, 70f, 20f, 6f));
            var adjacent = new List<(float Top, float Bottom)> { (52f, 80f), (10f, 50f) };
            Assert.Equal(86f, PanelLayout.ClearOf(adjacent, 30f, 20f, 6f));
            Assert.Equal(0f, PanelLayout.ClearOf(new List<(float Top, float Bottom)>(), 0f, 20f, 6f));
        }

        [Fact]
        public void ClearAboveEndsWhenRoundingLeavesATouch()
        {
            const float top = 24.876f;
            const float height = 336.214478f;
            const float gap = 6f;
            var block = new List<(float Top, float Bottom)> { (top, top + 50f) };
            float cleared = float.NaN;
            var search = new Thread(() => cleared = PanelLayout.ClearAbove(block, -3.8690834f, height, gap)) { IsBackground = true };
            search.Start();
            Assert.True(search.Join(TimeSpan.FromSeconds(30)));
            Assert.Equal(top - gap - height, cleared, 3);
        }

        [Fact]
        public void DockedPanelStacksFromTheBottom()
        {
            PanelLayout layout = Arranged(1, id => 0);
            float[] heights = Enumerable.Repeat(20f, PanelCount).ToArray();
            float[] placed = new float[PanelCount];
            Move(layout, PanelId.Camera, 0, 0, true);
            Move(layout, PanelId.Time, 0, 1, true);
            layout.Place(null, heights, 6f, 0f, 2000f, null, placed);
            Assert.Equal(0f, placed[(int)PanelId.Main]);
            Assert.Equal(1980f, placed[(int)PanelId.Time]);
            Assert.Equal(1954f, placed[(int)PanelId.Camera]);
            Assert.Equal(0, layout.SlotIndex(0, null, heights, 6f, 2000f, 1000f, true));
            Assert.Equal(2, layout.SlotIndex(0, null, heights, 6f, 2000f, 2000f, true));
        }

        [Fact]
        public void BottomStackNeverOverlapsTopStack()
        {
            PanelLayout layout = Arranged(1, id => 0);
            float[] heights = Enumerable.Repeat(20f, PanelCount).ToArray();
            float[] placed = new float[PanelCount];
            Move(layout, PanelId.Camera, 0, 0, true);
            layout.Place(null, heights, 6f, 0f, 100f, null, placed);
            Assert.Equal((PanelCount - 1) * 26f, placed[(int)PanelId.Camera]);
        }

        [Fact]
        public void WideBottomPanelPushesNeighbourUpward()
        {
            PanelLayout layout = Arranged(2, id => id == PanelId.Time ? 1 : 0);
            float[] heights = Enumerable.Repeat(20f, PanelCount).ToArray();
            float[] placed = new float[PanelCount];
            layout.SetWide(PanelId.Camera);
            Move(layout, PanelId.Camera, 0, 0, true);
            Move(layout, PanelId.Time, 1, 0, true);
            layout.Place(null, heights, 6f, 0f, 2000f, null, placed);
            Assert.Equal(1980f, placed[(int)PanelId.Camera]);
            Assert.Equal(1954f, placed[(int)PanelId.Time]);
        }

        private static void Move(PanelLayout layout, PanelId id, int column, int slot, bool atBottom)
        {
            layout.Lift(id);
            layout.Dock(id, column, slot, null, atBottom);
        }

        private static PanelLayout Arranged(int columnCapacity, Func<PanelId, int> columnOf)
        {
            var layout = new PanelLayout(columnCapacity);
            int[] columns = new int[PanelCount];
            float[] rows = new float[PanelCount];
            for (int i = 0; i < PanelCount; i++)
            {
                columns[i] = columnOf((PanelId)i);
                rows[i] = i;
            }
            layout.Arrange(columns, rows);
            return layout;
        }
    }
}
