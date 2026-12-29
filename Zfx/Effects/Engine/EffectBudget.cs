// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Effects.Engine
{
    internal sealed class EffectBudget
    {
        private const float FullDistance = 7f;
        private const float LeastNear = 0.25f;
        private const float LeastDetail = 0.35f;
        private const float Smoothing = 0.04f;
        private const float SlowRatio = 1.12f;
        private const float FastRatio = 1.04f;
        private const float LowerRate = 0.25f;
        private const float RaiseRate = 0.05f;
        private const float LongestFrame = 0.1f;

        private float average;

        internal float Detail { get; private set; } = 1f;

        internal static float Near(float distance, float reach)
        {
            if (distance >= reach) return 0f;
            if (distance <= FullDistance || reach <= FullDistance) return 1f;
            float share = (distance - FullDistance) / (reach - FullDistance);
            return 1f + (LeastNear - 1f) * share;
        }

        internal void Observe(float frameSeconds, float targetSeconds)
        {
            if (frameSeconds <= 0f || targetSeconds <= 0f || frameSeconds > LongestFrame) return;
            average = average <= 0f ? frameSeconds : average + (frameSeconds - average) * Smoothing;
            if (average > targetSeconds * SlowRatio) Detail = Math.Max(LeastDetail, Detail - LowerRate * frameSeconds);
            else if (average < targetSeconds * FastRatio) Detail = Math.Min(1f, Detail + RaiseRate * frameSeconds);
        }

        internal void Reset()
        {
            average = 0f;
            Detail = 1f;
        }
    }
}
