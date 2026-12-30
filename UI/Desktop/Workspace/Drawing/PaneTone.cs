// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace.Drawing
{
    internal static class PaneTone
    {
        private const float DarkestSurface = 0.84f, BrightestSurface = 0.25f;
        private const float LeastRoom = 0.12f, FadedKnee = 0.5f, FadedShare = 0.7f;

        internal static float Room(float surface, float opacity, bool bright)
        {
            float solid = Math.Max(0, Math.Min(1, opacity)), open = 1 - solid;
            float own = bright ? 1 - surface : surface, most = bright ? 1 - DarkestSurface : BrightestSurface;
            return open <= 0 ? 1 : Math.Max(LeastRoom, Math.Min(1, (most - solid * own) / open));
        }

        internal static float Tamed(float light, float room) => room * (1 - (float)Math.Exp(-light / room));

        internal static float Readable(float opacity) => opacity <= 0 ? 0 : opacity >= 1 ? 1
            : opacity < FadedKnee ? opacity * FadedShare / FadedKnee
            : FadedShare + (opacity - FadedKnee) * (1 - FadedShare) / (1 - FadedKnee);
    }
}
