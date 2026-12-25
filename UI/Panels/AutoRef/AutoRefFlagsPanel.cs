// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.AutoRef;
using Zetori.AutoRef.Rules.Conditions;
using Zetori.AutoRef.Rules.Flagging;
using Zetori.AutoRef.Rules.Warnings;
using Zetori.Base.Config;
using Zetori.UI.Panels.Controls;

namespace Zetori.UI.Panels.AutoRef
{
    internal static class AutoRefFlagsPanel
    {
        private const int RuleNameLength = 24;
        private const float WholeSecond = 1f;
        private const string RuleNameHint = "Name AutoRef calls this rule by, such as Far tag. Empty reads out the condition.";
        private const string ActionHint = "Off ignores the rule, Note calls it out, Warn gives a warning, Time Penalty takes Penalty Seconds off the player's team's run time, Replay Half restarts the half and Forfeit ends the match as a win for the other team. Block Tag refuses the player's tags while it matches and Block Player keeps the player tagged and frozen while it matches, or for the rest of the match on a tag rule. Sit Out Half takes the player out until the half ends and Sit Out for the rest of the match until you return them; on a tag rule both also refuse the tag. + combines consequences in one step, such as a warning alongside Block Tag." + AutoRefControls.CycleHint;
        private const string AddActionHint = "Add another consequence to this step, such as a warning alongside Block Tag.";
        private const string RemoveActionHint = "Remove this consequence.";
        private const string AddAction = "+";
        private const string RemoveStepHint = "Remove this repeat offence step.";
        private const string AddStepHint = "Add a step for the next repeat offence, so the rule can get stricter each time.";
        private const string RemoveStep = "x";
        private const string RemoveRuleHint = "Remove this rule.";
        private const string AddRuleHint = "Add a rule that flags players by one of their properties.";

        private const int NoWarnings = -1;

        private static readonly PresetList<int> warningLimits = new PresetList<int>(("Off", NoWarnings), ("1", 1), ("2", 2), ("3", 3));
        private static readonly PresetList<WarningPenalty> penalties = new PresetList<WarningPenalty>(
            ("Lose The Match", WarningPenalty.Forfeit), ("Lose A Round", WarningPenalty.PenaltyRound), ("Player Sits Out", WarningPenalty.SitOut), ("Only Announce", WarningPenalty.None));
        private static readonly PresetList<FlagAction> falseStartChoices = new PresetList<FlagAction>(("Ignore", FlagAction.Off), ("Warn", FlagAction.Warn), ("Restart The Turn", FlagAction.ReplayHalf));
        private static readonly PresetList<FlagStep> flagChoices = new PresetList<FlagStep>(
            ("Off", FlagStep.Off), ("Call It Out", FlagStep.Of(FlagAction.Note)), ("Warn", FlagStep.Of(FlagAction.Warn)), ("Block The Tag", FlagStep.Of(FlagAction.BlockTag)));

        private static readonly FlagAction[] FalseStartActions = { FlagAction.Off, FlagAction.Note, FlagAction.Warn, FlagAction.TimePenalty, FlagAction.ReplayHalf, FlagAction.SitOutHalf };

        internal static void Draw(IPanelSurface panel)
        {
            if (!CasterConfig.AdvancedMode.Value)
            {
                DrawSimple(panel);
                return;
            }
            DrawWarnings(panel);
            DrawFalseStarts(panel);
            DrawRules(panel);
        }

        private static void DrawSimple(IPanelSurface panel)
        {
            DrawSimpleWarnings(panel);
            FlagAction falseStart = CasterConfig.AutoRefFalseStarts.Value;
            FlagAction chosen = PresetControls.Draw(panel, "False Starts", falseStartChoices, falseStart);
            panel.Hint(CasterConfig.AutoRefFalseStarts);
            if (chosen != falseStart) CasterConfig.AutoRefFalseStarts.Value = chosen;
            DrawSimpleRules(panel);
            if (panel.Fold("More Flag Settings")) panel.Indented(() => DrawFineFlags(panel));
        }

        private static void DrawFineFlags(IPanelSurface panel)
        {
            DrawWarningSettings(panel);
            DrawFalseStarts(panel);
            DrawRules(panel);
        }

        private static void DrawFalseStarts(IPanelSurface panel)
        {
            AutoRefControls.Choice(panel, "False Starts", CasterConfig.AutoRefFalseStarts, FalseStartActions);
            SettingSliders.Stepped(panel, "False Start Leeway", CasterConfig.AutoRefFalseStartLeeway, WholeSecond, WholeSecond, "F0", " s");
            SettingSliders.Stepped(panel, "Penalty Seconds", CasterConfig.AutoRefPenaltySeconds, WholeSecond, WholeSecond, "F0", " s");
        }

        private static void DrawSimpleWarnings(IPanelSurface panel)
        {
            int current = CasterConfig.AutoRefWarningsEnabled.Value ? CasterConfig.AutoRefWarnings.Value : NoWarnings;
            int chosen = PresetControls.Draw(panel, "Warnings Before A Penalty", warningLimits, current);
            panel.Hint("How many warnings are allowed before the penalty. Off gives no warnings.");
            if (chosen != current)
            {
                CasterConfig.AutoRefWarningsEnabled.Value = chosen != NoWarnings;
                if (chosen != NoWarnings) CasterConfig.AutoRefWarnings.Value = chosen;
            }
            if (chosen == NoWarnings) return;
            WarningPenalty penalty = CasterConfig.AutoRefWarningPenalty.Value;
            WarningPenalty picked = PresetControls.Draw(panel, "Penalty", penalties, penalty);
            panel.Hint(CasterConfig.AutoRefWarningPenalty);
            if (picked != penalty) CasterConfig.AutoRefWarningPenalty.Value = picked;
        }

