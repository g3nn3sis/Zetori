// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace.Docking;
using Zetori.UI.Desktop.Workspace.Navigation;
using Zetori.UI.Desktop.Workspace.Tabs;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class DockUI
    {
        private void TrackTabs(WindowGrid grid)
        {
            host.Landing = null;
            grid.Pulled = null;
            if (!GUI.enabled)
            {
                CancelTab();
                return;
            }
            if (host.Tab is { } drag) TrackTab(grid, drag);
            else TrackMerge(grid);
        }

        private bool Released(Event input) => input.rawType == EventType.MouseUp && input.button == 0 ||
            input.type == EventType.Repaint && Pointer.Available && !Pointer.Held;

        private void TrackMerge(WindowGrid grid)
        {
            Event input = Event.current;
            if (!Docking.AllowTabDrop || !Snapping && !Windows.DragTabs || !input.shift) return;
            PanelRegistration? source = null;
            for (int i = 0; i < content.Length; i++)
                if (grid.IsVisible(i) && entries[i].Panel.IsDragging) source = entries[i];
            if (source == null || !Alone(source) || LandingAt(grid, source, input.mousePosition) is not { } target) return;
            host.Landing = (target.Window.Panel, target.Gap);
            if (Released(input)) JoinLater(source, target.Window, target.Before);
        }

        private void TrackTab(WindowGrid grid, TabDrag drag)
        {
            Event input = Event.current;
            Vector2 point = input.mousePosition;
            PanelRegistration tab = drag.Tab, window = Root(tab);
            if (!Windows.DragTabs || HasMenu || tab.Removed || tab.Hidden || window.Panel != drag.Window || !window.Panel.Expanded || Alone(tab))
            {
                CancelTab();
                return;
            }
            if (!drag.Moving && (point - drag.Start).sqrMagnitude > PanelPress.DragThreshold * PanelPress.DragThreshold)
            {
                drag.Moving = true;
                foreach (var member in Members(window)) drag.Before.Add((member, member.TabOrder));
            }
            bool released = drag.Released || Released(input);
            if (released) host.Tab = null;
            if (!drag.Moving) return;
            TabGroup group = window.Group!;
            float reach = group.Area.height;
            var near = new Rect(group.Area.x - reach, group.Area.y - reach, group.Area.width + 2 * reach, 3 * reach);
            if (near.Contains(point))
            {
                drag.Pulled = false;
                Reorder(group, tab, point.x);
                return;
            }
            Restore(drag);
            drag.Pulled = MayLeave(tab) && !HeaderOf(window).Contains(point);
            if (!drag.Pulled) return;
            if (LandingAt(grid, tab, point) is { } target)
            {
                host.Landing = (target.Window.Panel, target.Gap);
                if (released) JoinLater(tab, target.Window, target.Before);
                return;
            }
            Rect area = LandingArea(tab, window.Panel, point);
            if (released) LandLater(tab, area);
            else grid.Pulled = (indices[tab.Id], area);
        }

        private void Reorder(TabGroup group, PanelRegistration tab, float x)
        {
            int from = group.Tabs.IndexOf(tab);
            int to = group.Fit.First + Mathf.Clamp(Mathf.FloorToInt((x - group.Area.x) / group.Fit.Width), 0, group.Fit.Count - 1);
            if (from < 0 || from == to) return;
            if (to > from) to++;
            PlaceTab(group.Root, tab, to < group.Tabs.Count ? group.Tabs[to] : null);
        }

        private static Rect HeaderOf(PanelRegistration window)
        {
            Rect area = window.Panel.Rect;
            area.height = window.Panel.HeaderHeight;
            return area;
        }

        private (PanelRegistration Window, PanelRegistration? Before, float? Gap)? LandingAt(WindowGrid grid,
            PanelRegistration entry, Vector2 point)
        {
            for (int i = 0; i < content.Length; i++)
            {
                PanelRegistration window = entries[i];
                if (!grid.IsVisible(i) || !MayJoin(entry, window)) continue;
                if (window.Group is { } group && window.Panel.Expanded && HasTabs(window) && group.Area.Contains(point))
                {
                    int gap = TabStrip.InsertAt(point.x - group.Area.x, group.Fit.Width, group.Fit.Count), at = group.Fit.First + gap;
                    return (window, at < group.Tabs.Count ? group.Tabs[at] : null, gap * group.Fit.Width);
                }
                if (HeaderOf(window).Contains(point)) return (window, null, null);
            }
            return null;
        }

        private Rect LandingArea(PanelRegistration tab, PanelWindow window, Vector2 point)
        {
            float width = tab.Panel.FreeWidth, screen = Screen.height / host.Scale - 2 * DockingOptions.Margin;
            float height = window.HeightAlone(tab.Panel.State);
            return new Rect(point.x - width / 2, point.y - window.HeaderHeight / 2, width, Mathf.Min(height, screen));
        }

        private void JoinLater(PanelRegistration entry, PanelRegistration window, PanelRegistration? before) => Later(() =>
        {
            if (!entry.Removed && !window.Removed && MayJoin(entry, window)) Join(entry, window, before);
        });

        private void LandLater(PanelRegistration tab, Rect area) => Later(() =>
        {
            if (tab.Removed || !MayLeave(tab)) return;
            Leave(tab);
            tab.Panel.Expanded = true;
            if (Live(tab) is { } slot) workspace!.Land(slot, area);
        });

        private void CancelTab()
        {
            if (host.Tab is not { } drag) return;
            Restore(drag);
            host.Tab = null;
        }

        private static void Restore(TabDrag drag)
        {
            foreach (var (tab, order) in drag.Before) tab.TabOrder = order;
        }
    }
}
