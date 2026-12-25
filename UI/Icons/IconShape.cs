// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Icons
{
    internal sealed class IconShape
    {
        internal readonly bool EvenOdd;

        internal readonly List<Edge> Edges = new();

        private readonly IconGraphic graphic;

        internal void Scan(double y, Action<Edge, Edge> emit)
        {
            List<(double x, Edge edge)>? hits = null;
            foreach (Edge edge in Edges)
            {
                if (edge.Top.Y > y || edge.Bottom.Y <= y) continue;
                hits ??= new List<(double, Edge)>();
                hits.Add((edge.At(y), edge));
            }
            if (hits == null) return;
            hits.Sort((a, b) => a.x.CompareTo(b.x));
            int winding = 0;
            Edge left = default;
            foreach (var hit in hits)
            {
                if (winding == 0) left = hit.edge;
                winding = EvenOdd ? 1 - winding : winding + hit.edge.Direction;
                if (winding == 0) emit(left, hit.edge);
            }
        }

        internal IconShape(IconGraphic owner, bool evenOdd)
        {
            graphic = owner;
            EvenOdd = evenOdd;
        }

        internal void Connect(Point a, Point b)
        {
            if (a.Y == b.Y) return;
            if (++graphic.EdgeCount > 24000) throw new FormatException("Too many SVG edges.");
            if (Edges.Count == 0) graphic.Layers.Add(this);
            Edges.Add(new Edge(graphic.Normalize(a), graphic.Normalize(b)));
        }

        internal void Stroke(Point a, Point b, double radius)
        {
            Point delta = b - a;
            if (delta.Length == 0) return;
            Point normal = new Point(-delta.Y, delta.X) * (radius / delta.Length);
            Connect(a - normal, b - normal);
            Connect(b - normal, b + normal);
            Connect(b + normal, a + normal);
            Connect(a + normal, a - normal);
        }

        internal void Wedge(Point corner, Point before, Point after, double radius)
        {
            double turn = before.X * after.Y - before.Y * after.X;
            if (turn == 0) return;
            double reach = turn > 0 ? -radius : radius;
            Point first = corner + new Point(-before.Y, before.X) * reach;
            Point second = corner + new Point(-after.Y, after.X) * reach;
            if (turn < 0) (first, second) = (second, first);
            Connect(corner, first);
            Connect(first, second);
            Connect(second, corner);
        }

        internal void Round(Point center, double radius)
        {
            Point start = center + new Point(radius, 0);
            Point last = start;
            for (int i = 1; i <= 12; i++)
            {
                double angle = i * Math.PI / 6;
                Point next = i == 12 ? start : center + new Point(Math.Cos(angle), Math.Sin(angle)) * radius;
                Connect(last, next);
                last = next;
            }
        }
    }
}
