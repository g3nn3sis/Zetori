// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed class WindowPress
    {
        internal const float DragThreshold = 4, StaleTimeout = .5f;
        private bool hardware;
        private float missing, thresholdSquared;

        internal float DraggedX { get; private set; }

        internal float DraggedY { get; private set; }

        internal bool IsPressed { get; private set; }

        internal bool CrossedThreshold { get; private set; }

        internal void Begin(bool held, float threshold = DragThreshold)
        {
            thresholdSquared = threshold * threshold;
            CrossedThreshold = false;
            hardware = held;
            DraggedX = DraggedY = missing = 0;
            IsPressed = true;
        }

        internal void Move(float x, float y)
        {
            if (IsPressed)
            {
                DraggedX += x;
                DraggedY += y;
                CrossedThreshold |= BeyondThreshold();
            }
        }

        private bool BeyondThreshold()
        {
            float squared = DraggedY * DraggedY + DraggedX * DraggedX;
            return squared > 0 && squared >= thresholdSquared;
        }

        internal bool ReleasedByInput(bool available, bool held) => IsPressed && available && hardware && !held;

        internal WindowPressOutcome Follow(float dt, bool available, bool held)
        {
            if (!IsPressed) return default;
            hardware |= available && held;
            missing = available && !held ? missing + dt : 0;
            return missing < StaleTimeout ? default : End(false);
        }

        internal WindowPressOutcome End(bool click)
        {
            IsPressed = false;
            return BeyondThreshold() ? WindowPressOutcome.Dragged :
                click ? WindowPressOutcome.Clicked : WindowPressOutcome.Cancelled;
        }
    }
}
