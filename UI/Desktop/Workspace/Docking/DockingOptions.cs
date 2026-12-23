// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace.Docking
{
    internal sealed class DockingOptions
    {
        internal const float Margin = 8;
        internal const float Gap = 6;

        internal bool Enabled { get; set; } = true;

        internal bool AllowTabDrop { get; set; } = true;

        internal bool AllowRightDocking { get; set; }

        internal bool ResizeColumns { get; set; }

        internal float SnapDistance { get; set; }
    }
}
