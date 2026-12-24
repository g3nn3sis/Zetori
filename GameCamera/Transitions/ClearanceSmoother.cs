// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Dynamics;

namespace Zetori.GameCamera.Transitions
{
    internal sealed class ClearanceSmoother
    {
        private const float SettleDistance = 0.001f;

        private float distance;
        private bool held;

        internal void Reset() => held = false;

        internal float Step(float desired, float? obstruction, float margin, float releaseSeconds, float deltaTime)
        {
            float allowed = obstruction is { } hit ? Math.Max(0f, Math.Min(desired, hit - margin)) : desired;
            if (held && allowed > distance) distance += (allowed - distance) * Release(releaseSeconds, deltaTime);
            else distance = allowed;
            if (allowed < desired) held = true;
            else if (distance >= desired - SettleDistance)
            {
                held = false;
                distance = desired;
            }
            return distance;
        }

        private static float Release(float seconds, float deltaTime) =>
            seconds <= 0f ? 1f : Easing.Blend(1f / seconds, Math.Max(0f, deltaTime));
    }
}
