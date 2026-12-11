// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;
using System.Collections.Generic;
using Zetori.AutoRef.Rules.Colors;

namespace Zetori.AutoRef.Rules.Conditions
{
    internal static class PlayerProperties
    {
        public const string Yes = "Yes";
        public const string No = "No";
        public const string FarTagDistance = "5";

        private const string NoSignals = "0";

        private static readonly Comparison[] TextComparisons = { Comparison.Contains, Comparison.StartsWith, Comparison.Is, Comparison.IsNot, Comparison.Lacks };
        private static readonly Comparison[] ChoiceComparisons = { Comparison.Is, Comparison.IsNot };
        private static readonly Comparison[] WornComparisons = { Comparison.Contains, Comparison.Lacks, Comparison.Is, Comparison.IsNot };
        private static readonly Comparison[] CountComparisons = { Comparison.Above, Comparison.Below, Comparison.Is };
        private static readonly Comparison[] DistanceComparisons = { Comparison.Above, Comparison.Below };
        private static readonly string[] Platforms = { "Steam", "Meta", PlayerTraits.UnknownPlatform };
        private static readonly string[] YesOrNo = { Yes, No };

        public static IReadOnlyList<PlayerProperty> ForTeams { get; } = new[]
        {
            PlayerProperty.Name, PlayerProperty.Colour, PlayerProperty.Platform, PlayerProperty.Cosmetic, PlayerProperty.ZetoriUser, PlayerProperty.CheatSignals
        };

        public static IReadOnlyList<PlayerProperty> ForFlags { get; } = new[]
        {
            PlayerProperty.TagDistance, PlayerProperty.CheatSignals, PlayerProperty.Name, PlayerProperty.Colour, PlayerProperty.Platform, PlayerProperty.Cosmetic, PlayerProperty.ZetoriUser
        };

        public static IReadOnlyList<Comparison> Comparisons(PlayerProperty property) => property switch
        {
            PlayerProperty.Name => TextComparisons,
            PlayerProperty.Cosmetic => WornComparisons,
            PlayerProperty.CheatSignals => CountComparisons,
            PlayerProperty.TagDistance => DistanceComparisons,
            _ => ChoiceComparisons
        };

        public static IReadOnlyList<string> Choices(PlayerProperty property) => property switch
        {
            PlayerProperty.Colour => ColorNames.All,
            PlayerProperty.Platform => Platforms,
            PlayerProperty.ZetoriUser => YesOrNo,
            _ => Array.Empty<string>()
        };

        public static bool IsNumber(PlayerProperty property) => property == PlayerProperty.CheatSignals || property == PlayerProperty.TagDistance;

        public static string DefaultValue(PlayerProperty property)
        {
            if (property == PlayerProperty.TagDistance)
                return FarTagDistance;
            if (property == PlayerProperty.CheatSignals)
                return NoSignals;

            var choices = Choices(property);
            return choices.Count > 0 ? choices[0] : string.Empty;
        }

        public static string Title(PlayerProperty property) => property switch
        {
            PlayerProperty.Colour => "Colour",
            PlayerProperty.Platform => "Platform",
            PlayerProperty.Cosmetic => "Cosmetic",
            PlayerProperty.ZetoriUser => "Zetori user",
            PlayerProperty.CheatSignals => "Cheat signals",
            PlayerProperty.TagDistance => "Tag distance",
            _ => "Name"
        };

        public static string Title(Comparison comparison) => comparison switch
        {
            Comparison.IsNot => "is not",
            Comparison.Contains => "contains",
            Comparison.Lacks => "lacks",
            Comparison.StartsWith => "starts with",
            Comparison.Above => "above",
            Comparison.Below => "below",
            _ => "is"
        };
    }
}
