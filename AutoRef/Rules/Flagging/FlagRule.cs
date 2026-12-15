// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;
using System.Collections.Generic;
using System.Linq;
using Zetori.AutoRef.Rules.Conditions;

namespace Zetori.AutoRef.Rules.Flagging
{
    internal sealed class FlagRule : IEquatable<FlagRule>
    {
        public const string FarTagName = "Far tag";
        public const int MaxSteps = 3;

        public FlagRule(string name, FlagAction action, PlayerCondition condition)
            : this(name, new[] { FlagStep.Of(action) }, condition)
        {
        }

        public FlagRule(string name, IReadOnlyList<FlagAction> actions, PlayerCondition condition)
            : this(name, actions.Select(FlagStep.Of).ToArray(), condition)
        {
        }

        public FlagRule(string name, IReadOnlyList<FlagStep> steps, PlayerCondition condition)
        {
            Name = name;
            Steps = steps.Count == 0 ? new[] { FlagStep.Off } : steps.Take(MaxSteps).ToArray();
            Condition = condition;
        }

        public static FlagRule FarTag { get; } = new FlagRule(FarTagName, FlagAction.Off, PlayerCondition.For(PlayerProperty.TagDistance));

        public static FlagRule Blank { get; } = new FlagRule(string.Empty, FlagAction.Note, PlayerCondition.For(PlayerProperty.CheatSignals));

        public string Name { get; }

        public IReadOnlyList<FlagStep> Steps { get; }

        public FlagStep Step => Steps[0];

        public PlayerCondition Condition { get; }

        public bool Escalates => Condition.OnTags;

        public bool Equals(FlagRule? other) => ReferenceEquals(this, other) ||
            other != null && Name == other.Name && Condition.Property == other.Condition.Property &&
            Condition.Comparison == other.Condition.Comparison && Condition.Value == other.Condition.Value &&
            Steps.SequenceEqual(other.Steps);

        public override bool Equals(object? obj) => Equals(obj as FlagRule);

        public override int GetHashCode() => (Name, Condition.Property, Condition.Comparison, Condition.Value).GetHashCode();

        public string Title => Name.Trim().Length > 0 ? Name.Trim() : Condition.Describe();

        public FlagStep StepAt(int offence) => Escalates ? Steps[Math.Max(0, Math.Min(offence, Steps.Count) - 1)] : Step;

        public string Reason(float? tagDistance) => Condition.OnTags && tagDistance is float distance ? RefLines.TagDistance(Title, distance) : Title;

        public FlagRule WithName(string name) => new FlagRule(name, Steps, Condition);

        public FlagRule WithAction(FlagAction action) => WithStep(0, action);

        public FlagRule WithStep(int index, FlagAction action) => WithStep(index, FlagStep.Of(action));

        public FlagRule WithStep(int index, FlagStep replacement) => new FlagRule(Name, Steps.Select((step, i) => i == index ? replacement : step).ToArray(), Condition);

        public FlagRule WithStepAdded() => Steps.Count >= MaxSteps ? this : new FlagRule(Name, Steps.Concat(new[] { Steps[Steps.Count - 1] }).ToArray(), Condition);

        public FlagRule WithStepRemoved(int index) => Steps.Count <= 1 ? this : new FlagRule(Name, Steps.Where((_, i) => i != index).ToArray(), Condition);

        public FlagRule WithCondition(PlayerCondition condition) => new FlagRule(Name, Steps, condition);
    }
}
