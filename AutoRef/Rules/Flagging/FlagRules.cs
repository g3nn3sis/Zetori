// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;
using System.Collections.Generic;
using System.Linq;

namespace Zetori.AutoRef.Rules.Flagging
{
    internal static class FlagRules
    {
        public static FlagRule? Blocking(IReadOnlyList<FlagRule> rules, Contestant tagger, float? tagDistance, Func<FlagRule, FlagStep> stepOf) =>
            rules.FirstOrDefault(rule => stepOf(rule).Blocks && rule.Condition.Matches(tagger, tagDistance));

        public static FlagRule? Flagging(IReadOnlyList<FlagRule> rules, Contestant tagger, float? tagDistance, Func<FlagRule, FlagStep> stepOf) =>
            rules.Where(rule => rule.Condition.OnTags && stepOf(rule).Calls && rule.Condition.Matches(tagger, tagDistance)).OrderByDescending(rule => stepOf(rule).Strongest).FirstOrDefault();

        public static FlagRule? Holding(IReadOnlyList<FlagRule> rules, Contestant player) =>
            rules.FirstOrDefault(rule => rule.Step.Holds && !rule.Condition.OnTags && rule.Condition.Matches(player));

        public static IEnumerable<FlagRule> Raised(IReadOnlyList<FlagRule> rules, Contestant player) =>
            rules.Where(rule => (rule.Step.Calls || rule.Step.Benches) && !rule.Condition.OnTags && rule.Condition.Matches(player));
    }
}
