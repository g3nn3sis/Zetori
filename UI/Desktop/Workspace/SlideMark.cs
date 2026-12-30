// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Dynamics;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed class SlideMark
    {
        internal const float Seconds = 0.3f;
        private const float FadeSeconds = 0.14f;
        private const float LeadShare = 0.72f, TrailDelay = 0.28f;
        private const float Still = 0.01f;
        private (float Left, float Top, float Right, float Bottom) from, to;
        private int key, seen = -2;
        private float age = 1;
        private bool aimed, placed;

        internal (float Left, float Top, float Right, float Bottom) Area { get; private set; }

        internal float Level { get; private set; }

        internal bool Moving => age < 1;

        internal void Step(float elapsed, int frame, bool still)
        {
            if (frame > seen + 1) placed = false;
            seen = frame;
            if (!placed) Level = 0;
            else if (still) (Level, age) = (aimed ? 1 : 0, 1);
            else
            {
                Level = Easing.MoveTowards(Level, aimed ? 1 : 0, elapsed / FadeSeconds);
                age = Math.Min(1, age + elapsed / Seconds);
            }
            if (Level <= 0 && !aimed) placed = false;
            aimed = false;
            Settle();
        }

        internal void Aim(int target, float left, float top, float right, float bottom)
        {
            var next = (left, top, right, bottom);
            aimed = true;
            if (!placed)
            {
                (placed, key, from, to, age, Level) = (true, target, next, next, 1, 1);
                Settle();
                return;
            }
            if (key == target)
            {
                if (Same(next, to)) return;
                from = (from.Left + left - to.Left, from.Top + top - to.Top, from.Right + right - to.Right, from.Bottom + bottom - to.Bottom);
                to = next;
                Settle();
                return;
            }
            (key, from, to, age) = (target, Area, next, 0);
        }

        private void Settle()
        {
            float lead = Easing.InOutCubic(age / LeadShare), trail = Easing.InOutCubic((age - TrailDelay) / (1 - TrailDelay));
            bool right = to.Left + to.Right >= from.Left + from.Right, down = to.Top + to.Bottom >= from.Top + from.Bottom;
            Area = (Easing.Lerp(from.Left, to.Left, right ? trail : lead), Easing.Lerp(from.Top, to.Top, down ? trail : lead),
                Easing.Lerp(from.Right, to.Right, right ? lead : trail), Easing.Lerp(from.Bottom, to.Bottom, down ? lead : trail));
        }

        private static bool Same((float Left, float Top, float Right, float Bottom) first, (float Left, float Top, float Right, float Bottom) second) =>
            Math.Abs(first.Left - second.Left) < Still && Math.Abs(first.Top - second.Top) < Still &&
            Math.Abs(first.Right - second.Right) < Still && Math.Abs(first.Bottom - second.Bottom) < Still;
    }
}
