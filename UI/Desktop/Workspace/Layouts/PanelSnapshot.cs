// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace.Layouts
{
    internal struct PanelSnapshot
    {
        internal bool Closed, Pinned;
        internal (float X, float Y)? Free;
        internal float Width;
        internal float? Height;
        internal string Host, Selected;
        internal int Order;

        internal readonly bool Same(in PanelSnapshot other) => Closed == other.Closed && Pinned == other.Pinned && Free == other.Free &&
            Width == other.Width && Height == other.Height && Host == other.Host && Selected == other.Selected && Order == other.Order;
    }
}
