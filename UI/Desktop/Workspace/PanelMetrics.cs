// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Dynamics;

namespace Zetori.UI.Desktop.Workspace
{
    internal static class PanelMetrics
    {
        internal const float DefaultWidth = 160;
        internal const float NarrowestPanel = 120;
        internal const float WidestPanel = 2048;
        internal const float HandleWidth = 8;
        internal const int ScrollBar = 3;
        internal const int ScrollBarGap = 1;

        internal static float Header(int fontSize) => fontSize + 13;

        internal static int Font(int fontSize, bool compact) => compact ? fontSize - 1 : fontSize;

        internal static float Label(int fontSize, bool compact) =>
            Math.Max(compact ? 14 : 16, Font(fontSize, compact) + 4);

        internal static float Track(bool compact) => compact ? 12 : 14;

        internal static float ValueWidth(float width, float measured) =>
            Math.Max(0, Math.Min(measured, width * 0.6f - 6));

        internal static float HandlePosition(float width, float fraction) =>
            Math.Min(width, HandleWidth) / 2 + Math.Max(0, width - HandleWidth) * Easing.Clamp01(fraction);

        internal static float Line(int fontSize, bool compact) =>
            Math.Max(compact ? 17 : 20, fontSize + (compact ? 6 : 9));

        internal static float GlossRoom(bool compact) => compact ? 3 : 5;

        internal static float Gap(int spacing, bool compact) =>
            compact ? Math.Max(0, spacing - 1) : spacing;
    }
}
