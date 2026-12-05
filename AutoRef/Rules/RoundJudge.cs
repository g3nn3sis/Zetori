// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;

namespace Zetori.AutoRef.Rules
{
    internal static class RoundJudge
    {
        public const float TieWindow = 2f;

        private const float ClockPrecision = 0.001f;

        public static RoundOutcome Judge(float timeA, float timeB)
        {
            if (Math.Abs(timeA - timeB) <= TieWindow + ClockPrecision)
                return RoundOutcome.Replay;

            return timeA > timeB ? RoundOutcome.AWins : RoundOutcome.BWins;
        }
    }
}
