// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace.Docking;
using Zetori.UI.Desktop.Workspace.Layouts;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class DockUI
    {
        private const WindowEdge AllEdges = WindowEdge.Left | WindowEdge.Right | WindowEdge.Top | WindowEdge.Bottom;
        private bool rebuild;
        private LayoutStore? nextLayout;
        private string? maximized;

        public void SwitchLayout(string path)
        {
            CheckAlive();
            if (!SaveLayout()) return;
            nextLayout = new LayoutStore(path);
            waiting = null;
            rebuild = true;
        }

        public void RemovePanel(string id)
        {
            CheckAlive();
            var entry = entries[indices[id]];
            if (entry.Removed) return;
            entry.Removed = true;
            changes.Forget(id);
            if (maximized == id) maximized = null;
            rebuild = true;
        }

        public void ClosePanel(string id)
        {
            CheckAlive();
            var entry = Entry(id);
            entry.Hidden = true;
            entry.ClosedAlone = false;
            if (maximized == id) maximized = null;
        }

        public void ShelvePanel(string id)
        {
            CheckAlive();
            var entry = Entry(id);
            if (Root(entry) == entry && Neighbour(entry, entry) is { } heir) Hand(entry, heir);
            ClosePanel(id);
        }

        public void UnhidePanel(string id)
        {
            CheckAlive();
            var entry = Entry(id);
            entry.Hidden = false;
            entry.ClosedAlone = false;
        }

        public void MinimizePanel(string id)
        {
            CheckAlive();
            string root = entries[indices[id]].TabParent ?? id;
            entries[indices[root]].Panel.Expanded = false;
            if (maximized == root) maximized = null;
        }

        public void MaximizePanel(string? id)
        {
            CheckAlive();
            if (id != null) OpenPanel(id);
            maximized = id == null ? null : entries[indices[id]].TabParent ?? id;
        }

        private PanelWindow WindowFor(string id) => Root(Entry(id)).Panel;

        public void PinPanel(string id)
        {
            CheckAlive();
            WindowFor(id).Pinned = true;
        }

        private void Rebuild()
        {
            workspace?.EndCarry(true);
            if (!SaveLayout()) nextLayout = null;
            workspace = null;
            indices.Clear();
            foreach (var item in entries)
                if (item.Removed) item.Panel.Dispose();
            entries.RemoveAll(item => item.Removed);
            foreach (var tab in entries)
                if (tab.TabParent != null && !entries.Any(item => item.Id == tab.TabParent))
                    (tab.LostHost, tab.TabParent) = (Windows.Remember ? tab.TabParent : null, null);
            if (nextLayout != null)
            {
                Continue(nextLayout);
                columns.Clear();
                foreach (var item in entries) (item.Panel.Place, item.Panel.Placed) = (null, false);
            }
            for (int i = 0; i < entries.Count; i++)
            {
                var item = entries[i];
                indices.Add(item.Id, i);
                if (item.Selected != null && !entries.Any(tab => tab.Id == item.Selected && tab.TabParent == item.Id))
                    item.Selected = null;
                if (nextLayout != null)
                    item.SavedExpanded = item.Panel.Expanded = layout.TryRead(item.Id, out var saved) ? saved.Expanded : item.InitiallyExpanded;
            }
            if (nextLayout != null && settled && Windows.Remember)
            {
                maximized = null;
                LoadColumns(layout);
                Arrange(entries, layout);
            }
            nextLayout = null;
            content = Array.Empty<Action<IPanelSurface>>();
            rebuild = false;
            lastFrame = -1;
        }

        private void PrepareWindows(WindowGrid grid)
        {
            if (maximized != null && !entries[indices[maximized]].Panel.Expanded) maximized = null;
            float available = Mathf.Max(PanelMetrics.NarrowestPanel, Screen.width / host.Scale - 2 * DockingOptions.Margin);
            for (int i = 0; i < content.Length; i++)
            {
                var entry = entries[i];
                bool full = maximized == entry.Id;
                entry.Panel.FullScreen = full;
                grid.SetVisible(i, entry.TabParent == null && !entry.Hidden && (maximized == null || full || entry.Panel.Pinned));
            }
            grid.Arrange(Snapping, Screen.width / host.Scale - 2 * DockingOptions.Margin, width);
            for (int i = 0; i < content.Length; i++)
            {
                PanelWindow panel = entries[i].Panel;
                bool resizable = !panel.FullScreen;
                float size = panel.FullScreen ? available : Snapping ? grid.ColumnWidth(i) : panel.FreeWidth;
                WindowEdge inner = resizable && ColumnsResize ? grid.InnerEdge(i) : WindowEdge.None;
                panel.ConfigureSize(Mathf.Min(available, size), !Snapping,
                    Snapping ? inner : resizable && Windows.EdgeResize ? AllEdges : WindowEdge.None,
                    Snapping ? inner : resizable ? WindowEdge.Right | WindowEdge.Bottom : WindowEdge.None);
                if (!Snapping) panel.LimitHeight(entries[i].Options.HeightCap);
            }
            grid.ShareHeights();
        }

        private bool ColumnsResize => Snapping && Docking.ResizeColumns;
    }
}
