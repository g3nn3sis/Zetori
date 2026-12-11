// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using Zetori.AutoRef.Rules.Conditions;
using UnityEngine;

namespace Zetori.UI.Panels.AutoRef
{
    internal static class ConditionEditor
    {
        private const int ValueLength = 32;
        private const float SmallestTagDistance = 1f;
        private const float LargestTagDistance = 10f;
        private const float TagDistanceStep = 0.1f;
        private const float MostSignals = 10f;
        private const float SignalStep = 1f;
        private const string NumberFormat = "0.#";
        private const string PropertyHint = "The player property this checks." + AutoRefControls.CycleHint;
        private const string ComparisonHint = "How the property is compared with the value." + AutoRefControls.CycleHint;
        private const string ChoiceHint = "The value the property is compared with." + AutoRefControls.CycleHint;
        private const string TextHint = "The text the property is compared with; case does not matter. For a cosmetic, part of its name or its item ID.";
        private const string TagDistanceHint = "Distance between the tagger's and the tagged player's bodies as the tag lands, in game units scaled like the game's own check, which allows up to 6.";
        private const string SignalsHint = "How many cheat signals Cheat Alerts has raised for the player.";

        internal static PlayerCondition Draw(IPanelSurface panel, PlayerCondition condition, IReadOnlyList<PlayerProperty> properties, Action remove, string removeHint)
        {
            PlayerCondition edited = condition;
            IReadOnlyList<Comparison> comparisons = PlayerProperties.Comparisons(condition.Property);
            panel.HorizontalArea(() =>
            {
                panel.Button(PlayerProperties.Title(condition.Property),
                    () => edited = PlayerCondition.For(AutoRefControls.Step(properties, condition.Property, 1)),
                    () => edited = PlayerCondition.For(AutoRefControls.Step(properties, condition.Property, -1)));
                panel.Hint(PropertyHint);
                panel.Button(PlayerProperties.Title(condition.Comparison),
                    () => edited = condition.WithComparison(AutoRefControls.Step(comparisons, condition.Comparison, 1)),
                    () => edited = condition.WithComparison(AutoRefControls.Step(comparisons, condition.Comparison, -1)));
                panel.Hint(ComparisonHint);
                panel.Button("x", remove);
                panel.Hint(removeHint);
            });
            PlayerCondition valued = DrawValue(panel, condition);
            return ReferenceEquals(edited, condition) ? valued : edited;
        }

        private static PlayerCondition DrawValue(IPanelSurface panel, PlayerCondition condition) => condition.Property switch
        {
            PlayerProperty.TagDistance => DrawNumber(panel, condition, SmallestTagDistance, LargestTagDistance, TagDistanceStep, "F1", " units", TagDistanceHint),
            PlayerProperty.CheatSignals => DrawNumber(panel, condition, 0f, MostSignals, SignalStep, "F0", string.Empty, SignalsHint),
            _ when PlayerProperties.Choices(condition.Property).Count > 0 => DrawChoice(panel, condition),
            _ => DrawText(panel, condition)
        };

        private static PlayerCondition DrawNumber(IPanelSurface panel, PlayerCondition condition, float min, float max, float step, string format, string unit, string hint)
        {
            if (!float.TryParse(condition.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float current))
                return condition.WithValue(PlayerProperties.DefaultValue(condition.Property));
            float chosen = Mathf.Round(panel.Slider(PlayerProperties.Title(condition.Property), current, min, max, format, unit, step) / step) * step;
            panel.Hint(hint);
            return Mathf.Approximately(chosen, current) ? condition : condition.WithValue(chosen.ToString(NumberFormat, CultureInfo.InvariantCulture));
        }

        private static PlayerCondition DrawChoice(IPanelSurface panel, PlayerCondition condition)
        {
            IReadOnlyList<string> choices = PlayerProperties.Choices(condition.Property);
            string? current = Matching(choices, condition.Value);
            if (current == null) return condition.WithValue(choices[0]);
            PlayerCondition edited = condition;
            panel.Button(AutoRefControls.Capitalized(current),
                () => edited = condition.WithValue(AutoRefControls.Step(choices, current, 1)),
                () => edited = condition.WithValue(AutoRefControls.Step(choices, current, -1)));
            panel.Hint(ChoiceHint);
            return edited;
        }

        private static PlayerCondition DrawText(IPanelSurface panel, PlayerCondition condition)
        {
            string text = panel.TextField(condition.Value, ValueLength);
            panel.Hint(TextHint);
            return string.Equals(text, condition.Value, StringComparison.Ordinal) ? condition : condition.WithValue(text);
        }

        private static string? Matching(IReadOnlyList<string> choices, string value)
        {
            foreach (string choice in choices)
                if (string.Equals(choice, value.Trim(), StringComparison.OrdinalIgnoreCase)) return choice;
            return null;
        }
    }
}
