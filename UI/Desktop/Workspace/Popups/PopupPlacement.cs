// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace.Popups
{
    internal static class PopupPlacement
    {
        private const float Margin = 4;
        private const float Distance = 2;

        internal static (float X, float Y, float Width, float Height) Place((float X, float Y, float Width, float Height) anchor,
            float width, float height, float screenWidth, float screenHeight)
        {
            width = Math.Min(width, Math.Max(1, screenWidth - 2 * Margin));
            float x = Math.Max(Margin, Math.Min(anchor.X, screenWidth - Margin - width));
            float top = anchor.Y + anchor.Height + Distance;
            float below = screenHeight - Margin - top;
            float above = anchor.Y - Distance - Margin;
            if (height <= below || below >= above) return (x, top, width, Math.Max(1, Math.Min(height, below)));
            height = Math.Min(height, above);
            return (x, anchor.Y - Distance - height, width, height);
        }
    }
}
