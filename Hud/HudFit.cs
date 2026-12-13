// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Hud
{
    internal static class HudFit
    {
        internal static float Scale(float wanted, float contentHeight, float screenHeight, float distanceFromEdge, float margin, float smallest)
        {
            if (contentHeight <= 0f) return wanted;
            float room = screenHeight - Math.Max(distanceFromEdge, 0f) - margin;
            return Math.Min(wanted, Math.Max(room / contentHeight, smallest));
        }
    }
}
