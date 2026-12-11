// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.AutoRef.Rules.Warnings
{
    internal sealed class WarningEntry
    {
        public WarningEntry(int id, int round, TeamSide side, string playerKey, string playerName, string reason, bool byReferee)
        {
            Id = id;
            Round = round;
            Side = side;
            PlayerKey = playerKey;
            PlayerName = playerName;
            Reason = reason;
            ByReferee = byReferee;
        }

        public int Id { get; }

        public int Round { get; }

        public TeamSide Side { get; }

        public string PlayerKey { get; }

        public string PlayerName { get; }

        public string Reason { get; }

        public bool ByReferee { get; }

        public bool Revoked { get; private set; }

        public void Revoke() => Revoked = true;
    }
}
