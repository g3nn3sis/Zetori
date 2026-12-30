// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Shared.Dynamics
{
    internal static class Easing
    {
        public const float DefaultOvershoot = 1.70158f;

        public static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;

        public static float Lerp(float from, float to, float amount) => from + (to - from) * amount;

        public static float SmoothStep(float progress)
        {
            float t = Clamp01(progress);
            return t * t * (3f - 2f * t);
        }

        public static float InCubic(float progress)
        {
            float t = Clamp01(progress);
            return t * t * t;
        }

        public static float OutCubic(float progress)
        {
            float inverse = 1f - Clamp01(progress);
            return 1f - inverse * inverse * inverse;
        }

        public static float InOutCubic(float progress)
        {
            float t = Clamp01(progress), rest = 1f - t;
            return t < 0.5f ? 4f * t * t * t : 1f - 4f * rest * rest * rest;
        }

        public static float OutBack(float progress, float overshoot = DefaultOvershoot)
        {
            float shifted = Clamp01(progress) - 1f;
            return 1f + (overshoot + 1f) * shifted * shifted * shifted + overshoot * shifted * shifted;
        }

        public static float MoveTowards(float value, float target, float maximumStep) =>
            value < target ? Math.Min(target, value + maximumStep) : Math.Max(target, value - maximumStep);

        public static float Blend(float rate, float deltaTime) => 1f - (float)Math.Exp(-rate * deltaTime);

        public static float Approach(float value, float target, float rate, float deltaTime) =>
            value + (target - value) * Blend(rate, deltaTime);
    }
}
