// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Desktop.Workspace;

namespace Zetori.Tests.UI.Desktop.Workspace
{
    public sealed class WindowPressTests
    {
        [Fact]
        public void ClickWithoutMovementIsClicked()
        {
            WindowPress press = Begun(true);
            Assert.Equal(WindowPressOutcome.Clicked, press.End(true));
            Assert.False(press.IsPressed);
        }

        [Fact]
        public void SmallMovementIsStillClickedAndKeepsSnapBackAmount()
        {
            WindowPress press = Begun(true);
            press.Move(1f, 1f);
            press.Move(1f, -0.5f);
            Assert.Equal(WindowPressOutcome.Clicked, press.End(true));
            Assert.Equal(2f, press.DraggedX);
            Assert.Equal(0.5f, press.DraggedY);
        }

        [Fact]
        public void MovementReachingThresholdIsDragged()
        {
            WindowPress press = Begun(true);
            press.Move(3f, 4f);
            Assert.Equal(WindowPressOutcome.Dragged, press.End(true));
        }

        [Fact]
        public void MovementExactlyAtThresholdIsDragged()
        {
            WindowPress press = Begun(true);
            press.Move(WindowPress.DragThreshold, 0f);
            Assert.Equal(WindowPressOutcome.Dragged, press.End(true));
        }

        [Fact]
        public void MoveIsIgnoredWhenNotPressed()
        {
            WindowPress press = new WindowPress();
            press.Move(10f, 10f);
            Assert.Equal(0f, press.DraggedX);
            Assert.Equal(0f, press.DraggedY);
        }

        [Fact]
        public void BeginResetsPreviousDrag()
        {
            WindowPress press = Begun(true);
            press.Move(10f, 10f);
            press.End(true);
            press.Begin(true);
            Assert.Equal(0f, press.DraggedX);
            Assert.Equal(0f, press.DraggedY);
            Assert.Equal(WindowPressOutcome.Clicked, press.End(true));
        }

        [Fact]
        public void FollowWhileHeldIsNoneAndResetsReleaseTimer()
        {
            WindowPress press = Begun(true);
            Assert.Equal(WindowPressOutcome.None, press.Follow(0.4f, true, false));
            Assert.Equal(WindowPressOutcome.None, press.Follow(0.1f, true, true));
            Assert.Equal(WindowPressOutcome.None, press.Follow(0.4f, true, false));
            Assert.True(press.IsPressed);
        }

        [Fact]
        public void FollowAfterTimeoutWithSmallDragIsCancelled()
        {
            WindowPress press = Begun(true);
            press.Move(1f, 0f);
            Assert.Equal(WindowPressOutcome.None, press.Follow(0.3f, true, false));
            Assert.Equal(WindowPressOutcome.Cancelled, press.Follow(0.2f, true, false));
            Assert.False(press.IsPressed);
            Assert.Equal(1f, press.DraggedX);
        }

        [Fact]
        public void FollowAfterTimeoutWithLargeDragIsDragged()
        {
            WindowPress press = Begun(true);
            press.Move(10f, 0f);
            Assert.Equal(WindowPressOutcome.Dragged, press.Follow(WindowPress.StaleTimeout, true, false));
            Assert.False(press.IsPressed);
        }

        [Fact]
        public void FollowWithoutMouseKeepsPressAlive()
        {
            WindowPress press = Begun(false);
            Assert.Equal(WindowPressOutcome.None, press.Follow(5f, false, false));
            Assert.True(press.IsPressed);
        }

        [Fact]
        public void FollowWhenNotPressedIsNone()
        {
            WindowPress press = new WindowPress();
            Assert.Equal(WindowPressOutcome.None, press.Follow(5f, true, false));
        }

        [Fact]
        public void InputReleaseNeedsInputToSeeThePress()
        {
            WindowPress press = Begun(false);
            Assert.False(press.ReleasedByInput(true, false));
            press.Follow(0.01f, true, true);
            Assert.True(press.ReleasedByInput(true, false));
            Assert.False(press.ReleasedByInput(true, true));
        }

        [Fact]
        public void InputReleaseIsFalseWithoutMouse()
        {
            WindowPress press = Begun(true);
            Assert.False(press.ReleasedByInput(false, false));
        }

        [Fact]
        public void EndReturnsToNotPressed()
        {
            WindowPress press = Begun(true);
            Assert.True(press.IsPressed);
            press.End(false);
            Assert.False(press.IsPressed);
        }

        [Fact]
        public void EndWithoutToggleAndSmallDragIsCancelled()
        {
            WindowPress press = Begun(true);
            Assert.Equal(WindowPressOutcome.Cancelled, press.End(false));
        }

        private static WindowPress Begun(bool inputHeld)
        {
            WindowPress press = new WindowPress();
            press.Begin(inputHeld);
            return press;
        }
    }
}
