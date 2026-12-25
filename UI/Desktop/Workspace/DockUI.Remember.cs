// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Desktop.Workspace.Layouts;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class DockUI
    {
        private readonly List<PanelRegistration> arrivals = new();
        private bool settled;
        private int savedColumns = -1;

        internal static Dictionary<string, string?> ResolveHosts(IReadOnlyDictionary<string, string?> wanted)
        {
            var hosts = new Dictionary<string, string?>();
            foreach (var item in wanted)
                hosts[item.Key] = item.Value != null && wanted.TryGetValue(item.Value, out string? above) && above == null ? item.Value : null;
            return hosts;
        }

        internal void Settle()
        {
            arrivals.Clear();
            foreach (var entry in entries)
            {
                if (entry.Defaults != null || entry.Removed) continue;
                PanelSnapshot standard = Describe(entry);
                if (!entry.Options.Listed) standard.Closed = false;
                entry.Defaults = standard;
                arrivals.Add(entry);
            }
            if (arrivals.Count > 0 && Windows.Remember && !resetRequested)
            {
                if (!settled) LoadColumns(layout);
                Arrange(arrivals, layout);
            }
            settled = true;
            if (waiting is not { } chosen) return;
            waiting = null;
            Take(chosen);
        }

        private PanelSnapshot Describe(PanelRegistration entry)
        {
            PanelWindow panel = entry.Panel;
            var now = new PanelSnapshot
            {
                Closed = entry.Hidden,
                Pinned = panel.Pinned,
                Free = panel.Placed && panel.Place is { } place ? (place.x, place.y) : null,
                Width = panel.FreeWidth,
                Height = panel.OwnHeight,
                Host = entry.TabParent ?? entry.LostHost ?? "",
                Order = entry.TabOrder,
                Selected = entry.Selected ?? entry.Id
            };
            if (entry.Defaults is not { } standard) return now;
            if (!entry.Options.Listed) now.Closed = standard.Closed;
            if (entry.TabParent != null)
                (now.Pinned, now.Free, now.Width, now.Height, now.Selected) =
                    (standard.Pinned, standard.Free, standard.Width, standard.Height, standard.Selected);
            else if (entry.LostHost == null && !HasTabs(entry)) (now.Order, now.Selected) = (standard.Order, standard.Selected);
            return now;
        }

        private void KeepState()
        {
            if (!Windows.Remember) return;
            foreach (var entry in entries)
            {
                if (entry.Defaults is not { } standard) continue;
                PanelSnapshot now = Describe(entry);
                if (entry.Kept is { } kept && kept.Same(now)) continue;
                entry.Kept = now;
                layout.SetRecord(entry.Id, LayoutRecord.From(now, standard));
            }
            if (columns.Revision == savedColumns) return;
            savedColumns = columns.Revision;
            layout.SetColumns(columns.Chosen);
        }

        private void LoadColumns(LayoutStore source)
        {
            columns.Clear();
            foreach (var item in source.Columns) columns[item.Key.Side, item.Key.Column] = item.Value;
        }

        private void Arrange(List<PanelRegistration> chosen, LayoutStore? source)
        {
            var hosts = new Dictionary<string, string?>();
            foreach (var entry in entries)
                if (!entry.Removed) hosts[entry.Id] = entry.TabParent ?? entry.LostHost;
            foreach (var entry in chosen)
            {
                if (entry.Removed || entry.Defaults is not { } goal) continue;
                float? height = goal.Height;
                if (source != null && source.TryRecord(entry.Id, out LayoutRecord record)) goal = record.Over(goal, width);
                if (source != null && !entry.Options.Listed) goal.Closed = entry.Hidden;
                hosts[entry.Id] = goal.Host.Length > 0 ? goal.Host : null;
                (entry.Hidden, entry.TabOrder, entry.Selected) = (goal.Closed, goal.Order, goal.Selected);
                entry.Panel.LetGo();
                entry.Panel.Restore(goal, goal.Height == height || Windows.EdgeResize);
            }
            foreach (var home in ResolveHosts(hosts))
            {
                PanelRegistration entry = Entry(home.Key);
                string? wanted = hosts[home.Key];
                entry.LostHost = wanted != null && !hosts.ContainsKey(wanted) ? wanted : null;
                rebuild |= workspace != null && entry.TabParent != home.Value;
                entry.TabParent = home.Value;
            }
            if (!AnyOpen())
                foreach (var entry in chosen)
                    if (entry.Options.Listed && entry.Defaults is { } standard) entry.Hidden = standard.Closed;
            foreach (var entry in entries) CompleteGroup(entry);
            if (maximized != null && (Entry(maximized).TabParent != null || !IsOpen(Entry(maximized)))) maximized = null;
        }

        private bool AnyOpen()
        {
            foreach (var entry in entries)
                if ((entry.Options.Listed || entry.IsList) && IsOpen(entry)) return true;
            return false;
        }

        private void CompleteGroup(PanelRegistration window)
        {
            int last = 0;
            bool selected = false, closed = window.Hidden, tabs = false;
            foreach (var tab in entries)
            {
                if (tab.Removed || tab != window && tab.TabParent != window.Id) continue;
                last = Math.Max(last, tab.TabOrder);
                if (tab == window) continue;
                tabs = true;
                closed &= tab.Hidden;
                selected |= tab.Id == window.Selected;
            }
            if (!selected) window.Selected = null;
            window.ClosedAlone = tabs && closed;
            if (!tabs || last == 0) return;
            foreach (var tab in entries)
                if (tab.TabOrder == 0 && !tab.Removed && (tab == window || tab.TabParent == window.Id)) tab.TabOrder = ++last;
        }

    }
}
