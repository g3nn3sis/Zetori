// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Dynamics;

namespace Zetori.UI.Desktop.App
{
    internal sealed class AppTurn
    {
        private const float LeaveSeconds = 0.09f, EnterSeconds = 0.26f;
        private bool leaving;
        private int direction = 1;

        internal int Shown { get; private set; }

        internal float Level { get; private set; } = 1;

        internal float Alpha => Easing.SmoothStep(Level);

        internal float Drift => direction * (leaving ? -(1 - Level) : 1 - Easing.OutCubic(Level));

        internal void Start(int shown) => (Shown, Level, leaving) = (shown, 0, false);

        internal bool Turn(int wanted, bool still)
        {
            if (wanted == Shown)
            {
                if (leaving) (leaving, direction) = (false, -direction);
                return false;
            }
            if (!leaving) (leaving, direction) = (true, wanted > Shown ? 1 : -1);
            if (!still && Level > 0) return false;
            (Shown, leaving) = (wanted, false);
            return true;
        }

        internal void Step(float elapsed, bool still)
        {
            if (still) Level = 1;
            else Level = Easing.MoveTowards(Level, leaving ? 0 : 1, elapsed / (leaving ? LeaveSeconds : EnterSeconds));
        }
    }
}
