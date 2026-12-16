// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.InGame.Watch;

namespace Zetori.Tests.UI.InGame.Watch
{
    public sealed class WatchTouchTests
    {
        [Fact]
        public void FingerMustApproachFromFrontAndLeaveBetweenTaps()
        {
            var touch = new WatchTouch();
            touch.Reset(0f);
            for (int index = 0; index < 6; index++)
            {
                float x = WatchTouch.X(index);
                float y = WatchTouch.Y(index);
                float t = index + 1f;
                Assert.Equal(WatchTouch.None, touch.Press(x, y, 0f, t));
                Assert.Equal(WatchTouch.None, touch.Press(x, y, -0.05f, t));
                Assert.Equal(index, touch.Press(x, y, 0f, t));
                Assert.Equal(WatchTouch.None, touch.Press(x, y, 0f, t + 0.5f));
            }
        }

        [Fact]
        public void RaisingWristAndTappingGapDoNotActivateButton()
        {
            var touch = new WatchTouch();
            touch.Reset(2f);
            Assert.Equal(-1, touch.Press(0f, -0.01f, -0.1f, 2.1f));
            Assert.Equal(-1, touch.Press(0f, -0.01f, 0f, 2.3f));
            Assert.Equal(-1, touch.Press(0f, -0.01f, -0.06f, 2.4f));
            Assert.Equal(-1, touch.Press(0.022f, -0.01f, 0f, 2.5f));
            Assert.Equal(-1, touch.Press(0f, -0.01f, 0f, 2.6f));
        }
    }
}
