// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Shared.Dynamics
{
    internal sealed class PopTransition
    {
        private const float OpenSeconds = 0.25f;
        private const float CloseSeconds = 0.15f;

        internal bool Open { get; private set; }
        internal float Openness { get; private set; }
        internal float Scale => Easing.OutBack(Openness);
        internal bool Closed => Openness <= 0f;
        internal bool Opened => Openness >= 1f;

        internal void Step(bool open, float deltaTime)
        {
            Open = open;
            float change = open ? deltaTime / OpenSeconds : -deltaTime / CloseSeconds;
            Openness = Easing.Clamp01(Openness + change);
        }

        internal void Reset()
        {
            Open = false;
            Openness = 0f;
        }
    }
}
