// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.App
{
    internal sealed class AppRoute
    {
        private readonly PanelGroup[] sections;
        private (int Section, PanelId? Panel) previous;

        internal AppRoute(PanelGroup[] sections) => this.sections = sections;

        internal int Section { get; private set; }

        internal PanelId? Panel { get; private set; }

        internal PanelGroup Current => sections[Section];

        internal int Changes { get; private set; }

        internal static bool StandsAlone(PanelId id) => id == PanelId.Wardrobe;

        internal void OpenSection(int section) => Go(Math.Max(0, Math.Min(sections.Length - 1, section)), null);

        internal void OpenPanel(PanelId id) => Go(SectionOf(id), id);

        internal void Back() => Go(previous.Section, previous.Panel);

        internal List<PanelId> Shown(bool onlyOne, Func<PanelId, bool> available)
        {
            var shown = new List<PanelId>();
            Collect(shown, onlyOne, available);
            return shown;
        }

        internal void Collect(List<PanelId> shown, bool onlyOne, Func<PanelId, bool> available)
        {
            shown.Clear();
            if (Panel is { } chosen && (onlyOne || StandsAlone(chosen)))
            {
                if (available(chosen)) shown.Add(chosen);
                return;
            }
            foreach (PanelId id in Current.Panels)
            {
                if (StandsAlone(id) || !available(id)) continue;
                shown.Add(id);
                if (onlyOne) break;
            }
        }

        internal string Format() => Panel is { } chosen && !StandsAlone(chosen) ? chosen.ToString() : Current.Title;

        internal void Restore(string saved)
        {
            int section = Array.FindIndex(sections, group => group.Title == saved);
            if (section >= 0) OpenSection(section);
            else if (Enum.TryParse(saved, out PanelId id) && Holds(id)) OpenPanel(id);
            else OpenSection(0);
            previous = default;
        }

        private void Go(int section, PanelId? panel)
        {
            Changes++;
            if (Section == section && Panel == panel) return;
            if (Panel is not { } left || !StandsAlone(left)) previous = (Section, Panel);
            (Section, Panel) = (section, panel);
        }

        private bool Holds(PanelId id) => Array.Exists(sections, group => Array.IndexOf(group.Panels, id) >= 0);

        private int SectionOf(PanelId id) => Math.Max(0, Array.FindIndex(sections, group => Array.IndexOf(group.Panels, id) >= 0));
    }
}
