// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace.Tabs
{
    internal static class TabStrip
    {
        internal static TabStripLayout Fit(float width, int count, int selected, float minimum, float more, int first = 0)
        {
            if (count <= 1 || width >= count * minimum) return new TabStripLayout(0, count, false, width / Math.Max(1, count));
            float room = Math.Max(1, width - more);
            int shown = Math.Max(1, Math.Min(count, (int)(room / minimum)));
            first = Math.Min(selected, Math.Max(first, selected - shown + 1));
            first = Math.Max(0, Math.Min(first, count - shown));
            return new TabStripLayout(first, shown, true, room / shown);
        }

        internal static int InsertAt(float x, float width, int count) =>
            Math.Max(0, Math.Min(count, (int)Math.Floor(x / width + 0.5f)));
    }
}
