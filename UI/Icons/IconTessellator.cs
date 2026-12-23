// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Icons
{
    internal sealed class IconTessellator
    {
        private readonly List<Point> vertices = new();

        private int VertexCount => vertices.Count;

        private int[] Triangles = Array.Empty<int>();

        internal static IconGeometry Tessellate(IconGraphic icon)
        {
            var mesh = new IconTessellator();
            foreach (var shape in icon.Layers) mesh.Append(shape);
            mesh.Triangles = new int[mesh.VertexCount / 4 * 6];
            for (int i = 0, v = 0; i < mesh.Triangles.Length; v += 4)
            {
                mesh.Triangles[i++] = v;
                mesh.Triangles[i++] = v + 1;
                mesh.Triangles[i++] = v + 2;
                mesh.Triangles[i++] = v;
                mesh.Triangles[i++] = v + 2;
                mesh.Triangles[i++] = v + 3;
            }
            return new IconGeometry(mesh.vertices, mesh.Triangles);
        }

        private static SortedSet<double> SplitRows(IconShape shape)
        {
            var cuts = new SortedSet<double> { 0, 1 };
            var edges = shape.Edges.OrderBy(e => e.Top.Y).ToArray();
            int budget = 3000000;
            for (int i = 0; i < edges.Length; i++)
            {
                Edge edge = edges[i];
                double top = Math.Max(0, edge.Top.Y), bottom = Math.Min(1, edge.Bottom.Y);
                if (top >= bottom) continue;
                cuts.Add(top);
                cuts.Add(bottom);
                AddCrossing(top, bottom, edge.At(top), edge.At(bottom));
                AddCrossing(top, bottom, edge.At(top) - 1, edge.At(bottom) - 1);
                for (int j = i + 1; j < edges.Length && edges[j].Top.Y < bottom; j++)
                {
                    if (--budget == 0) throw new FormatException("SVG has too many overlapping edges.");
                    Edge other = edges[j];
                    double a = Math.Max(top, other.Top.Y), b = Math.Min(bottom, other.Bottom.Y);
                    if (a < b) AddCrossing(a, b, edge.At(a) - other.At(a), edge.At(b) - other.At(b));
                }
            }
            return cuts;

            void AddCrossing(double a, double b, double first, double last)
            {
                if (first * last >= 0) return;
                cuts.Add(a + (b - a) * (first / (first - last)));
                if (cuts.Count > 32000) throw new FormatException("SVG has too many intersections.");
            }
        }

        private void Append(IconShape shape)
        {
            double top = 0;
            foreach (double bottom in SplitRows(shape))
            {
                if (bottom - top > 1e-10)
                {
                    shape.Scan((top + bottom) / 2, (left, right) =>
                    {
                        double x0 = Clip(left.At(top)), x1 = Clip(right.At(top));
                        double x2 = Clip(right.At(bottom)), x3 = Clip(left.At(bottom));
                        if (x1 <= x0 && x2 <= x3) return;
                        if (VertexCount >= 262144) throw new FormatException("SVG mesh is too complex.");
                        vertices.Add(new Point(Math.Min(x0, x1), top));
                        vertices.Add(new Point(x1, top));
                        vertices.Add(new Point(x2, bottom));
                        vertices.Add(new Point(Math.Min(x3, x2), bottom));
                    });
                }
                top = bottom;
            }
        }

        private static double Clip(double x) => Math.Max(0, Math.Min(1, x));
    }
}
