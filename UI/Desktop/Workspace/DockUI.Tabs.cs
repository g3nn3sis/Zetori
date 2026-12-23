// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace.Popups;
using Zetori.UI.Desktop.Workspace.Tabs;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class DockUI
    {
        private readonly List<PanelRegistration> members = new();

        public void DockAsTab(string id, string? parent)
        {
            CheckAlive();
            PanelRegistration child = entries[indices[id]];
            if (parent == id || child.Removed) throw new ArgumentException(nameof(id));
            if (parent != null)
            {
                PanelRegistration container = Root(Entry(parent));
                if (Entry(parent).Removed || container.Removed || container == child || HasTabs(child))
                    throw new ArgumentException("Choose another window and a panel without tabs of its own.");
                if (child.TabParent != container.Id) child.TabOrder = NextOrder(container);
                parent = container.Id;
                container.Selected = id;
                container.LostHost = null;
                container.Hidden = false;
                container.Panel.Expanded = true;
            }
            else child.TabOrder = 0;
            if (child.TabParent is string previous && parent != previous)
            {
                var old = entries[indices[previous]];
                if (old.Selected == id) old.Selected = null;
                if (maximized == previous) maximized = null;
            }
            if (maximized == id) maximized = parent;
            child.TabParent = parent;
            child.LostHost = null;
            child.Hidden = false;
            rebuild = true;
        }

        private int NextOrder(PanelRegistration window)
        {
            int last = 0;
            foreach (var tab in Members(window)) last = Math.Max(last, tab.TabOrder);
            return last > 0 ? last + 1 : 0;
        }

        private void PlaceTab(PanelRegistration window, PanelRegistration tab, PanelRegistration? before)
        {
            List<PanelRegistration> tabs = Members(window);
            tabs.Remove(tab);
            int at = before != null ? tabs.IndexOf(before) : -1;
            tabs.Insert(at >= 0 ? at : tabs.Count, tab);
            for (int i = 0; i < tabs.Count; i++) tabs[i].TabOrder = i + 1;
        }

        internal bool MayLeave(PanelRegistration tab) => !Alone(tab);

        internal bool MayJoin(PanelRegistration entry, PanelRegistration window) =>
            window.TabParent == null && Root(entry) != window && IsOpen(window);

        private bool Alone(PanelRegistration entry)
        {
            PanelRegistration window = Root(entry);
            foreach (var tab in entries)
                if (tab != entry && (tab == window || tab.TabParent == window.Id) && !tab.Hidden && !tab.Removed) return false;
            return true;
        }

        internal void Leave(PanelRegistration entry)
        {
            PanelRegistration window = Root(entry), shown = Shown(window);
            PanelRegistration? heir = shown == entry ? Neighbour(window, entry) : shown;
            if (entry == window)
            {
                if (heir != null)
                {
                    Hand(window, heir);
                    window = heir;
                    entry.Panel.Pinned = false;
                    entry.Panel.SetHeight(null, false, true);
                }
                else
                    foreach (var tab in entries)
                        if (tab.TabParent == entry.Id) (tab.TabParent, tab.TabOrder) = (null, 0);
            }
            if (entry.TabParent != null) DockAsTab(entry.Id, null);
            if (heir != null) window.Selected = heir == window ? null : heir.Id;
        }

        internal void Join(PanelRegistration entry, PanelRegistration window, PanelRegistration? before)
        {
            bool active = Root(entry).Panel.Navigation.Active;
            if (Root(entry) != window)
            {
                Leave(entry);
                DockAsTab(entry.Id, window.Id);
                if (active) window.Panel.Navigation.Start(0, host.Navigated);
            }
            PlaceTab(window, entry, before);
        }

        private void Undock(PanelRegistration entry)
        {
            Rect from = Root(entry).Panel.Rect;
            Leave(entry);
            entry.Panel.Expanded = true;
            if (Snapping || Live(entry) is not { } slot) return;
            float step = entry.Panel.HeaderHeight;
            workspace!.MoveTo(slot, new Vector2(
                Mathf.Min(from.x + step, Mathf.Max(0, Screen.width / host.Scale - from.width)), from.y + step));
        }

        internal List<PanelRegistration> Members(PanelRegistration root)
        {
            members.Clear();
            foreach (var tab in entries)
            {
                if (tab.Removed || tab != root && tab.TabParent != root.Id) continue;
                int at = members.Count;
                while (at > 0 && members[at - 1].TabOrder > tab.TabOrder) at--;
                members.Insert(at, tab);
            }
            return members;
        }

        private void PrepareTabs()
        {
            foreach (var window in entries)
                if (window.TabParent == null) window.Panel.ShowTabs(HasTabs(window) ? Arrange(window) : null);
        }

        private TabGroup Arrange(PanelRegistration root)
        {
            TabGroup group = root.Group ??= new TabGroup(root);
            PanelRegistration shown = Shown(root);
            group.Tabs.Clear();
            foreach (var tab in Members(root))
                if (!tab.Hidden) group.Tabs.Add(tab);
            group.Selected = Math.Max(0, group.Tabs.IndexOf(shown));
            group.Drags = Windows.DragTabs;
            group.Undock = shown != root && !(Windows.DragTabs && Windows.HeaderMenu);
            return group;
        }

        private List<MenuEntry> TabEntries(PanelRegistration root)
        {
            var menu = new List<MenuEntry>();
            PanelRegistration shown = Shown(root);
            foreach (var tab in Members(root))
                if (!tab.Hidden) menu.Add(new MenuEntry(tab.Options.Title, () => root.Selected = tab.Id) { Checked = tab == shown });
            return menu;
        }
    }
}
