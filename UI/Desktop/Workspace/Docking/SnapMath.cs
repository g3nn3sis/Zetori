// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace.Docking
{
    internal static class SnapMath
    {
        internal static (float X, float Y) Move((float X, float Y, float Width, float Height) moving,
            IReadOnlyList<(float X, float Y, float Width, float Height)> others, (float Width, float Height) screen,
            float distance, float gap, float margin) =>
            (Axis(moving, true, others, screen, distance, gap, margin), Axis(moving, false, others, screen, distance, gap, margin));

        internal static float Edge(float edge, bool leading, (float X, float Y, float Width, float Height) moving, bool horizontal,
            IReadOnlyList<(float X, float Y, float Width, float Height)> others, (float Width, float Height) screen,
            float distance, float gap, float margin)
        {
            float offset = Nearest(edge, leading, moving, horizontal, others, screen, distance, gap, margin);
            return Math.Abs(offset) <= distance ? edge + offset : edge;
        }

        private static float Axis((float X, float Y, float Width, float Height) moving, bool horizontal,
            IReadOnlyList<(float X, float Y, float Width, float Height)> others, (float Width, float Height) screen,
            float distance, float gap, float margin)
        {
            var (start, end) = Span(moving, horizontal);
            float first = Nearest(start, true, moving, horizontal, others, screen, distance, gap, margin);
            float last = Nearest(end, false, moving, horizontal, others, screen, distance, gap, margin);
            float offset = Math.Abs(last) < Math.Abs(first) ? last : first;
            return Math.Abs(offset) <= distance ? offset : 0;
        }

        private static float Nearest(float edge, bool leading, (float X, float Y, float Width, float Height) moving, bool horizontal,
            IReadOnlyList<(float X, float Y, float Width, float Height)> others, (float Width, float Height) screen,
            float distance, float gap, float margin)
        {
            float best = float.PositiveInfinity;
            if (distance <= 0) return best;
            float wall = leading ? 0 : horizontal ? screen.Width : screen.Height;
            Try(wall);
            Try(leading ? margin : wall - margin);
            var across = Span(moving, !horizontal);
            for (int i = 0; i < others.Count; i++)
            {
                var (start, end) = Span(others[i], horizontal);
                Try(leading ? start : end);
                var side = Span(others[i], !horizontal);
                if (across.Start < side.End && side.Start < across.End) Try(leading ? end + gap : start - gap);
            }
            return best;

            void Try(float line)
            {
                if (Math.Abs(line - edge) < Math.Abs(best)) best = line - edge;
            }
        }

        private static (float Start, float End) Span((float X, float Y, float Width, float Height) area, bool horizontal) =>
            horizontal ? (area.X, area.X + area.Width) : (area.Y, area.Y + area.Height);
    }
}
