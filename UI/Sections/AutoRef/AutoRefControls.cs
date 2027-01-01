// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.AutoRef;
using Zetori.AutoRef.Rules;
using Zetori.AutoRef.Rules.Colors;
using Zetori.AutoRef.Rules.Teams;
using Zetori.UI.Sections.Controls;

namespace Zetori.UI.Sections.AutoRef
{
    internal static class AutoRefControls
    {
        internal const string NameSeparator = ", ";
        internal const string CycleHint = " Click for the next choice, right-click for the previous one.";

        private const string TeamATitle = "Team A";
        private const string TeamBTitle = "Team B";

        internal static void Choice<T>(IControlSurface surface, string label, ConfigEntry<T> entry, IReadOnlyList<T> choices) where T : struct, Enum
        {
            if (surface is DesktopSurface)
            {
                int current = -1;
                var names = new string[choices.Count];
                for (int i = 0; i < names.Length; i++)
                {
                    names[i] = EnumNames.Spaced(choices[i]);
                    if (EqualityComparer<T>.Default.Equals(entry.Value, choices[i])) current = i;
                }
                int chosen = surface.Choice(label, current, names);
                surface.Hint(entry);
                if (chosen != current && chosen >= 0) entry.Value = choices[chosen];
                return;
            }
            surface.Label($"{label}: {EnumNames.Spaced(entry.Value)}");
            using (surface.Row())
            {
                foreach (T choice in choices)
                {
                    surface.Button(EnumNames.Spaced(choice), () => entry.Value = choice, !EqualityComparer<T>.Default.Equals(entry.Value, choice));
                    surface.Hint(entry);
                }
            }
        }

        internal static bool EditList<T>(IControlSurface surface, IReadOnlyList<T> items, Func<T, Action, T> draw, string addLabel, string addHint, T blank, out List<T> edited) where T : class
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
            surface.Button(addLabel, () => added = true);
            surface.Hint(addHint);
            if (removed >= 0) edited.RemoveAt(removed);
            if (added) edited.Add(blank);
            return changed || removed >= 0 || added;
        }

        internal static T Step<T>(IReadOnlyList<T> choices, T current, int step)
        {
            int index = -1;
            for (int i = 0; i < choices.Count; i++)
                if (EqualityComparer<T>.Default.Equals(choices[i], current)) index = i;
            if (index < 0) return choices[0];
            return choices[((index + step) % choices.Count + choices.Count) % choices.Count];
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
    }
}
