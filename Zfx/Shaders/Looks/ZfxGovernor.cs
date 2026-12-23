// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Shaders.Looks
{
    internal sealed class ZfxGovernor
    {
        private const float Smoothing = 0.05f;
        private const float SlowRatio = 1.12f;
        private const float FastRatio = 1.03f;
        private const float SlowSeconds = 1.5f;
        private const float FastSeconds = 12f;
        private const float LongestFrame = 0.1f;
        private const float LongestWait = 120f;

        private float average;
        private float slowFor;
        private float fastFor;
        private float patience = FastSeconds;
        private int reduction;

        internal ZfxQuality Limit(ZfxQuality wanted) => (ZfxQuality)Math.Max((int)ZfxQuality.Performance, (int)wanted - reduction);

        internal void Reset()
        {
            average = 0f;
            slowFor = 0f;
            fastFor = 0f;
            reduction = 0;
            patience = FastSeconds;
        }

        internal void Observe(float frameSeconds, float targetSeconds, ZfxQuality wanted)
        {
            if (frameSeconds <= 0f || frameSeconds > LongestFrame || targetSeconds <= 0f) return;
            average = average <= 0f ? frameSeconds : average + (frameSeconds - average) * Smoothing;
            slowFor = average > targetSeconds * SlowRatio ? slowFor + frameSeconds : 0f;
            fastFor = average < targetSeconds * FastRatio ? fastFor + frameSeconds : 0f;
            if (slowFor >= SlowSeconds && reduction < (int)wanted)
            {
                if (fastFor <= 0f && reduction > 0) patience = Math.Min(LongestWait, patience * 2f);
                Step(1);
            }
            else if (fastFor >= patience && reduction > 0) Step(-1);
        }

        private void Step(int change)
        {
            reduction += change;
            slowFor = 0f;
            fastFor = 0f;
        }
    }
}
