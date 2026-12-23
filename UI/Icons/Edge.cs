// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Icons
{
    internal readonly struct Edge
    {
        internal readonly Point Top;
        internal readonly Point Bottom;

        internal readonly int Direction;

        internal Edge(Point start, Point end)
        {
            Direction = end.Y > start.Y ? 1 : -1;
            Top = Direction > 0 ? start : end;
            Bottom = Direction > 0 ? end : start;
        }

        internal double At(double y) =>
            Top.X + (Bottom.X - Top.X) * ((y - Top.Y) / (Bottom.Y - Top.Y));
    }
}
