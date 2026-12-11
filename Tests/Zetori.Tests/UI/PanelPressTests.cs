// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI;

namespace Zetori.Tests.UI
{
    public sealed class PanelPressTests
    {
        [Fact]
        public void ClickWithoutMovementIsClicked()
        {
            PanelPress press = Begun(true);
            Assert.Equal(PanelPressOutcome.Clicked, press.End(true));
            Assert.False(press.IsPressed);
        }

        [Fact]
        public void SmallMovementIsStillClickedAndKeepsSnapBackAmount()
        {
            PanelPress press = Begun(true);
            press.Move(1f, 1f);
            press.Move(1f, -0.5f);
            Assert.Equal(PanelPressOutcome.Clicked, press.End(true));
            Assert.Equal(2f, press.DraggedX);
            Assert.Equal(0.5f, press.DraggedY);
        }

        [Fact]
        public void MovementReachingThresholdIsDragged()
        {
            PanelPress press = Begun(true);
            press.Move(3f, 4f);
            Assert.Equal(PanelPressOutcome.Dragged, press.End(true));
        }

        [Fact]
        public void MovementExactlyAtThresholdIsDragged()
        {
            PanelPress press = Begun(true);
            press.Move(PanelPress.DragThreshold, 0f);
            Assert.Equal(PanelPressOutcome.Dragged, press.End(true));
        }

        [Fact]
        public void IsDraggingAfterMoveAndClearedByEnd()
        {
            PanelPress press = Begun(true);
            Assert.False(press.IsDragging);
            press.Move(1f, 0f);
            Assert.True(press.IsDragging);
            press.End(true);
            Assert.False(press.IsDragging);
        }

        [Fact]
        public void MoveIsIgnoredWhenNotPressed()
        {
            PanelPress press = new PanelPress();
            press.Move(10f, 10f);
            Assert.False(press.IsDragging);
            Assert.Equal(0f, press.DraggedX);
            Assert.Equal(0f, press.DraggedY);
        }

        [Fact]
        public void BeginResetsPreviousDrag()
        {
            PanelPress press = Begun(true);
            press.Move(10f, 10f);
            press.End(true);
            press.Begin(true);
            Assert.Equal(0f, press.DraggedX);
            Assert.Equal(0f, press.DraggedY);
            Assert.Equal(PanelPressOutcome.Clicked, press.End(true));
        }

        [Fact]
        public void FollowWhileHeldIsNoneAndResetsReleaseTimer()
        {
            PanelPress press = Begun(true);
            Assert.Equal(PanelPressOutcome.None, press.Follow(0.4f, true, false));
            Assert.Equal(PanelPressOutcome.None, press.Follow(0.1f, true, true));
            Assert.Equal(PanelPressOutcome.None, press.Follow(0.4f, true, false));
            Assert.True(press.IsPressed);
        }

        [Fact]
        public void FollowAfterTimeoutWithSmallDragIsCancelled()
        {
            PanelPress press = Begun(true);
            press.Move(1f, 0f);
            Assert.Equal(PanelPressOutcome.None, press.Follow(0.3f, true, false));
            Assert.Equal(PanelPressOutcome.Cancelled, press.Follow(0.2f, true, false));
            Assert.False(press.IsPressed);
            Assert.Equal(1f, press.DraggedX);
        }

        [Fact]
        public void FollowAfterTimeoutWithLargeDragIsDragged()
        {
            PanelPress press = Begun(true);
            press.Move(10f, 0f);
            Assert.Equal(PanelPressOutcome.Dragged, press.Follow(PanelPress.StaleTimeout, true, false));
            Assert.False(press.IsPressed);
        }

        [Fact]
        public void FollowWithoutMouseKeepsPressAlive()
        {
            PanelPress press = Begun(false);
            Assert.Equal(PanelPressOutcome.None, press.Follow(5f, false, false));
            Assert.True(press.IsPressed);
        }

        [Fact]
        public void FollowWhenNotPressedIsNone()
        {
            PanelPress press = new PanelPress();
            Assert.Equal(PanelPressOutcome.None, press.Follow(5f, true, false));
        }

        [Fact]
        public void InputReleaseNeedsInputToSeeThePress()
        {
            PanelPress press = Begun(false);
            Assert.False(press.ReleasedByInput(true, false));
            press.Follow(0.01f, true, true);
            Assert.True(press.ReleasedByInput(true, false));
            Assert.False(press.ReleasedByInput(true, true));
        }

        [Fact]
        public void InputReleaseIsFalseWithoutMouse()
        {
            PanelPress press = Begun(true);
            Assert.False(press.ReleasedByInput(false, false));
        }

        [Fact]
        public void EndReturnsToNotPressed()
        {
            PanelPress press = Begun(true);
            Assert.True(press.IsPressed);
            press.End(false);
            Assert.False(press.IsPressed);
        }

        [Fact]
        public void EndWithoutToggleAndSmallDragIsCancelled()
        {
            PanelPress press = Begun(true);
            Assert.Equal(PanelPressOutcome.Cancelled, press.End(false));
        }

        private static PanelPress Begun(bool inputHeld)
        {
            PanelPress press = new PanelPress();
            press.Begin(inputHeld);
            return press;
        }
    }
}
