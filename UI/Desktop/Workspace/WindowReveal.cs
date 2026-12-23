// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Dynamics;

namespace Zetori.UI.Desktop.Workspace
{
    internal static class WindowReveal
    {
        internal const float Seconds = 0.34f;
        internal const float StaggerSeconds = 0.22f;
        private const float HideSpeed = 1.7f;

        internal static float Advance(float progress, bool visible, float elapsed, bool reducedMotion)
        {
            float target = visible ? 1 : 0;
            if (reducedMotion) return target;
            float step = elapsed * (visible ? 1 : HideSpeed) / (Seconds + StaggerSeconds);
            return Easing.MoveTowards(progress, target, step);
        }

        internal static float Of(float progress, float x, float y)
        {
            if (progress <= 0 || progress >= 1) return Easing.Clamp01(progress);
            float delay = StaggerSeconds * Easing.Clamp01((x + y) * 0.5f);
            float elapsed = progress * (Seconds + StaggerSeconds);
            return Easing.Clamp01((elapsed - delay) / Seconds);
        }
    }
}
