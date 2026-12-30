// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Icons;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class DockUI
    {
        private static readonly IconGraphic ListIcon = SvgReader.Read("<svg viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='2.5'>" +
            "<rect x='3' y='4' width='18' height='16'/><path d='M3 10H21M10 10V20'/></svg>");

        public PanelOptions Options(string id)
        {
            CheckAlive();
            return Entry(id).Options;
        }

        internal void UseShell(string id, IWindowShell shell) => Entry(id).Panel.Shell = shell;

        public void AddPanelList(string id)
        {
            AddPanel(id, "Panels", new PanelList(this).Draw, icon: ListIcon);
            PanelRegistration list = Entry(id);
            list.IsList = true;
            list.Options.Listed = list.Options.CanClose = false;
        }

        internal void ListPanels(List<PanelRegistration> rows)
        {
            rows.Clear();
            foreach (var entry in entries)
                if (!entry.Removed && entry.Options.Listed) rows.Add(entry);
        }

        internal PanelRegistration Entry(string id) => entries[indices[id]];

        internal PanelRegistration Root(PanelRegistration entry) =>
            entry.TabParent is string root && indices.TryGetValue(root, out int slot) ? entries[slot] : entry;

        internal bool IsOpen(PanelRegistration entry) => !entry.Removed && !entry.Hidden && !Root(entry).Hidden;

        internal bool IsMaximized(PanelRegistration entry) => maximized != null && maximized == Root(entry).Id;
    }
}
