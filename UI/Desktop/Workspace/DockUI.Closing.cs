// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class DockUI
    {
        internal PanelRegistration Shown(PanelRegistration entry)
        {
            PanelRegistration root = Root(entry);
            PanelRegistration? first = null;
            string wanted = root.Selected ?? root.Id;
            foreach (var tab in entries)
            {
                if (tab != root && tab.TabParent != root.Id || tab.Hidden || tab.Removed) continue;
                if (tab.Id == wanted) return tab;
                if (first == null || tab.TabOrder < first.TabOrder) first = tab;
            }
            return first ?? root;
        }

        internal bool MayClose(PanelRegistration entry)
        {
            if (!entry.Options.CanClose) return false;
            foreach (var other in entries)
                if (other != entry && (other.Options.Listed || other.IsList) && IsOpen(other)) return true;
            return false;
        }

        internal void CloseByPlayer(PanelRegistration entry)
        {
            if (!IsOpen(entry) || !MayClose(entry)) return;
            PanelRegistration root = Root(entry), shown = Shown(entry);
            PanelRegistration? heir = shown == entry ? Neighbour(root, entry) : shown;
            entry.Hidden = true;
            if (heir == null)
            {
                entry.ClosedAlone = true;
                if (maximized == root.Id) maximized = null;
            }
            else if (entry == root) Hand(root, heir);
            else root.Selected = heir.Id;
        }

        private PanelRegistration? Neighbour(PanelRegistration root, PanelRegistration entry)
        {
            PanelRegistration? left = null;
            bool passed = false;
            foreach (var tab in Members(root))
            {
                if (tab == entry) passed = true;
                else if (!tab.Hidden)
                {
                    if (passed) return tab;
                    left = tab;
                }
            }
            return left;
        }

        private void Hand(PanelRegistration from, PanelRegistration to)
        {
            foreach (var tab in entries)
            {
                if (tab == to || tab != from && tab.TabParent != from.Id) continue;
                changes.Rehost(tab.Id, tab.TabParent, to.Id);
                tab.TabParent = to.Id;
            }
            changes.Rehost(to.Id, from.Id, null);
            to.TabParent = to.Selected = from.Selected = null;
            to.Panel.Adopt(from.Panel);
            if (from.Panel.Navigation.Active) to.Panel.Navigation.Start(0, host.Navigated);
            if (maximized == from.Id) maximized = to.Id;
            int source = indices[from.Id], target = indices[to.Id];
            if (Math.Max(source, target) < content.Length) workspace?.Hand(source, target);
            rebuild = true;
        }
    }
}
