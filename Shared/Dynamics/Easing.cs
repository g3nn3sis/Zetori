// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Shared.Dynamics
{
    internal static class Easing
    {
        internal const float DefaultOvershoot = 1.70158f;

        internal static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;

        internal static float Lerp(float from, float to, float amount) => from + (to - from) * amount;

        internal static float SmoothStep(float progress)
        {
            float t = Clamp01(progress);
            return t * t * (3f - 2f * t);
        }

        internal static float InCubic(float progress)
        {
            float t = Clamp01(progress);
            return t * t * t;
        }

        internal static float OutCubic(float progress)
        {
            float inverse = 1f - Clamp01(progress);
            return 1f - inverse * inverse * inverse;
        }

        internal static float OutBack(float progress, float overshoot = DefaultOvershoot)
        {
            float shifted = Clamp01(progress) - 1f;
            return 1f + (overshoot + 1f) * shifted * shifted * shifted + overshoot * shifted * shifted;
        }

        internal static float MoveTowards(float value, float target, float maximumStep) =>
            value < target ? Math.Min(target, value + maximumStep) : Math.Max(target, value - maximumStep);

        internal static float Blend(float rate, float deltaTime) => 1f - (float)Math.Exp(-rate * deltaTime);

        internal static float Approach(float value, float target, float rate, float deltaTime) =>
            value + (target - value) * Blend(rate, deltaTime);
    }
}
