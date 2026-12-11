// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;

namespace Zetori.AutoRef.Rules.Rounds
{
    internal static class RoundJudge
    {
        public const float DefaultTieWindow = 2f;

        private const float ClockPrecision = 0.001f;

        public static RoundOutcome Judge(float timeA, float timeB, float tieWindow = DefaultTieWindow)
        {
            if (Math.Abs(timeA - timeB) <= tieWindow + ClockPrecision)
                return RoundOutcome.Replay;

            return timeA > timeB ? RoundOutcome.AWins : RoundOutcome.BWins;
        }
    }
}
