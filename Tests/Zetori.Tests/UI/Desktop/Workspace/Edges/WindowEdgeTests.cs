// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Desktop.Workspace.Edges;

namespace Zetori.Tests.UI.Desktop.Workspace.Edges
{
    public sealed class WindowEdgeTests
    {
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
