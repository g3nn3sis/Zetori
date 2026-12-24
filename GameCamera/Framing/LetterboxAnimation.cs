// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.GameCamera.Transitions;
using Zetori.Shared.Dynamics;

namespace Zetori.GameCamera.Framing
{
    internal sealed class LetterboxAnimation
    {
        private float linear;

        internal bool Hidden => linear <= 0f;

        internal float Openness(TransitionStyle easing) =>
            linear <= 0f ? 0f : linear >= 1f ? 1f : TransitionCurve.Progress(easing == TransitionStyle.Fade ? TransitionStyle.Linear : easing, linear);

        internal void Step(bool open, float seconds, float deltaTime)
        {
            float target = open ? 1f : 0f;
            linear = seconds <= 0f ? target : Easing.MoveTowards(linear, target, Math.Max(0f, deltaTime) / seconds);
        }

        internal void Snap(bool open) => linear = open ? 1f : 0f;
    }
}