        private static void DrawSimpleRules(IPanelSurface panel)
        {
            IReadOnlyList<FlagRule> rules = AutoRefConfig.FlagRules;
            for (int i = 0; i < rules.Count; i++)
            {
                FlagRule rule = rules[i];
                if (rule.Steps.Count > 1)
                {
                    panel.Label($"{rule.Title}: gets stricter each time. Change it in Advanced.");
                    continue;
                }
                FlagStep chosen = PresetControls.Draw(panel, rule.Title, flagChoices, rule.Step);
                panel.Hint("What AutoRef does when this happens.");
                if (chosen.Equals(rule.Step)) continue;
                var edited = new List<FlagRule>(rules) { [i] = rule.WithStep(0, chosen) };
                AutoRefConfig.FlagRules = edited;
            }
        }

        private static void DrawWarnings(IPanelSurface panel)
        {
            CasterConfig.AutoRefWarningsEnabled.Value = panel.FoldToggle("Warnings", CasterConfig.AutoRefWarningsEnabled.Value, out bool open);
            panel.Hint(CasterConfig.AutoRefWarningsEnabled);
            if (open) panel.Indented(() => DrawWarningSettings(panel));
        }

        private static void DrawWarningSettings(IPanelSurface panel)
        {
            SettingSliders.Whole(panel, "Warning Limit", CasterConfig.AutoRefWarnings);
            AutoRefControls.Choice(panel, "Count Warnings For", CasterConfig.AutoRefWarningScope, EnumNames.All<WarningScope>());
            AutoRefControls.Choice(panel, "Penalty", CasterConfig.AutoRefWarningPenalty, EnumNames.All<WarningPenalty>());
            CasterConfig.AutoRefWarningsResetEachRound.Value = panel.Toggle("Reset Each Round", CasterConfig.AutoRefWarningsResetEachRound.Value);
            panel.Hint(CasterConfig.AutoRefWarningsResetEachRound);
        }

        private static void DrawRules(IPanelSurface panel)
        {
            panel.Label("Flag rules check every player and every tag:");
            bool changed = AutoRefControls.EditList(panel, AutoRefConfig.FlagRules, (rule, remove) => DrawRule(panel, rule, remove),
                "Add Rule", AddRuleHint, FlagRule.Blank, out List<FlagRule> edited);
            if (changed) AutoRefConfig.FlagRules = edited;
        }

        private static FlagRule DrawRule(IPanelSurface panel, FlagRule rule, Action remove)
        {
            FlagRule edited = rule;
            using (panel.Row())
            {
                string name = panel.TextField(rule.Name, RuleNameLength);
                panel.Hint(RuleNameHint);
                if (!string.Equals(name, rule.Name, StringComparison.Ordinal)) edited = rule.WithName(name);
                FlagStep step = DrawStep(panel, rule.Step);
                if (!step.Equals(rule.Step)) edited = edited.WithStep(0, step);
            }
            if (rule.Escalates) edited = DrawRepeatSteps(panel, edited);
            PlayerCondition condition = ConditionEditor.Draw(panel, rule.Condition, PlayerProperties.ForFlags, remove, RemoveRuleHint);
            return ReferenceEquals(condition, rule.Condition) ? edited : edited.WithCondition(condition);
        }

        private static FlagStep DrawStep(IPanelSurface panel, FlagStep step)
        {
            FlagStep edited = step;
            for (int i = 0; i < step.Actions.Count || i == 0; i++)
            {
                int slot = i;
                FlagAction current = slot < step.Actions.Count ? step.Actions[slot] : FlagAction.Off;
                IReadOnlyList<FlagAction> choices = ChoicesFor(step, current);
                panel.Button(EnumNames.Spaced(current),
                    () => edited = step.WithAction(slot, AutoRefControls.Step(choices, current, 1)),
                    () => edited = step.WithAction(slot, AutoRefControls.Step(choices, current, -1)));
                panel.Hint(ActionHint);
                if (step.Actions.Count > 1)
                {
                    panel.Button(RemoveStep, () => edited = step.WithActionRemoved(slot));
                    panel.Hint(RemoveActionHint);
                }
            }
            if (!step.IsOff && step.Actions.Count < FlagStep.MaxActions)
            {
                panel.Button(AddAction, () => edited = step.WithActionAdded());
                panel.Hint(AddActionHint);
            }
            return edited;
        }

        private static IReadOnlyList<FlagAction> ChoicesFor(FlagStep step, FlagAction current)
        {
            var choices = new List<FlagAction>();
            foreach (FlagAction action in EnumNames.All<FlagAction>())
            {
                if (action != current && step.Has(action)) continue;
                if (action == FlagAction.Off && step.Actions.Count > 1) continue;
                choices.Add(action);
            }
            return choices;
        }

        private static FlagRule DrawRepeatSteps(IPanelSurface panel, FlagRule rule)
        {
            FlagRule edited = rule;
            for (int i = 1; i < rule.Steps.Count; i++)
            {
                int index = i;
                using (panel.Row())
                {
                    panel.Label(StepLabel(index));
                    FlagStep step = DrawStep(panel, rule.Steps[index]);
                    if (!step.Equals(rule.Steps[index])) edited = edited.WithStep(index, step);
                    panel.Button(RemoveStep, () => edited = rule.WithStepRemoved(index));
                    panel.Hint(RemoveStepHint);
                }
            }
            if (rule.Steps.Count < FlagRule.MaxSteps)
            {
                using (panel.Row())
                {
                    panel.Button($"Add {StepLabel(rule.Steps.Count)} Offence", () => edited = rule.WithStepAdded());
                    panel.Hint(AddStepHint);
                }
            }
            return edited;
        }

        private static string StepLabel(int step) => step == 1 ? "2nd" : "3rd";
    }
}
