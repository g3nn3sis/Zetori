// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Hud.Overlays
{
    internal readonly struct ScoreboardState
    {
        internal ScoreboardState(string teamA, string teamB, int scoreA, int scoreB, Scoreboard.Half half, float firstHalf, float secondHalf)
        {
            TeamA = teamA;
            TeamB = teamB;
            ScoreA = scoreA;
            ScoreB = scoreB;
            Half = half;
            FirstHalf = firstHalf;
            SecondHalf = secondHalf;
        }

        internal string TeamA { get; }

        internal string TeamB { get; }

        internal int ScoreA { get; }

        internal int ScoreB { get; }

        internal Scoreboard.Half Half { get; }

        internal float FirstHalf { get; }

        internal float SecondHalf { get; }

        internal float Seconds => Half == Scoreboard.Half.First ? FirstHalf : SecondHalf;
    }
}
