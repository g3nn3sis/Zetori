// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Desktop.Controls;

namespace Zetori.Tests.UI.Desktop.Controls
{
    public sealed class DesktopControlsTests
    {
        [Fact]
        public void SortingKeepsTiesStableAndSurvivesReplacement()
        {
            var table = new SortableTable(new[] { "Name", "Time" }, new[,] { { "A", "3" }, { "B", "2" }, { "C", "2" } });
            table.Sort(1, false);
            Assert.Equal(new[] { 1, 2, 0 }, Enumerable.Range(0, 3).Select(table.SourceIndex));
            table.Sort(0, true);
            Assert.Equal(new[] { 2, 1, 0 }, Enumerable.Range(0, 3).Select(table.SourceIndex));
            table.SetRows(new[,] { { "R", "1" }, { "S", "0" } });
            Assert.Equal(1, table.SourceIndex(0));
            Assert.Throws<ArgumentException>(() => table.SetRows(new[,] { { "R" } }));
            Assert.Throws<ArgumentOutOfRangeException>(() => table.Sort(2, false));
        }

        [Fact]
        public void LayoutAcceptsNonContiguousIdentifiers()
        {
            var layout = new PanelLayout<int>(2, 3, id => id / 10 - 1, index => (index + 1) * 10);
            layout.Arrange(new[] { 0, 0, 0 }, new[] { 50f, 10f, 10f });
            Assert.Equal(new[] { 20, 30, 10 }, layout.Stacked(0));
            layout.SetHidden(30, true);
            Assert.Equal(new[] { 20, 10 }, layout.Order(0, null));
            layout.Lift(20);
            layout.Dock(20, 1, 0, null, true);
            Assert.Equal(new[] { 20 }, layout.Order(1, null, true));
        }

        [Fact]
        public void LayoutRejectsAnInconsistentIdentifierMap()
        {
            Assert.Throws<ArgumentException>(() => new PanelLayout<int>(1, 2, id => id, index => 0));
        }
    }
}
