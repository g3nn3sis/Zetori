// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Icons
{
    internal sealed class IconPathBuilder
    {
        private const double SmoothTurn = 0.94;

        private readonly IconShape? fill, stroke;

        private readonly double radius;

        private readonly bool roundCaps;

        private Point start;

        private bool hasSegment;

        private Point heading;

        internal Point Current { get; private set; }

        internal IconPathBuilder(IconGraphic graphic, bool solid, bool evenOdd, double width, bool round)
        {
            if (solid) fill = new IconShape(graphic, evenOdd);
            if (width > 0) stroke = new IconShape(graphic, false);
            radius = width / 2;
            roundCaps = round;
        }

        internal void Move(Point to)
        {
            Finish(false);
            Current = start = to;
        }

        internal void Finish(bool close)
        {
            if (!hasSegment) return;
            fill?.Connect(Current, start);
            if (close) stroke?.Stroke(Current, start, radius);
            if (close || roundCaps)
            {
                stroke?.Round(Current, radius);
                stroke?.Round(start, radius);
            }
            Current = start;
            hasSegment = false;
        }

        internal void Line(Point to)
        {
            Point next = Direction(Current, to);
            if (hasSegment) Join(next);
            fill?.Connect(Current, to);
            stroke?.Stroke(Current, to, radius);
            Current = to;
            hasSegment = true;
            heading = next;
        }

        private void Join(Point next)
        {
            if (heading.X * next.X + heading.Y * next.Y > SmoothTurn) stroke?.Wedge(Current, heading, next, radius);
            else stroke?.Round(Current, radius);
        }

        private static Point Direction(Point from, Point to)
        {
            Point delta = to - from;
            double length = delta.Length;
            return length > 0 ? delta * (1 / length) : default;
        }

        internal void Cubic(Point first, Point second, Point target)
        {
            Point from = Current;
            for (int i = 1; i <= 20; i++)
            {
                double t = i / 20d;
                double u = 1 - t;
                Line(from * (u * u * u) + first * (3 * u * u * t)
                    + second * (3 * u * t * t) + target * (t * t * t));
            }
        }

        internal void Arc(double rx, double ry, double degrees, bool large, bool sweep, Point target)
        {
            rx = Math.Abs(rx);
            ry = Math.Abs(ry);
            if (rx < 1e-8 || ry < 1e-8 || (Current - target).Length < 1e-8)
            {
                Line(target);
                return;
            }
            double angle = degrees * Math.PI / 180;
            double c = Math.Cos(angle), s = Math.Sin(angle);
            Point half = (Current - target) * 0.5;
            Point unit = new Point((c * half.X + s * half.Y) / rx, (c * half.Y - s * half.X) / ry);
            double factor = Math.Max(1, unit.Length);
            rx *= factor;
            ry *= factor;
            unit *= 1 / factor;
            Point center = new Point(unit.Y, -unit.X) *
                ((large == sweep ? -1 : 1) * Math.Sqrt(Math.Max(0, 1 / (unit.Length * unit.Length) - 1)));
            double begin = Math.Atan2(unit.Y - center.Y, unit.X - center.X);
            double turn = Math.Atan2(-unit.Y - center.Y, -unit.X - center.X) - begin;
            if (sweep && turn < 0) turn += 2 * Math.PI;
            if (!sweep && turn > 0) turn -= 2 * Math.PI;
            Point mid = (Current + target) * 0.5;
            int steps = (int)Math.Ceiling(Math.Abs(turn) * 10);
            for (int i = 1; i < steps; i++)
            {
                double a = begin + turn * i / steps;
                double x = (center.X + Math.Cos(a)) * rx;
                double y = (center.Y + Math.Sin(a)) * ry;
                Line(mid + new Point(c * x - s * y, s * x + c * y));
            }
            Line(target);
        }
    }
}
