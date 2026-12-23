// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Icons
{
    internal sealed class IconGeometry
    {
        private readonly List<Point> points;

        internal IconGeometry(List<Point> points, int[] triangles)
        {
            this.points = points;
            Triangles = triangles;
        }

        internal int VertexCount => points.Count;

        internal int[] Triangles { get; }

        internal Point this[int index] => points[index];

        internal Point MeshPoint(int index)
        {
            var p = points[index];
            return new Point(p.X - .5, .5 - p.Y);
        }
    }
}
