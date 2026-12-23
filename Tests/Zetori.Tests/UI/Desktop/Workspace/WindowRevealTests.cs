// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Desktop.Workspace;

namespace Zetori.Tests.UI.Desktop.Workspace
{
    public sealed class WindowRevealTests
    {
        [Fact]
        public void RevealTravelsAcrossTheScreenAndReversesAtTheSamePosition()
        {
            float progress = WindowReveal.Advance(0, true, 0.17f, false);
            Assert.Equal(0.5f, WindowReveal.Of(progress, 0, 0), 4);
            Assert.Equal(0, WindowReveal.Of(progress, 1, 1));
            Assert.Equal(WindowReveal.Of(progress, 0, 1), WindowReveal.Of(progress, 1, 0));
            Assert.Equal(0, WindowReveal.Advance(progress, false, 0.1f, false), 4);
            Assert.Equal(1, WindowReveal.Advance(0, true, 0.56f, false), 4);
            Assert.Equal(1, WindowReveal.Of(1, 1, 1));
        }

        [Fact]
        public void ReducedMotionJumpsToTheEnd()
        {
            Assert.Equal(0, WindowReveal.Advance(0.8f, false, 0, true));
            Assert.Equal(1, WindowReveal.Advance(0.3f, true, 0, true));
        }
    }
}
