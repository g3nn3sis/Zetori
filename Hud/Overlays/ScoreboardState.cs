// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Hud.Overlays
{
    internal readonly struct ScoreboardState
    {
        internal ScoreboardState(string teamA, string teamB, int scoreA, int scoreB, float seconds)
        {
            TeamA = teamA;
            TeamB = teamB;
            ScoreA = scoreA;
            ScoreB = scoreB;
            Seconds = seconds;
        }

        internal string TeamA { get; }

        internal string TeamB { get; }

        internal int ScoreA { get; }

        internal int ScoreB { get; }

        internal float Seconds { get; }
    }
}
