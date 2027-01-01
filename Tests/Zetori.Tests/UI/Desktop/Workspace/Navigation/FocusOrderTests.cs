// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Desktop.Workspace.Navigation;

namespace Zetori.Tests.UI.Desktop.Workspace.Navigation
{
    public sealed class FocusOrderTests
    {
        [Theory]
        [InlineData(-1, 0, 1, -1)]
        [InlineData(-1, 3, -1, 2)]
        [InlineData(2, 3, 1, 0)]
        [InlineData(0, 3, -1, 2)]
        [InlineData(1, 3, 0, 1)]
        public void FocusWrapsAroundTheWindow(int current, int count, int direction, int expected) =>
            Assert.Equal(expected, FocusOrder.Step(current, count, direction));

        [Theory]
        [InlineData(40, 10, 20, 10)]
        [InlineData(20, 80, 100, 60)]
        [InlineData(40, 40, 80, 40)]
        public void ScrollingMovesOnlyAsFarAsTheFocusedControlNeeds(float offset, float top, float bottom, float expected) =>
            Assert.Equal(expected, FocusOrder.ScrollTo(offset, 40, top, bottom));
    }
}
