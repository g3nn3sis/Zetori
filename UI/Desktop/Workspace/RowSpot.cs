// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Dynamics;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed class RowSpot
    {
        private const float GlideRate = 16f, FadeSeconds = 0.2f, Settled = 0.4f;
        private float place;
        private int seen = -2, claimed;

        internal float Shift { get; private set; }

        internal float Level { get; private set; } = 1;

        internal bool Claim(int pass)
        {
            if (claimed == pass) return false;
            claimed = pass;
            return true;
        }

        internal void Step(float top, float elapsed, int frame, bool still, bool continuing)
        {
            bool known = frame == seen + 1;
            if (!known) (Level, Shift) = (continuing && !still ? 0 : 1, 0);
            else if (still) (Level, Shift) = (1, 0);
            else
            {
                Shift = Easing.Approach(Shift + place - top, 0, GlideRate, elapsed);
                if (Math.Abs(Shift) < Settled) Shift = 0;
                Level = Math.Min(1, Level + elapsed / FadeSeconds);
            }
            (place, seen) = (top, frame);
        }
    }
}
