// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace.Navigation
{
    internal static class FocusOrder
    {
        internal static int Step(int current, int count, int direction)
        {
            if (count <= 0) return -1;
            if (current < 0 || current >= count) return direction < 0 ? count - 1 : 0;
            return (current + direction + count) % count;
        }

        internal static float ScrollTo(float offset, float height, float top, float bottom)
        {
            if (top < offset || bottom - top >= height) return Math.Max(0, top);
            return Math.Max(offset, bottom - height);
        }
    }
}
