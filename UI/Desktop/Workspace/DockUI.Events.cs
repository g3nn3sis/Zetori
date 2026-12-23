// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class DockUI
    {
        private readonly ChangeReport changes = new();
        private Action<string, PanelChange>? deliver;

        public Action<string, PanelChange>? PanelChanged { get; set; }

        private void ReportChanges()
        {
            foreach (var entry in entries)
            {
                if (entry.Removed) continue;
                changes.Observe(entry.Id, IsOpen(entry), Root(entry).Panel.Expanded, entry.TabParent);
            }
            changes.Flush(deliver ??= Deliver);
        }

        private bool HasTabs(PanelRegistration root)
        {
            foreach (var entry in entries)
                if (entry.TabParent == root.Id) return true;
            return false;
        }

        private void Deliver(string id, PanelChange change)
        {
            try { PanelChanged?.Invoke(id, change); }
            catch (Exception error) when (Error != null) { Error(id, error); }
        }
    }
}
