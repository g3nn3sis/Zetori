// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Icons
{
    internal sealed class IconGraphic
    {
        internal readonly List<IconShape> Layers = new();

        internal readonly Point Offset;

        internal readonly double Scale;

        internal int EdgeCount;

        private float[]? coverage;

        private int coverageSize;

        internal IconGraphic(double x, double y, double width, double height)
        {
            double side = Math.Max(width, height);
            if (Math.Min(width, height) < 0.00001) throw new FormatException("Invalid SVG viewBox.");
            Scale = 1 / side;
            Offset = new Point((side - width) / 2 - x, (side - height) / 2 - y);
        }

        internal float[] Coverage(int size)
        {
            lock (Layers)
            {
                if (coverage != null && coverageSize == size) return coverage;
                coverageSize = size;
                return coverage = IconRasterizer.Coverage(this, size);
            }
        }

        internal Point Normalize(Point p) => (p + Offset) * Scale;
    }
}
