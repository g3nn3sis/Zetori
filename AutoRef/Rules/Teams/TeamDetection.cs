// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Collections.Generic;
using Zetori.AutoRef.Rules.Colors;

namespace Zetori.AutoRef.Rules.Teams
{
    internal sealed class TeamDetection
    {
        public TeamDetection(string problem, string reminder, IReadOnlyList<Contestant> a, IReadOnlyList<Contestant> b, IReadOnlyList<Contestant> unassigned, RefColor colorA, RefColor colorB)
        {
            Problem = problem;
            Reminder = reminder;
            A = a;
            B = b;
            Unassigned = unassigned;
            ColorA = colorA;
            ColorB = colorB;
        }

        public bool Ready => Problem.Length == 0;

        public string Problem { get; }

        public string Reminder { get; }

        public IReadOnlyList<Contestant> A { get; }

        public IReadOnlyList<Contestant> B { get; }

        public IReadOnlyList<Contestant> Unassigned { get; }

        public RefColor ColorA { get; }

        public RefColor ColorB { get; }
    }
}
