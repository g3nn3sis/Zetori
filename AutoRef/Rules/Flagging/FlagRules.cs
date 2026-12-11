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
        public static FlagRule? Blocking(IReadOnlyList<FlagRule> rules, Contestant tagger, float? tagDistance, Func<FlagRule, FlagAction> actionOf) =>
            rules.FirstOrDefault(rule => actionOf(rule).Blocks() && rule.Condition.Matches(tagger, tagDistance));

        public static FlagRule? Flagging(IReadOnlyList<FlagRule> rules, Contestant tagger, float? tagDistance, Func<FlagRule, FlagAction> actionOf) =>
            rules.Where(rule => rule.Condition.OnTags && actionOf(rule).Calls() && rule.Condition.Matches(tagger, tagDistance)).OrderByDescending(actionOf).FirstOrDefault();

        public static FlagRule? Holding(IReadOnlyList<FlagRule> rules, Contestant player) =>
            rules.FirstOrDefault(rule => rule.Action.Holds() && !rule.Condition.OnTags && rule.Condition.Matches(player));

        public static IEnumerable<FlagRule> Raised(IReadOnlyList<FlagRule> rules, Contestant player) =>
            rules.Where(rule => (rule.Action.Calls() || rule.Action.Benches()) && !rule.Condition.OnTags && rule.Condition.Matches(player));
    }
}
