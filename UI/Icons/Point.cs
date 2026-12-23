// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Icons
{
    internal readonly struct Point
    {
        internal readonly double X, Y;

        internal Point(double x, double y)
        {
            if (!(Math.Abs(x) <= 1e12 && Math.Abs(y) <= 1e12))
                throw new FormatException("Icon coordinate outside supported range.");
            X = x;
            Y = y;
        }

        public static Point operator +(Point a, Point b) => new Point(a.X + b.X, a.Y + b.Y);

        public static Point operator -(Point a, Point b) => new Point(a.X - b.X, a.Y - b.Y);

        public static Point operator *(Point a, double k) => new Point(a.X * k, a.Y * k);

        internal double Length => Math.Sqrt(X * X + Y * Y);
    }
}
