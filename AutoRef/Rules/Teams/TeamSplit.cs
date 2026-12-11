// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;
using System.Collections.Generic;

namespace Zetori.AutoRef.Rules.Teams
{
    internal sealed class TeamSplit
    {
        public TeamSplit(IReadOnlyList<Contestant> a, IReadOnlyList<Contestant> b, IReadOnlyList<Contestant> unassigned, string problem = "", string reminder = "")
        {
            A = a;
            B = b;
            Unassigned = unassigned;
            Problem = problem;
            Reminder = reminder;
        }

        public IReadOnlyList<Contestant> A { get; }

        public IReadOnlyList<Contestant> B { get; }

        public IReadOnlyList<Contestant> Unassigned { get; }

        public string Problem { get; }

        public string Reminder { get; }

        public static TeamSplit Unsorted(IReadOnlyList<Contestant> players) => new TeamSplit(Array.Empty<Contestant>(), Array.Empty<Contestant>(), players);

        public static TeamSplit Failed(string problem, string reminder, IReadOnlyList<Contestant> unassigned) =>
            new TeamSplit(Array.Empty<Contestant>(), Array.Empty<Contestant>(), unassigned, problem, reminder);
    }
}
