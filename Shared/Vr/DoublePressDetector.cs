// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Shared.Vr
{
    internal sealed class DoublePressDetector
    {
        internal const float WindowSeconds = 0.5f;

        private bool wasPressed;
        private bool awaitingSecond;
        private float lastPress = float.NegativeInfinity;

        internal bool Update(bool pressed, float now)
        {
            bool started = pressed && !wasPressed;
            wasPressed = pressed;
            if (!started) return false;
            bool followsPress = now - lastPress <= WindowSeconds;
            lastPress = now;
            bool completed = followsPress && awaitingSecond;
            awaitingSecond = !followsPress;
            return completed;
        }
    }
}
