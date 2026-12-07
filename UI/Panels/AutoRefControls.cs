// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Text;
using BepInEx.Configuration;
using UnityEngine;
using Zetori.AutoRef;
using Zetori.AutoRef.Rules;

namespace Zetori.UI.Panels
{
    internal static class AutoRefControls
    {
        internal const string NameSeparator = ", ";
        internal const string CycleHint = " Click for the next choice, right-click for the previous one.";

        private const int UnitStep = 1;
        private const string TeamATitle = "Team A";
        private const string TeamBTitle = "Team B";

        internal static void Range(IPanelSurface panel, string label, ConfigEntry<float> entry, string format, string unit)
        {
            var range = (AcceptableValueRange<float>)entry.Description.AcceptableValues;
            entry.Value = panel.Slider(label, entry.Value, range.MinValue, range.MaxValue, format, unit);
            panel.Hint(entry);
        }

        internal static void Stepped(IPanelSurface panel, string label, ConfigEntry<float> entry, float scale, float step, string format, string unit)
        {
            var range = (AcceptableValueRange<float>)entry.Description.AcceptableValues;
            float shown = panel.Slider(label, entry.Value / scale, range.MinValue / scale, range.MaxValue / scale, format, unit, step);
            entry.Value = Mathf.Round(shown / step) * step * scale;
            panel.Hint(entry);
        }

        internal static void Whole(IPanelSurface panel, string label, ConfigEntry<int> entry)
        {
            var range = (AcceptableValueRange<int>)entry.Description.AcceptableValues;
            entry.Value = Mathf.RoundToInt(panel.Slider(label, entry.Value, range.MinValue, range.MaxValue, "F0", string.Empty, UnitStep));
            panel.Hint(entry);
        }

        internal static void Choice<T>(IPanelSurface panel, string label, ConfigEntry<T> entry, IReadOnlyList<T> choices) where T : struct, Enum
        {
            panel.Label($"{label}: {Spaced(entry.Value)}");
            panel.HorizontalArea(() =>
            {
                foreach (T choice in choices)
                {
                    panel.Button(Spaced(choice), () => entry.Value = choice, !EqualityComparer<T>.Default.Equals(entry.Value, choice));
                    panel.Hint(entry);
                }
            });
        }

        internal static bool EditList<T>(IPanelSurface panel, IReadOnlyList<T> items, Func<T, Action, T> draw, string addLabel, string addHint, T blank, out List<T> edited) where T : class
        {
            edited = new List<T>(items.Count + 1);
            bool changed = false;
            int removed = -1;
            bool added = false;
            for (int i = 0; i < items.Count; i++)
            {
                int index = i;
                T item = draw(items[i], () => removed = index);
                changed |= !ReferenceEquals(item, items[i]);
                edited.Add(item);
            }
            panel.Button(addLabel, () => added = true);
            panel.Hint(addHint);
            if (removed >= 0) edited.RemoveAt(removed);
            if (added) edited.Add(blank);
            return changed || removed >= 0 || added;
        }

        internal static IReadOnlyList<T> All<T>() where T : struct, Enum => EnumValues<T>.All;

        internal static T Step<T>(IReadOnlyList<T> choices, T current, int step)
        {
            int index = -1;
            for (int i = 0; i < choices.Count; i++)
                if (EqualityComparer<T>.Default.Equals(choices[i], current)) index = i;
            if (index < 0) return choices[0];
            return choices[((index + step) % choices.Count + choices.Count) % choices.Count];
        }

        internal static string Spaced<T>(T value) where T : struct, Enum
        {
            string name = value.ToString();
            var spaced = new StringBuilder(name.Length + 4);
            for (int i = 0; i < name.Length; i++)
            {
                if (i > 0 && char.IsUpper(name[i])) spaced.Append(' ');
                spaced.Append(name[i]);
            }
            return spaced.ToString();
        }

        internal static string SideTitle(TeamSide side)
        {
            Match? match = AutoRefController.Current;
            if (AutoRefController.TeamsLocked && match != null) return Capitalized(match.TeamName(side));
            string custom = AutoRefConfig.NameEntry(side).Value.Trim();
            if (custom.Length > 0) return custom;
            TeamDetection teams = AutoRefController.Preview;
            IReadOnlyList<Contestant> players = side == TeamSide.A ? teams.A : teams.B;
            if (players.Count == 0) return PlainTitle(side);
            return Capitalized(ColorNames.Of(side == TeamSide.A ? teams.ColorA : teams.ColorB));
        }

        internal static string ConfiguredTitle(TeamSide side)
        {
            string custom = AutoRefConfig.NameEntry(side).Value.Trim();
            return custom.Length > 0 ? custom : PlainTitle(side);
        }

        internal static string PlainTitle(TeamSide side) => side == TeamSide.A ? TeamATitle : TeamBTitle;

        internal static string TeamTitle(Match match, TeamSide side) => Capitalized(match.TeamName(side));

        internal static string Capitalized(string name) => name.Length == 0 ? name : char.ToUpperInvariant(name[0]) + name.Substring(1);

        internal static string Names(IEnumerable<Contestant> players) => string.Join(NameSeparator, players.Select(player => player.Name));

        private static class EnumValues<T> where T : struct, Enum
        {
            internal static readonly T[] All = (T[])Enum.GetValues(typeof(T));
        }
    }
}
