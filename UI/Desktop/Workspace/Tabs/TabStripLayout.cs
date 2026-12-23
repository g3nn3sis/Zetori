// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace.Tabs
{
    internal readonly struct TabStripLayout
    {
        internal readonly int First, Count;
        internal readonly bool Overflow;
        internal readonly float Width;

        internal TabStripLayout(int first, int count, bool overflow, float width) =>
            (First, Count, Overflow, Width) = (first, count, overflow, width);
    }
}
