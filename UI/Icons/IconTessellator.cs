// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Icons
{
    internal static class IconTessellator
    {
        private const int RoundSegments = 12;
        private const float Epsilon = 1e-7f;

        private sealed class Builder
        {
            private readonly List<float> vertices = new List<float>();
            private readonly List<int> triangles = new List<int>();

            internal float X(int vertex) => vertices[vertex * 2];

            internal float Y(int vertex) => vertices[vertex * 2 + 1];

            internal int Vertex(float x, float y)
            {
                vertices.Add(x);
                vertices.Add(y);
                return vertices.Count / 2 - 1;
            }

            internal void Triangle(int a, int b, int c)
            {
                float cross = Cross(X(a), Y(a), X(b), Y(b), X(c), Y(c));
                if (Math.Abs(cross) < Epsilon) return;
                triangles.Add(a);
                triangles.Add(cross < 0f ? b : c);
                triangles.Add(cross < 0f ? c : b);
            }

            internal IconGeometry Build() => new IconGeometry(vertices.ToArray(), triangles.ToArray());
        }

        internal static IconGeometry Tessellate(IconGraphic graphic)
        {
            var builder = new Builder();
            float scale = 1f / graphic.Extent;
            foreach (IconShape shape in graphic.Shapes)
            {
                var filled = new List<List<float>>();
                foreach (IconContour contour in shape.Contours)
                {
                    List<float> points = Normalize(contour, graphic, scale);
                    if (shape.Filled) filled.Add(points);
                    if (shape.Stroked) Stroke(builder, points, contour.Closed, shape.StrokeWidth * scale * 0.5f);
                }
                if (filled.Count > 0) FillShape(builder, filled);
            }
            return builder.Build();
        }

        private static List<float> Normalize(IconContour contour, IconGraphic graphic, float scale)
        {
            var points = new List<float>(contour.Points.Length);
            for (int i = 0; i < contour.Count; i++)
            {
                float x = (contour.X(i) - graphic.CenterX) * scale;
                float y = (graphic.CenterY - contour.Y(i)) * scale;
                int last = points.Count - 2;
                if (last >= 0 && Math.Abs(points[last] - x) < Epsilon && Math.Abs(points[last + 1] - y) < Epsilon) continue;
                points.Add(x);
                points.Add(y);
            }
            return points;
        }

        private static void Stroke(Builder builder, List<float> points, bool closed, float halfWidth)
        {
            int count = points.Count / 2;
            int segments = closed && count > 2 ? count : count - 1;
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % count;
                Band(builder, points[i * 2], points[i * 2 + 1], points[next * 2], points[next * 2 + 1], halfWidth);
            }
            for (int i = 0; i < count; i++) Disc(builder, points[i * 2], points[i * 2 + 1], halfWidth);
        }

        private static void Band(Builder builder, float ax, float ay, float bx, float by, float halfWidth)
        {
            float dx = bx - ax;
            float dy = by - ay;
            float length = (float)Math.Sqrt(dx * dx + dy * dy);
            if (length < Epsilon) return;
            float nx = -dy / length * halfWidth;
            float ny = dx / length * halfWidth;
            int a = builder.Vertex(ax + nx, ay + ny);
            int b = builder.Vertex(ax - nx, ay - ny);
            int c = builder.Vertex(bx - nx, by - ny);
            int d = builder.Vertex(bx + nx, by + ny);
            builder.Triangle(a, b, c);
            builder.Triangle(a, c, d);
        }

        private static void Disc(Builder builder, float x, float y, float radius)
        {
            int center = builder.Vertex(x, y);
            int first = center + 1;
            for (int i = 0; i < RoundSegments; i++)
            {
                double angle = 2.0 * Math.PI * i / RoundSegments;
                builder.Vertex(x + radius * (float)Math.Cos(angle), y + radius * (float)Math.Sin(angle));
            }
            for (int i = 0; i < RoundSegments; i++) builder.Triangle(center, first + i, first + (i + 1) % RoundSegments);
        }

        private static void FillShape(Builder builder, List<List<float>> contours)
        {
            var polygons = new List<List<int>>();
            foreach (List<float> points in contours)
            {
                List<int>? polygon = Polygon(builder, points);
                if (polygon != null) polygons.Add(polygon);
            }
            int count = polygons.Count;
            var areas = new float[count];
            var order = new List<int>(count);
            for (int i = 0; i < count; i++)
            {
                areas[i] = SignedArea(builder, polygons[i]);
                order.Add(i);
            }
            order.Sort((a, b) => Math.Abs(areas[b]).CompareTo(Math.Abs(areas[a])));
            var holes = new List<int>?[count];
            var isHole = new bool[count];
            foreach (int index in order)
            {
                int container = SmallestContainer(builder, polygons, areas, order, index);
                if (container < 0 || isHole[container] || (areas[container] > 0f) == (areas[index] > 0f)) continue;
                isHole[index] = true;
                (holes[container] ??= new List<int>()).Add(index);
            }
            for (int i = 0; i < count; i++)
            {
                if (isHole[i]) continue;
                var holePolygons = new List<List<int>>();
                if (holes[i] is List<int> holeIndices)
                    foreach (int hole in holeIndices) holePolygons.Add(polygons[hole]);
                Fill(builder, BridgeHoles(builder, polygons[i], areas[i], holePolygons));
            }
        }

        private static List<int>? Polygon(Builder builder, List<float> points)
        {
            int count = points.Count / 2;
            if (count >= 2 && Math.Abs(points[0] - points[count * 2 - 2]) < Epsilon && Math.Abs(points[1] - points[count * 2 - 1]) < Epsilon) count--;
            if (count < 3) return null;
            var polygon = new List<int>(count);
            for (int i = 0; i < count; i++) polygon.Add(builder.Vertex(points[i * 2], points[i * 2 + 1]));
            return polygon;
        }

        private static int SmallestContainer(Builder builder, List<List<int>> polygons, float[] areas, List<int> order, int index)
        {
            int first = polygons[index][0];
            int container = -1;
            foreach (int other in order)
            {
                if (other == index || Math.Abs(areas[other]) <= Math.Abs(areas[index])) continue;
                if (!Contains(builder, polygons[other], builder.X(first), builder.Y(first))) continue;
                if (container < 0 || Math.Abs(areas[other]) < Math.Abs(areas[container])) container = other;
            }
            return container;
        }

        private static List<int> BridgeHoles(Builder builder, List<int> outer, float outerArea, List<List<int>> holes)
        {
            var merged = new List<int>(outer);
            var ordered = new List<List<int>>(holes);
            foreach (List<int> hole in ordered)
                if ((SignedArea(builder, hole) > 0f) == (outerArea > 0f)) hole.Reverse();
            ordered.Sort((a, b) => builder.X(RightmostVertex(builder, b)).CompareTo(builder.X(RightmostVertex(builder, a))));
            foreach (List<int> hole in ordered)
            {
                int start = hole.IndexOf(RightmostVertex(builder, hole));
                int bridge = VisibleVertex(builder, merged, outer, ordered, hole[start]);
                if (bridge < 0) continue;
                var combined = new List<int>(merged.Count + hole.Count + 2);
                for (int i = 0; i <= bridge; i++) combined.Add(merged[i]);
                for (int i = 0; i < hole.Count; i++) combined.Add(hole[(start + i) % hole.Count]);
                combined.Add(hole[start]);
                for (int i = bridge; i < merged.Count; i++) combined.Add(merged[i]);
                merged = combined;
            }
            return merged;
        }

        private static int RightmostVertex(Builder builder, List<int> polygon)
        {
            int best = polygon[0];
            foreach (int vertex in polygon)
                if (builder.X(vertex) > builder.X(best)) best = vertex;
            return best;
        }

        private static int VisibleVertex(Builder builder, List<int> merged, List<int> outer, List<List<int>> holes, int from)
        {
            float fx = builder.X(from);
            float fy = builder.Y(from);
            int best = -1;
            float nearest = float.MaxValue;
            for (int i = 0; i < merged.Count; i++)
            {
                int candidate = merged[i];
                float dx = builder.X(candidate) - fx;
                float dy = builder.Y(candidate) - fy;
                float distance = dx * dx + dy * dy;
                if (distance >= nearest || !BridgeIsClear(builder, merged, outer, holes, from, candidate)) continue;
                nearest = distance;
                best = i;
            }
            return best;
        }

        private static bool BridgeIsClear(Builder builder, List<int> merged, List<int> outer, List<List<int>> holes, int from, int to)
        {
            float middleX = (builder.X(from) + builder.X(to)) * 0.5f;
            float middleY = (builder.Y(from) + builder.Y(to)) * 0.5f;
            if (!Contains(builder, outer, middleX, middleY)) return false;
            foreach (List<int> hole in holes)
                if (Contains(builder, hole, middleX, middleY)) return false;
            if (Crosses(builder, merged, from, to)) return false;
            foreach (List<int> hole in holes)
                if (Crosses(builder, hole, from, to)) return false;
            return true;
        }

        private static bool Crosses(Builder builder, List<int> polygon, int from, int to)
        {
            for (int i = 0; i < polygon.Count; i++)
            {
                int a = polygon[i];
                int b = polygon[(i + 1) % polygon.Count];
                if (Touches(builder, a, from) || Touches(builder, a, to) || Touches(builder, b, from) || Touches(builder, b, to)) continue;
                float d1 = Cross(builder, from, to, a);
                float d2 = Cross(builder, from, to, b);
                float d3 = Cross(builder, a, b, from);
                float d4 = Cross(builder, a, b, to);
                if (d1 * d2 < 0f && d3 * d4 < 0f) return true;
            }
            return false;
        }

        private static bool Touches(Builder builder, int a, int b) =>
            Math.Abs(builder.X(a) - builder.X(b)) < Epsilon && Math.Abs(builder.Y(a) - builder.Y(b)) < Epsilon;

        private static bool Contains(Builder builder, List<int> polygon, float px, float py)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Count - 1; i < polygon.Count; j = i++)
            {
                float ax = builder.X(polygon[i]);
                float ay = builder.Y(polygon[i]);
                float bx = builder.X(polygon[j]);
                float by = builder.Y(polygon[j]);
                if ((ay > py) != (by > py) && px < (bx - ax) * (py - ay) / (by - ay) + ax) inside = !inside;
            }
            return inside;
        }

        private static void Fill(Builder builder, List<int> remaining)
        {
            if (remaining.Count < 3) return;
            float orientation = SignedArea(builder, remaining) >= 0f ? 1f : -1f;
            while (remaining.Count > 3)
            {
                if (!ClipEar(builder, remaining, orientation)) DropFlattest(builder, remaining);
            }
            builder.Triangle(remaining[0], remaining[1], remaining[2]);
        }

        private static bool ClipEar(Builder builder, List<int> remaining, float orientation)
        {
            int count = remaining.Count;
            for (int i = 0; i < count; i++)
            {
                int previous = remaining[(i + count - 1) % count];
                int current = remaining[i];
                int next = remaining[(i + 1) % count];
                if (orientation * Cross(builder, previous, current, next) <= Epsilon) continue;
                if (ContainsOther(builder, remaining, previous, current, next, orientation)) continue;
                builder.Triangle(previous, current, next);
                remaining.RemoveAt(i);
                return true;
            }
            return false;
        }

        private static void DropFlattest(Builder builder, List<int> remaining)
        {
            int count = remaining.Count;
            int flattest = 0;
            float smallest = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                float bend = Math.Abs(Cross(builder, remaining[(i + count - 1) % count], remaining[i], remaining[(i + 1) % count]));
                if (bend >= smallest) continue;
                smallest = bend;
                flattest = i;
            }
            remaining.RemoveAt(flattest);
        }

        private static bool ContainsOther(Builder builder, List<int> remaining, int a, int b, int c, float orientation)
        {
            foreach (int vertex in remaining)
            {
                if (vertex == a || vertex == b || vertex == c) continue;
                float px = builder.X(vertex);
                float py = builder.Y(vertex);
                if (orientation * Cross(builder.X(a), builder.Y(a), builder.X(b), builder.Y(b), px, py) >= 0f
                    && orientation * Cross(builder.X(b), builder.Y(b), builder.X(c), builder.Y(c), px, py) >= 0f
                    && orientation * Cross(builder.X(c), builder.Y(c), builder.X(a), builder.Y(a), px, py) >= 0f)
                    return true;
            }
            return false;
        }

        private static float SignedArea(Builder builder, List<int> polygon)
        {
            float area = 0f;
            for (int i = 0; i < polygon.Count; i++)
            {
                int a = polygon[i];
                int b = polygon[(i + 1) % polygon.Count];
                area += builder.X(a) * builder.Y(b) - builder.X(b) * builder.Y(a);
            }
            return area * 0.5f;
        }

        private static float Cross(Builder builder, int a, int b, int c) =>
            Cross(builder.X(a), builder.Y(a), builder.X(b), builder.Y(b), builder.X(c), builder.Y(c));

        private static float Cross(float ax, float ay, float bx, float by, float cx, float cy) => (bx - ax) * (cy - ay) - (by - ay) * (cx - ax);
    }
}
