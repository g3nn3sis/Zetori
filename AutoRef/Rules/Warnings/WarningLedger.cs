// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Collections.Generic;
using System.Linq;

namespace Zetori.AutoRef.Rules.Warnings
{
    internal sealed class WarningLedger
    {
        private readonly List<WarningEntry> entries = new List<WarningEntry>();
        private int nextId = 1;

        public IReadOnlyList<WarningEntry> Entries => entries;

        public WarningEntry Add(int round, TeamSide side, string playerKey, string playerName, string reason, bool byReferee)
        {
            var entry = new WarningEntry(nextId++, round, side, playerKey, playerName, reason, byReferee);
            entries.Add(entry);
            return entry;
        }

        public WarningEntry? Revoke(int id)
        {
            var entry = entries.Find(candidate => candidate.Id == id && !candidate.Revoked);
            entry?.Revoke();
            return entry;
        }

        public int Count(WarningScope scope, TeamSide side, string playerKey, int? round) =>
            entries.Count(entry => !entry.Revoked && (round == null || entry.Round == round) && (scope == WarningScope.Team ? entry.Side == side : entry.PlayerKey == playerKey));

        public void RemoveFrom(int round) => entries.RemoveAll(entry => entry.Round >= round);

        public void Clear() => entries.Clear();
    }
}
