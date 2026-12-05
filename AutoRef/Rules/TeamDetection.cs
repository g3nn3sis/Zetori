// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Collections.Generic;

namespace Zetori.AutoRef.Rules
{
    internal sealed class TeamDetection
    {
        public TeamDetection(string problem, IReadOnlyList<Contestant> a, IReadOnlyList<Contestant> b, IReadOnlyList<Contestant> unassigned, RefColor colorA, RefColor colorB)
        {
            Problem = problem;
            A = a;
            B = b;
            Unassigned = unassigned;
            ColorA = colorA;
            ColorB = colorB;
        }

        public bool Ready => Problem.Length == 0;

        public string Problem { get; }

        public IReadOnlyList<Contestant> A { get; }

        public IReadOnlyList<Contestant> B { get; }

        public IReadOnlyList<Contestant> Unassigned { get; }

        public RefColor ColorA { get; }

        public RefColor ColorB { get; }
    }
}
