// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;
using System.Collections.Generic;
using Zetori.AutoRef.Rules.Teams;

namespace Zetori.AutoRef.Rules
{
    internal interface IRefereeHost
    {
        float Now { get; }

        string Room { get; }

        string? Blocker { get; }

        bool IsMaster { get; }

        bool InPrivateRoom { get; }

        VoiceStyle Voice { get; }

        bool CoinToss { get; }

        TeamSide TossCoin();

        MatchSettings Settings();

        TeamRules TeamRules { get; }

        IReadOnlyList<Contestant> Contestants();

        FieldSnapshot Snapshot(float now);

        void PrepareLine(string line);

        void ClearVoice();

        void ClearTeamNames();

        void ClearScoreboard();

        void Engage(string nameA, string nameB, int scoreA, int scoreB, Func<TagAttempt, bool> allowsTag);

        void Release();

        void Report(Exception error, string context);

        void ReportOnce(string key, Exception error, string context);
    }
}
