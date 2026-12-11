// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;
using System.Collections.Generic;
using Zetori.AutoRef.Rules.Conditions;

namespace Zetori.AutoRef.Rules.Teams
{
    internal sealed class TeamRules
    {
        private static readonly IReadOnlyDictionary<string, TeamPin> NoPins = new Dictionary<string, TeamPin>();

        public TeamRules(TeamSource source, float tolerance, IReadOnlyList<PlayerCondition> conditionsA, IReadOnlyList<PlayerCondition> conditionsB, bool evenTeams, string nameA, string nameB, int playersA = 0, int playersB = 0, IReadOnlyDictionary<string, TeamPin>? pins = null)
        {
            Source = source;
            Tolerance = tolerance;
            ConditionsA = conditionsA;
            ConditionsB = conditionsB;
            EvenTeams = evenTeams;
            NameA = nameA;
            NameB = nameB;
            PlayersA = playersA;
            PlayersB = playersB;
            Pins = pins ?? NoPins;
        }

        public TeamSource Source { get; }

        public float Tolerance { get; }

        public IReadOnlyList<PlayerCondition> ConditionsA { get; }

        public IReadOnlyList<PlayerCondition> ConditionsB { get; }

        public bool EvenTeams { get; }

        public string NameA { get; }

        public string NameB { get; }

        public int PlayersA { get; }

        public int PlayersB { get; }

        public int PlayersNeeded => PlayersA == 0 && PlayersB == 0 ? 0 : Math.Max(PlayersA, 1) + Math.Max(PlayersB, 1);

        public IReadOnlyDictionary<string, TeamPin> Pins { get; }

        public static TeamRules ByColour(float tolerance) =>
            new TeamRules(TeamSource.Colour, tolerance, Array.Empty<PlayerCondition>(), Array.Empty<PlayerCondition>(), true, string.Empty, string.Empty);

        public TeamRules WithPins(IReadOnlyDictionary<string, TeamPin> pins) =>
            new TeamRules(Source, Tolerance, ConditionsA, ConditionsB, EvenTeams, NameA, NameB, PlayersA, PlayersB, pins);
    }
}
