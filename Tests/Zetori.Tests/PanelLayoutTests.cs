// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI;

namespace Zetori.Tests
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
