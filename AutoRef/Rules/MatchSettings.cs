// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;
using System.Collections.Generic;
using Zetori.AutoRef.Rules.Flagging;
using Zetori.AutoRef.Rules.Rounds;
using Zetori.AutoRef.Rules.Warnings;

namespace Zetori.AutoRef.Rules
{
    internal sealed class MatchSettings
    {
        public float Timecap { get; set; } = 180f;

        public float HeadStart { get; set; } = 10f;

        public float Grace { get; set; } = 300f;

        public int FirstTo { get; set; } = 3;

        public float TieWindow { get; set; } = RoundJudge.DefaultTieWindow;

        public string NameA { get; set; } = string.Empty;

        public string NameB { get; set; } = string.Empty;

        public bool WarningsEnabled { get; set; } = true;

        public int Warnings { get; set; } = 2;

        public WarningScope WarningScope { get; set; }

        public WarningPenalty WarningPenalty { get; set; }

        public bool WarningsResetEachRound { get; set; }

        public float PenaltySeconds { get; set; } = 10f;

        public FlagAction FalseStarts { get; set; } = FlagAction.Warn;

        public float FalseStartLeeway { get; set; } = 2f;

        public IReadOnlyList<FlagRule> FlagRules { get; set; } = Array.Empty<FlagRule>();
    }
}
