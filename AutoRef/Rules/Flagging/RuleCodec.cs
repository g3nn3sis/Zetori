// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;
using System.Collections.Generic;
using System.Linq;
using Zetori.AutoRef.Rules.Conditions;

namespace Zetori.AutoRef.Rules.Flagging
{
    internal static class RuleCodec
    {
        private const char ItemSeparator = ';';
        private const char FieldSeparator = ',';
        private const char StepSeparator = '>';
        private const char ActionSeparator = '+';
        private const int ConditionFields = 3;
        private const int RuleFields = ConditionFields + 2;
        private const string LegacyBlockAction = "Block";

        public static string Encode(IEnumerable<FlagRule> rules) =>
            Join(rules.Select(rule => Fields(new[] { rule.Name, string.Join(StepSeparator.ToString(), rule.Steps.Select(EncodeStep)) }.Concat(ConditionFieldsOf(rule.Condition)))));

        public static string Encode(IEnumerable<PlayerCondition> conditions) =>
            Join(conditions.Select(condition => Fields(ConditionFieldsOf(condition))));

        public static IReadOnlyList<FlagRule> DecodeRules(string text)
        {
            var rules = new List<FlagRule>();
            foreach (var fields in Items(text))
            {
                if (fields.Length == RuleFields && TrySteps(fields[1], out var steps) && TryCondition(fields, 2, out var condition))
                    rules.Add(new FlagRule(fields[0], steps, condition!));
            }

            return rules;
        }

        public static IReadOnlyList<PlayerCondition> DecodeConditions(string text)
        {
            var conditions = new List<PlayerCondition>();
            foreach (var fields in Items(text))
            {
                if (fields.Length == ConditionFields && TryCondition(fields, 0, out var condition))
                    conditions.Add(condition!);
            }

            return conditions;
        }

        private static string EncodeStep(FlagStep step) =>
            step.IsOff ? nameof(FlagAction.Off) : string.Join(ActionSeparator.ToString(), step.Actions);

        private static IEnumerable<string> ConditionFieldsOf(PlayerCondition condition) =>
            new[] { condition.Property.ToString(), condition.Comparison.ToString(), condition.Value };

        private static bool TryCondition(string[] fields, int start, out PlayerCondition? condition)
        {
            condition = null;
            if (!TryEnum(fields[start], out PlayerProperty property) || !TryEnum(fields[start + 1], out Comparison comparison))
                return false;

            condition = new PlayerCondition(property, comparison, fields[start + 2]);
            return true;
        }

        private static bool TrySteps(string text, out IReadOnlyList<FlagStep> steps)
        {
            var parsed = new List<FlagStep>();
            steps = parsed;
            foreach (var step in text.Split(StepSeparator))
            {
                if (!TryStep(step, out var decoded))
                    return false;
                parsed.Add(decoded!);
            }

            return true;
        }

        private static bool TryStep(string text, out FlagStep? step)
        {
            step = null;
            var actions = new List<FlagAction>();
            foreach (var part in text.Split(ActionSeparator))
            {
                if (!TryAction(part, out FlagAction action))
                    return false;
                actions.Add(action);
            }

            step = new FlagStep(actions);
            return true;
        }

        private static bool TryAction(string text, out FlagAction action)
        {
            if (string.Equals(text, LegacyBlockAction, StringComparison.OrdinalIgnoreCase))
            {
                action = FlagAction.BlockTag;
                return true;
            }

            return TryEnum(text, out action);
        }

        private static bool TryEnum<T>(string text, out T value) where T : struct =>
            Enum.TryParse(text, true, out value) && Enum.IsDefined(typeof(T), value) && !int.TryParse(text, out _);

        private static IEnumerable<string[]> Items(string text) =>
            text.Split(ItemSeparator).Where(item => item.Length > 0).Select(item => item.Split(FieldSeparator).Select(Uri.UnescapeDataString).ToArray());

        private static string Fields(IEnumerable<string> fields) => string.Join(FieldSeparator.ToString(), fields.Select(Uri.EscapeDataString));

        private static string Join(IEnumerable<string> items) => string.Join(ItemSeparator.ToString(), items);
    }
}
