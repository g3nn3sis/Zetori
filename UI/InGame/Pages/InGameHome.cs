// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;

namespace Zetori.UI.InGame.Pages
{
    internal sealed class InGameHome
    {
        private const int CardColumns = 3;

        private readonly InGameSurface surface;
        private readonly InGameSection[] sections;
        private readonly InGameHomeTab[] tabs;
        private readonly string[] details;
        private readonly Action[] openSection;
        private readonly Action[] selectTab;
        private readonly Action[][] cardRows;
        private readonly Action tabRow;
        private int shownTab;
        private int? requestedTab;

        internal InGameHome(InGameSurface surface, InGameSection[] sections, InGameHomeTab[] tabs, Action<int> open)
        {
            this.surface = surface;
            this.sections = sections;
            this.tabs = tabs;
            details = new string[sections.Length];
            openSection = new Action[sections.Length];
            for (int i = 0; i < sections.Length; i++)
            {
                int index = i;
                details[i] = string.Empty;
                openSection[i] = () => open(index);
            }
            selectTab = new Action[tabs.Length];
            cardRows = new Action[tabs.Length][];
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                selectTab[i] = () => requestedTab = index;
                cardRows[i] = BuildCardRows(tabs[i]);
            }
            tabRow = DrawTabRow;
        }

        internal void DrawTabs() => surface.HorizontalArea(tabRow);

        internal void DrawCards()
        {
            foreach (Action row in cardRows[shownTab]) surface.HorizontalArea(row);
        }

        internal bool ApplyRequestedTab()
        {
            int next = requestedTab ?? shownTab;
            requestedTab = null;
            if (next == shownTab) return false;
            shownTab = next;
            return true;
        }

        internal void RefreshDetails()
        {
            for (int i = 0; i < sections.Length; i++)
            {
                Func<string>? describe = sections[i].Describe;
                if (describe == null) continue;
                try { details[i] = describe(); }
                catch (Exception e) { Log.ExceptionOnce($"in-game-panel-describe-{sections[i].Title}", e, $"Describing the in-game {sections[i].Title} page failed"); }
            }
        }

        private Action[] BuildCardRows(InGameHomeTab tab)
        {
            var rows = new List<Action>();
            for (int first = tab.First; first < tab.End; first += CardColumns)
            {
                int rowFirst = first;
                int end = tab.End;
                rows.Add(() => DrawCardRow(rowFirst, end));
            }
            return rows.ToArray();
        }

        private void DrawTabRow()
        {
            for (int i = 0; i < tabs.Length; i++)
                surface.Tab(tabs[i].Title, i == shownTab, i != shownTab && HasUnexplored(tabs[i]), selectTab[i]);
        }

        private void DrawCardRow(int first, int end)
        {
            for (int i = first; i < first + CardColumns; i++)
            {
                if (i < end) DrawCard(i);
                else surface.Spacer();
            }
        }

        private void DrawCard(int index)
        {
            InGameSection section = sections[index];
            surface.Card(section.Title, details[index], section.Icon, openSection[index], section.Unexplored);
            surface.Hint(section.Tip);
        }

        private bool HasUnexplored(InGameHomeTab tab)
        {
            for (int i = tab.First; i < tab.End; i++)
                if (sections[i].Unexplored) return true;
            return false;
        }
    }
}
