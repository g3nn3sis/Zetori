// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Desktop.Workspace.Layouts;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class DockUI
    {
        private LayoutStore? waiting;

        public LayoutLibrary Layouts { get; }

        internal void Describe(LayoutStore target)
        {
            foreach (var entry in entries)
            {
                if (entry.Removed) continue;
                bool saved = layout.TryRead(entry.Id, out var row);
                if (!saved && Live(entry) is { } slot)
                {
                    var home = workspace!.DefaultPosition(slot);
                    (row, saved) = ((home.x, home.y, true), true);
                }
                if (saved) target.Store(entry.Id, row.X, row.Y, entry.Panel.Expanded);
                PanelSnapshot now = Describe(entry);
                if (!Snapping && entry.TabParent == null && entry.Panel.Place is { } place) now.Free = (place.x, place.y);
                var record = LayoutRecord.From(now, null);
                if (!entry.Options.Listed) record.Closed = null;
                target.SetRecord(entry.Id, record);
            }
            target.SetColumns(columns.Chosen);
        }

        internal void Take(LayoutStore source)
        {
            if (!settled)
            {
                waiting = source;
                return;
            }
            CancelTab();
            workspace?.EndCarry(false);
            if (nextLayout != null) Continue(nextLayout);
            nextLayout = null;
            resetRequested = false;
            maximized = null;
            foreach (var entry in entries)
            {
                if (entry.Removed) continue;
                bool placed = source.TryRead(entry.Id, out var row);
                entry.Panel.Expanded = entry.SavedExpanded = placed ? row.Expanded : entry.InitiallyExpanded;
                if (placed) layout.Store(entry.Id, row.X, row.Y, row.Expanded);
                else layout.Remove(entry.Id);
            }
            LoadColumns(source);
            Arrange(entries, source);
            rebuild |= workspace != null;
            if (Snapping) return;
            foreach (var entry in entries)
                if (!entry.Removed && !Windows.Remember && entry.Panel.Placed && entry.Panel.Place is { } place)
                    layout.Store(entry.Id, place.x, place.y, entry.Panel.Expanded);
        }

        private void Continue(LayoutStore next)
        {
            layout = next;
            savedColumns = -1;
            foreach (var entry in entries) entry.Kept = null;
        }
    }
}
