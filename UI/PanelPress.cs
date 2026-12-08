// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;

namespace Zetori.UI
{
    internal sealed class PanelPress
    {
        internal const float DragThreshold = 4f;
        internal const float StaleTimeout = 0.5f;

        private bool pressed;
        private bool inputSawPress;
        private bool dragging;
        private float draggedX;
        private float draggedY;
        private float releasedFor;

        internal bool IsPressed => pressed;
        internal bool IsDragging => dragging;
        internal float DraggedX => draggedX;
        internal float DraggedY => draggedY;

        internal void Begin(bool inputHeld)
        {
            pressed = true;
            draggedX = 0f;
            draggedY = 0f;
            releasedFor = 0f;
            inputSawPress = inputHeld;
        }

        internal void Move(float dx, float dy)
        {
            if (!pressed) return;
            dragging = true;
            draggedX += dx;
            draggedY += dy;
        }

        internal bool ReleasedByInput(bool mousePresent, bool mouseHeld) => inputSawPress && mousePresent && !mouseHeld;

        internal PanelPressOutcome End(bool togglesOnClick)
        {
            pressed = false;
            dragging = false;
            if ((float)Math.Sqrt(draggedX * draggedX + draggedY * draggedY) >= DragThreshold) return PanelPressOutcome.Dragged;
            return togglesOnClick ? PanelPressOutcome.Clicked : PanelPressOutcome.Cancelled;
        }

        internal PanelPressOutcome Follow(float dt, bool mousePresent, bool mouseHeld)
        {
            if (!pressed) return PanelPressOutcome.None;
            if (!mousePresent || mouseHeld)
            {
                inputSawPress |= mousePresent;
                releasedFor = 0f;
                return PanelPressOutcome.None;
            }
            releasedFor += dt;
            return releasedFor >= StaleTimeout ? End(false) : PanelPressOutcome.None;
        }
    }
}
