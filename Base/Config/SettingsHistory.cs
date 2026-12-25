// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.UI.Toasts;
using UnityEngine;

namespace Zetori.Base.Config
{
    internal static class SettingsHistory
    {
        private const int MaximumSteps = 50;
        private const string FontNameKey = "Font Name";
        private const float MergeSeconds = 0.75f;

        private static readonly HashSet<string> UntrackedSections = new HashSet<string>(StringComparer.Ordinal) { "Layout", "Updates", "OBS", "Mode" };

        private sealed class Step
        {
            internal readonly Dictionary<ConfigEntryBase, object> Before = new Dictionary<ConfigEntryBase, object>();
            internal int Frame;
            internal float LastChange;
        }

        private static readonly Dictionary<ConfigEntryBase, object> known = new Dictionary<ConfigEntryBase, object>();
        private static readonly List<Step> steps = new List<Step>();
        private static readonly List<Step> undone = new List<Step>();
        private static bool applying;

        internal static bool CanRedo => undone.Count > 0;

        internal static string NextRedo => CanRedo ? Describe(undone[undone.Count - 1]) : string.Empty;

        internal static bool CanUndo => steps.Count > 0;

        internal static string NextUndo => steps.Count == 0 ? string.Empty : Describe(steps[steps.Count - 1]);

        internal static void Track(ConfigFile config)
        {
            foreach (KeyValuePair<ConfigDefinition, ConfigEntryBase> pair in config)
                if (Tracked(pair.Value)) known[pair.Value] = pair.Value.BoxedValue;
            config.SettingChanged += (_, args) => Record(args.ChangedSetting);
        }

        internal static void Clear()
        {
            steps.Clear();
            undone.Clear();
        }

        internal static void Silently(Action change)
        {
            bool wasApplying = applying;
            applying = true;
            try { change(); }
            finally { applying = wasApplying; }
        }

        internal static void Undo() => Transfer(steps, undone, "Undid");

        internal static void Redo() => Transfer(undone, steps, "Redid");

        private static void Transfer(List<Step> source, List<Step> target, string action)
        {
            if (source.Count == 0 || applying) return;
            Step step = source[source.Count - 1];
            var inverse = new Step { Frame = -1, LastChange = float.NegativeInfinity };
            foreach (ConfigEntryBase entry in step.Before.Keys) inverse.Before.Add(entry, entry.BoxedValue);
            applying = true;
            try
            {
                foreach (KeyValuePair<ConfigEntryBase, object> pair in step.Before) pair.Key.BoxedValue = pair.Value;
            }
            finally { applying = false; }
            source.RemoveAt(source.Count - 1);
            target.Add(inverse);
            Toast.Show(ToastTopic.Presets, $"{action}: {Describe(step)}");
        }

        internal static bool Tracked(ConfigEntryBase entry) => !UntrackedSections.Contains(entry.Definition.Section) && entry.Definition.Key != FontNameKey;

        private static void Record(ConfigEntryBase entry)
        {
            if (!Tracked(entry)) return;
            object now = entry.BoxedValue;
            if (!known.TryGetValue(entry, out object before)) before = entry.DefaultValue;
            known[entry] = now;
            if (applying || Equals(before, now)) return;
            undone.Clear();
            Step step = StepFor(entry);
            if (!step.Before.ContainsKey(entry)) step.Before[entry] = before;
            step.LastChange = Time.unscaledTime;
            if (!Equals(step.Before[entry], now)) return;
            step.Before.Remove(entry);
            if (step.Before.Count == 0) steps.Remove(step);
        }

        private static Step StepFor(ConfigEntryBase entry)
        {
            Step? last = steps.Count > 0 ? steps[steps.Count - 1] : null;
            if (last != null && last.Frame == Time.frameCount) return last;
            if (last != null && IsSameDrag(last, entry))
            {
                last.Frame = Time.frameCount;
                return last;
            }
            var step = new Step { Frame = Time.frameCount };
            steps.Add(step);
            if (steps.Count > MaximumSteps) steps.RemoveAt(0);
            return step;
        }

        private static bool IsSameDrag(Step step, ConfigEntryBase entry) =>
            step.Before.ContainsKey(entry) && Time.unscaledTime - step.LastChange <= MergeSeconds;

        private static string Describe(Step step)
        {
            if (step.Before.Count != 1) return $"{step.Before.Count} settings";
            ConfigDefinition definition = step.Before.Keys.First().Definition;
            return $"{definition.Key} ({definition.Section})";
        }
    }
}
