// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;
using System.Collections.Generic;
using System.Linq;

namespace Zetori.AutoRef.Rules.Flagging
{
    internal sealed class FlagStep : IEquatable<FlagStep>
    {
        public const int MaxActions = 3;
        private const string Separator = " + ";

        public FlagStep(IEnumerable<FlagAction> actions)
        {
            Actions = actions.Where(action => action != FlagAction.Off).Distinct().Take(MaxActions).ToArray();
        }

        public static FlagStep Off { get; } = new FlagStep(Array.Empty<FlagAction>());

        public IReadOnlyList<FlagAction> Actions { get; }

        public bool IsOff => Actions.Count == 0;

        public bool Blocks => Actions.Any(action => action.Blocks());

        public bool Holds => Actions.Any(action => action.Holds());

        public bool Benches => Actions.Any(action => action.Benches());

        public bool Calls => Actions.Any(action => action.Calls());

        public FlagAction Strongest => Actions.Aggregate(FlagAction.Off, (strongest, action) => action > strongest ? action : strongest);

        public static FlagStep Of(FlagAction action) => new FlagStep(new[] { action });

        public bool Has(FlagAction action) => Actions.Contains(action);

        public FlagStep WithAction(int index, FlagAction action) =>
            index >= Actions.Count ? new FlagStep(Actions.Concat(new[] { action }).ToArray()) : new FlagStep(Actions.Select((existing, i) => i == index ? action : existing).ToArray());

        public FlagStep WithActionAdded()
        {
            if (IsOff || Actions.Count >= MaxActions)
                return this;

            var next = Enum.GetValues(typeof(FlagAction)).Cast<FlagAction>().FirstOrDefault(action => action != FlagAction.Off && !Has(action));
            return next == FlagAction.Off ? this : new FlagStep(Actions.Concat(new[] { next }).ToArray());
        }

        public FlagStep WithActionRemoved(int index) => Actions.Count <= 1 ? this : new FlagStep(Actions.Where((_, i) => i != index).ToArray());

        public bool Equals(FlagStep? other) => other != null && Actions.SequenceEqual(other.Actions);

        public override bool Equals(object? obj) => Equals(obj as FlagStep);

        public override int GetHashCode() => Actions.Aggregate(17, (hash, action) => hash * 31 + (int)action);

        public override string ToString() => IsOff ? nameof(FlagAction.Off) : string.Join(Separator, Actions);
    }
}
