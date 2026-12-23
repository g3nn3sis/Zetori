// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Desktop.Workspace.Docking;

namespace Zetori.Tests.UI.Desktop.Workspace.Docking
{
    public sealed class WindowEdgeTests
    {
        private static readonly (float, float, float, float)[] Neighbour = { (200, 100, 160, 200) };

        [Theory]
        [InlineData(370, 97, -4, 3)]
        [InlineData(5, 300, 3, 0)]
        [InlineData(400, 400, 0, 0)]
        [InlineData(97, 260, -3, -10)]
        [InlineData(204, 303, -4, 3)]
        [InlineData(698, 548, 2, 2)]
        public void FreeWindowsLineUpWithEdgesAndNeighbours(float x, float y, float right, float down)
        {
            Assert.Equal((right, down), SnapMath.Move((x, y, 100, 50), Neighbour, (800, 600), 10, 6, 8));
        }

        [Fact]
        public void ANeighbourCountsBesideAWindowOnlyWhenTheyOverlap()
        {
            Assert.Equal((0, 0), SnapMath.Move((370, 400, 100, 50), Neighbour, (800, 600), 10, 6, 8));
            Assert.Equal((0, 0), SnapMath.Move((370, 97, 100, 50), Neighbour, (800, 600), 0, 6, 8));
        }

        [Theory]
        [InlineData(190, false, true, 194)]
        [InlineData(355, false, true, 360)]
        [InlineData(789, false, true, 792)]
        [InlineData(797, false, true, 800)]
        [InlineData(368, true, true, 366)]
        [InlineData(205, true, true, 200)]
        [InlineData(3, true, true, 0)]
        [InlineData(500, true, true, 500)]
        [InlineData(97, true, false, 100)]
        [InlineData(304, false, false, 300)]
        [InlineData(589, false, false, 592)]
        public void AResizedEdgeLinesUpToo(float edge, bool leading, bool horizontal, float expected)
        {
            Assert.Equal(expected, SnapMath.Edge(edge, leading, (150, 120, 40, 100), horizontal, Neighbour, (800, 600), 10, 6, 8));
        }

        [Theory]
        [InlineData(197, 50, WindowEdge.Right)]
        [InlineData(192, 98, WindowEdge.Right | WindowEdge.Bottom)]
        [InlineData(198, 92, WindowEdge.Right | WindowEdge.Bottom)]
        [InlineData(2, 3, WindowEdge.Left | WindowEdge.Top)]
        [InlineData(100, 1, WindowEdge.Top)]
        [InlineData(100, 50, WindowEdge.None)]
        [InlineData(192, 92, WindowEdge.None)]
        [InlineData(203, 50, WindowEdge.None)]
        [InlineData(100, -1, WindowEdge.None)]
        public void EdgesAndCornersAreFoundJustInsideTheWindow(float x, float y, object expected)
        {
            Assert.Equal((WindowEdge)expected, EdgeZones.Hit((x, y), (200, 100), 5, 10));
        }
    }
}
