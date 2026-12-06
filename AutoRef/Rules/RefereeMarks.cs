// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.AutoRef.Rules
{
    internal static class RefereeMarks
    {
        private const int Stride = 16;

        public static int Encode(RefereeMark mark, int round) => round * Stride + (int)mark;

        public static string Describe(int value) => $"Round {value / Stride}: {Name((RefereeMark)(value % Stride))}";

        private static string Name(RefereeMark mark) => mark switch
        {
            RefereeMark.RunnersRun => RefLines.RunnersRun,
            RefereeMark.TaggersTag => RefLines.TaggersTag,
            RefereeMark.HalfOver => "Half over",
            RefereeMark.RoundOver => "Round over",
            _ => "AutoRef"
        };
    }
}
