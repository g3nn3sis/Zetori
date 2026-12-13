// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.AutoRef.Rules;
using Zetori.AutoRef.Rules.Conditions;
using Zetori.AutoRef.Rules.Flagging;
using Zetori.AutoRef.Rules.Teams;
using Zetori.AutoRef.Rules.Warnings;
using Zetori.Base.Config;

namespace Zetori.AutoRef
{
    internal static class AutoRefConfig
    {
        private static readonly DecodedSetting<IReadOnlyList<FlagRule>> flagRules = new DecodedSetting<IReadOnlyList<FlagRule>>(RuleCodec.DecodeRules);
        private static readonly DecodedSetting<IReadOnlyList<PlayerCondition>> conditionsA = new DecodedSetting<IReadOnlyList<PlayerCondition>>(RuleCodec.DecodeConditions);
        private static readonly DecodedSetting<IReadOnlyList<PlayerCondition>> conditionsB = new DecodedSetting<IReadOnlyList<PlayerCondition>>(RuleCodec.DecodeConditions);

        internal static IReadOnlyList<FlagRule> FlagRules
        {
            get => flagRules.Read(CasterConfig.AutoRefFlagRules.Value);
            set => CasterConfig.AutoRefFlagRules.Value = RuleCodec.Encode(value);
        }

        internal static IReadOnlyList<PlayerCondition> Conditions(TeamSide side) =>
            (side == TeamSide.A ? conditionsA : conditionsB).Read(ConditionsEntry(side).Value);

        internal static void SetConditions(TeamSide side, IReadOnlyList<PlayerCondition> conditions) => ConditionsEntry(side).Value = RuleCodec.Encode(conditions);

        internal static ConfigEntry<string> ConditionsEntry(TeamSide side) => side == TeamSide.A ? CasterConfig.AutoRefTeamAConditions : CasterConfig.AutoRefTeamBConditions;

        internal static ConfigEntry<string> NameEntry(TeamSide side) => side == TeamSide.A ? CasterConfig.AutoRefTeamAName : CasterConfig.AutoRefTeamBName;

        internal static TeamRules TeamRules => new TeamRules(
            CasterConfig.AutoRefTeamSource.Value,
            CasterConfig.AutoRefColorTolerance.Value,
            Conditions(TeamSide.A),
            Conditions(TeamSide.B),
            CasterConfig.AutoRefEvenTeams.Value,
            CasterConfig.AutoRefTeamAName.Value,
            CasterConfig.AutoRefTeamBName.Value,
            CasterConfig.AutoRefTeamAPlayers.Value,
            CasterConfig.AutoRefTeamBPlayers.Value);

        internal static MatchSettings MatchSettings => new MatchSettings
        {
            Timecap = CasterConfig.AutoRefTimecap.Value,
            HeadStart = CasterConfig.AutoRefHeadStart.Value,
            Grace = CasterConfig.AutoRefGrace.Value,
            FirstTo = CasterConfig.AutoRefFirstTo.Value,
            TieWindow = CasterConfig.AutoRefTieWindow.Value,
            NameA = CasterConfig.AutoRefTeamAName.Value,
            NameB = CasterConfig.AutoRefTeamBName.Value,
            WarningsEnabled = CasterConfig.AutoRefWarningsEnabled.Value,
            Warnings = CasterConfig.AutoRefWarnings.Value,
            WarningScope = CasterConfig.AutoRefWarningScope.Value,
            WarningPenalty = CasterConfig.AutoRefWarningPenalty.Value,
            WarningsResetEachRound = CasterConfig.AutoRefWarningsResetEachRound.Value,
            FalseStarts = CasterConfig.AutoRefFalseStarts.Value,
            PenaltySeconds = CasterConfig.AutoRefPenaltySeconds.Value,
            FalseStartLeeway = CasterConfig.AutoRefFalseStartLeeway.Value,
            FlagRules = FlagRules
        };
    }
}
