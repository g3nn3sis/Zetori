// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Loading
{
    internal sealed class LoadingProgress
    {
        private const float MinimumSeconds = 2f;
        private const float MaximumSeconds = 4f;
        private const float ReadyHoldSeconds = 0.5f;
        private const float LongestStep = 0.1f;

        private float elapsed;
        private float readyFor;

        internal bool Finished => elapsed >= MaximumSeconds || (elapsed >= MinimumSeconds && readyFor >= ReadyHoldSeconds);

        internal void Tick(float dt, bool ready)
        {
            float step = Math.Min(Math.Max(dt, 0f), LongestStep);
            elapsed += step;
            readyFor = ready ? readyFor + step : 0f;
        }
    }
}
