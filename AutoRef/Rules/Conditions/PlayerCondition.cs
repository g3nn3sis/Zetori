// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Zetori.AutoRef.Rules.Colors;

namespace Zetori.AutoRef.Rules.Conditions
{
    internal sealed class PlayerCondition
    {
        private const float NumberPrecision = 0.001f;

        public PlayerCondition(PlayerProperty property, Comparison comparison, string value)
        {
            Property = property;
            Comparison = comparison;
            Value = value;
        }

        public PlayerProperty Property { get; }

        public Comparison Comparison { get; }

        public string Value { get; }

        public bool OnTags => Property == PlayerProperty.TagDistance;

        public static PlayerCondition For(PlayerProperty property) =>
            new PlayerCondition(property, PlayerProperties.Comparisons(property)[0], PlayerProperties.DefaultValue(property));

        public PlayerCondition WithComparison(Comparison comparison) => new PlayerCondition(Property, comparison, Value);

        public PlayerCondition WithValue(string value) => new PlayerCondition(Property, Comparison, value);

        public string Describe() => $"{PlayerProperties.Title(Property)} {PlayerProperties.Title(Comparison)} {Value.Trim()}";

        public bool Matches(Contestant player, float? tagDistance = null)
        {
            var value = Value.Trim();
            if (value.Length == 0 || !PlayerProperties.Comparisons(Property).Contains(Comparison))
                return false;

            return Property switch
            {
                PlayerProperty.Name => MatchesText(player.Name, value),
                PlayerProperty.Colour => MatchesChoice(ColorNames.Of(player.Color), value),
                PlayerProperty.Platform => MatchesChoice(player.Traits.Platform, value),
                PlayerProperty.Cosmetic => MatchesWorn(player.Traits.Cosmetics, value),
                PlayerProperty.ZetoriUser => MatchesChoice(player.Traits.ZetoriUser ? PlayerProperties.Yes : PlayerProperties.No, value),
                PlayerProperty.CheatSignals => MatchesNumber(player.Traits.CheatSignals, value),
                PlayerProperty.TagDistance => tagDistance is float distance && MatchesNumber(distance, value),
                _ => false
            };
        }

        private bool MatchesText(string text, string value) => Comparison switch
        {
            Comparison.Is => Same(text, value),
            Comparison.IsNot => !Same(text, value),
            Comparison.Contains => Holds(text, value),
            Comparison.Lacks => !Holds(text, value),
            Comparison.StartsWith => text.StartsWith(value, StringComparison.OrdinalIgnoreCase),
            _ => false
        };

        private bool MatchesChoice(string actual, string value) => Comparison == Comparison.IsNot ? !Same(actual, value) : Same(actual, value);

        private bool MatchesWorn(IReadOnlyList<string> worn, string value) => Comparison switch
        {
            Comparison.Contains => worn.Any(item => Holds(item, value)),
            Comparison.Lacks => !worn.Any(item => Holds(item, value)),
            Comparison.Is => worn.Any(item => Same(item, value)),
            Comparison.IsNot => !worn.Any(item => Same(item, value)),
            _ => false
        };

        private bool MatchesNumber(float actual, string value)
        {
            if (!float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var limit))
                return false;

            return Comparison switch
            {
                Comparison.Above => actual > limit,
                Comparison.Below => actual < limit,
                Comparison.Is => Math.Abs(actual - limit) < NumberPrecision,
                _ => false
            };
        }

        private static bool Same(string text, string value) => string.Equals(text.Trim(), value, StringComparison.OrdinalIgnoreCase);

        private static bool Holds(string text, string value) => text.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
