// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Icons
{
    internal sealed class IconTessellator
    {
        private const double SmallestRow = 1e-10;
        private const double Touching = 1e-7;
        private const int MostVertices = 262144;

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

        private void Append(IconShape shape)
        {
            Edge[] edges = shape.Edges.OrderBy(edge => edge.Top.Y).ToArray();
            List<double> rows = SplitRows(edges);
            var active = new List<int>();
            var hits = new List<(double X, int Edge)>();
            var open = new List<Span>();
            var found = new List<Span>();
            int next = 0;
            for (int row = 1; row < rows.Count; row++)
            {
                double top = rows[row - 1], bottom = rows[row], middle = (top + bottom) / 2;
                if (bottom - top <= SmallestRow) continue;
                while (next < edges.Length && edges[next].Top.Y <= middle) active.Add(next++);
                active.RemoveAll(index => edges[index].Bottom.Y <= middle);
                hits.Clear();
                foreach (int index in active) hits.Add((edges[index].At(middle), index));
                hits.Sort();
                found.Clear();
                FindSpans(edges, shape.EvenOdd, hits, top, found);
                Continue(edges, open, found, top);
                (open, found) = (found, open);
            }
            foreach (Span span in open) Emit(edges, span, 1);
        }

        private static void FindSpans(Edge[] edges, bool evenOdd, List<(double X, int Edge)> hits, double top, List<Span> found)
        {
            int winding = 0, left = 0;
            double reached = double.NegativeInfinity;
            foreach (var hit in hits)
            {
                if (winding == 0)
                {
                    left = hit.Edge;
                    if (hit.X - reached < Touching)
                    {
                        left = found[found.Count - 1].Left;
                        found.RemoveAt(found.Count - 1);
                    }
                }
                winding = evenOdd ? 1 - winding : winding + edges[hit.Edge].Direction;
                if (winding != 0) continue;
                found.Add(new Span(left, hit.Edge, top));
                reached = hit.X;
            }
        }

        private void Continue(Edge[] edges, List<Span> open, List<Span> found, double top)
        {
            foreach (Span span in open)
            {
                int same = Inside(edges, span, top) ? found.FindIndex(other => other.Left == span.Left && other.Right == span.Right) : -1;
                if (same >= 0) found[same] = span;
                else Emit(edges, span, top);
            }
        }

        private static bool Inside(Edge[] edges, Span span, double y)
        {
            double left = edges[span.Left].At(y), right = edges[span.Right].At(y);
            return left > 0 && left < 1 && right > 0 && right < 1;
        }

        private void Emit(Edge[] edges, Span span, double bottom)
        {
            Edge left = edges[span.Left], right = edges[span.Right];
            bottom = Math.Min(bottom, Math.Min(left.Bottom.Y, right.Bottom.Y));
            double x0 = Clip(left.At(span.Top)), x1 = Clip(right.At(span.Top));
            double x2 = Clip(right.At(bottom)), x3 = Clip(left.At(bottom));
            if (bottom <= span.Top || x1 <= x0 && x2 <= x3) return;
            if (VertexCount >= MostVertices) throw new FormatException("SVG mesh is too complex.");
            vertices.Add(new Point(Math.Min(x0, x1), span.Top));
            vertices.Add(new Point(x1, span.Top));
            vertices.Add(new Point(x2, bottom));
            vertices.Add(new Point(Math.Min(x3, x2), bottom));
        }

        private static List<double> SplitRows(Edge[] edges)
        {
            var cuts = new List<double> { 0, 1 };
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
                double nearest = Math.Min(edge.Top.X, edge.Bottom.X), farthest = Math.Max(edge.Top.X, edge.Bottom.X);
                for (int j = i + 1; j < edges.Length && edges[j].Top.Y < bottom; j++)
                {
                    if (--budget == 0) throw new FormatException("SVG has too many overlapping edges.");
                    Edge other = edges[j];
                    if (other.Top.X > farthest && other.Bottom.X > farthest || other.Top.X < nearest && other.Bottom.X < nearest) continue;
                    double a = Math.Max(top, other.Top.Y), b = Math.Min(bottom, other.Bottom.Y);
                    if (a < b) AddCrossing(a, b, edge.At(a) - other.At(a), edge.At(b) - other.At(b));
                }
            }
            cuts.Sort();
            return cuts;

            void AddCrossing(double a, double b, double first, double last)
            {
                if (first * last >= 0) return;
                cuts.Add(a + (b - a) * (first / (first - last)));
                if (cuts.Count > 100000) throw new FormatException("SVG has too many intersections.");
            }
        }

        private static double Clip(double x) => Math.Max(0, Math.Min(1, x));

        private readonly struct Span
        {
            internal readonly int Left, Right;
            internal readonly double Top;

            internal Span(int left, int right, double top) => (Left, Right, Top) = (left, right, top);
        }
    }
}
