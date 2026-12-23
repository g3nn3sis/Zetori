// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Sky.Live
{
    internal sealed class SkyClock
    {
        private const float DaylightMargin = 0.02f;
        private const float CatchUpRate = 1.6f;
        private const float CloseEnough = 0.001f;

        private bool started;

        internal float Turn { get; private set; } = SunTurn.Noon;

        internal NightPlan Plan { get; private set; } = NightPlan.For(0);

        internal bool Settled { get; private set; } = true;

        internal void Advance(float turn, long night, float deltaTime)
        {
            if (!started)
            {
                started = true;
                Turn = turn;
                Plan = NightPlan.For(night);
                return;
            }
            float remaining = SunTurn.Difference(Turn, turn);
            Settled = Math.Abs(remaining) < CloseEnough;
            Turn = Settled ? turn : SunTurn.Wrap(Turn + remaining * (1f - (float)Math.Exp(-CatchUpRate * deltaTime)), 1f);
            if (night != Plan.Night && IsDaylight(Turn)) Plan = NightPlan.For(night);
        }

        private static bool IsDaylight(float turn) => turn > SunTurn.Sunrise + DaylightMargin && turn < SunTurn.Sunset - DaylightMargin;
    }
}
