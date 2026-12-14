// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Loading
{
    internal sealed class LoadingProgress
    {
        private const float MinimumSeconds = 5f;
        private const float MaximumSeconds = 10f;
        private const float LongestStep = 0.1f;
        private const float FastestFillPerSecond = 0.6f;

        private float elapsed;

        internal float Shown { get; private set; }

        internal bool Finished => elapsed >= MaximumSeconds || (elapsed >= MinimumSeconds && Shown >= 1f);

        internal void Tick(float dt, float loaded)
        {
            float step = Math.Min(Math.Max(dt, 0f), LongestStep);
            elapsed += step;
            float target = Math.Min(Math.Min(loaded, 1f), elapsed / MinimumSeconds);
            Shown = Math.Max(Shown, Math.Min(target, Shown + step * FastestFillPerSecond));
        }
    }
}
