// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using UnityEngine;

namespace Zetori.UI.Gradients
{
    internal static class SavedGradients
    {
        internal const int Maximum = 12;
        private const char EntrySeparator = ';';
        private const char ColorSeparator = ',';

        private static readonly List<string> entries = new List<string>();
        private static readonly List<Color[]> entryColors = new List<Color[]>();
        private static string? parsedFrom;
        private static string? currentSource;
        private static string currentNormalized = string.Empty;

        internal static int Count
        {
            get
            {
                Refresh();
                return entries.Count;
            }
        }

        internal static bool CanSaveCurrent
        {
            get
            {
                Refresh();
                return entries.Count < Maximum && !IsCurrent(entries, CurrentNormalized());
            }
        }

        internal static Color[] Colors(int index)
        {
            Refresh();
            return entryColors[index];
        }

        internal static bool IsCurrent(int index)
        {
            Refresh();
            return entries[index] == CurrentNormalized();
        }

        internal static void SaveCurrent()
        {
            if (!CanSaveCurrent) return;
            var updated = new List<string>(entries) { CurrentNormalized() };
            Write(updated);
        }

        internal static void Delete(int index)
        {
            Refresh();
            if (index < 0 || index >= entries.Count) return;
            var updated = new List<string>(entries);
            updated.RemoveAt(index);
            Write(updated);
        }

        internal static void Apply(int index)
        {
            Refresh();
            if (index < 0 || index >= entries.Count) return;
            CasterConfig.PanelGradientColors.Value = entries[index];
        }

        private static bool IsCurrent(List<string> list, string normalized) => list.Contains(normalized);

        private static string CurrentNormalized()
        {
            string saved = CasterConfig.PanelGradientColors.Value;
            if (!ReferenceEquals(saved, currentSource))
            {
                currentSource = saved;
                currentNormalized = Normalize(saved) ?? string.Empty;
            }
            return currentNormalized;
        }

        private static void Write(List<string> updated) => CasterConfig.SavedGradients.Value = string.Join(EntrySeparator.ToString(), updated);

        private static string? Normalize(string hex)
        {
            List<Color> colors = PanelGradient.ParseColors(hex);
            return colors.Count < PanelGradient.MinimumStops ? null : PanelGradient.ToHex(colors);
        }

        private static void Refresh()
        {
            string saved = CasterConfig.SavedGradients.Value;
            if (ReferenceEquals(saved, parsedFrom)) return;
            parsedFrom = saved;
            entries.Clear();
            entryColors.Clear();
            foreach (string part in saved.Split(EntrySeparator))
            {
                if (entries.Count == Maximum) break;
                List<Color> colors = PanelGradient.ParseColors(part);
                if (colors.Count < PanelGradient.MinimumStops) continue;
                entries.Add(PanelGradient.ToHex(colors));
                entryColors.Add(colors.ToArray());
            }
        }
    }
}
