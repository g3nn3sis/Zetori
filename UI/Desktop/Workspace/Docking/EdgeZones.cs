// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace.Docking
{
    internal static class EdgeZones
    {
        internal static WindowEdge Hit((float X, float Y) point, (float Width, float Height) size, float edge, float corner)
        {
            if (point.X < 0 || point.Y < 0 || point.X > size.Width || point.Y > size.Height) return WindowEdge.None;
            WindowEdge near = Sides(point, size, edge);
            return near == WindowEdge.None ? near : near | Sides(point, size, corner);
        }

        private static WindowEdge Sides((float X, float Y) point, (float Width, float Height) size, float reach) =>
            (point.X < reach ? WindowEdge.Left : point.X > size.Width - reach ? WindowEdge.Right : WindowEdge.None) |
            (point.Y < reach ? WindowEdge.Top : point.Y > size.Height - reach ? WindowEdge.Bottom : WindowEdge.None);
    }
}
