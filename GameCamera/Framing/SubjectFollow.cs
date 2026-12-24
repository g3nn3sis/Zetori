// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Dynamics;

namespace Zetori.GameCamera.Framing
{
    internal sealed class SubjectFollow
    {
        private bool primed;

        internal float X { get; private set; }
        internal float Y { get; private set; }

        internal void Reset()
        {
            primed = false;
            X = 0f;
            Y = 0f;
        }

        internal void Step(float targetX, float targetY, float dampingSeconds, float deltaTime)
        {
            float share = primed && dampingSeconds > 0f ? Easing.Blend(1f / dampingSeconds, Math.Max(0f, deltaTime)) : 1f;
            X = Easing.Lerp(X, targetX, share);
            Y = Easing.Lerp(Y, targetY, share);
            primed = true;
        }
    }
}
