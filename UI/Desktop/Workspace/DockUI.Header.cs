// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace.Docking;
using Zetori.UI.Desktop.Workspace.Headers;
using Zetori.UI.Desktop.Workspace.Popups;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class DockUI
    {
        private Action? later;

        internal void Later(Action action) => later += action;

        private void RunRequests()
        {
            if (Event.current.type == EventType.Repaint) return;
            Action? queued = later;
            later = null;
            queued?.Invoke();
            var request = host.Request;
            host.Request = null;
            if (request is { } asked && Visible && !HasModal) RunHeader(asked.Panel, asked.Action, asked.Area);
        }

        private void RunHeader(PanelWindow panel, HeaderAction action, Rect? area)
        {
            if (entries.Find(entry => entry.Panel == panel) is not { } window) return;
            switch (action)
            {
                case HeaderAction.Menu:
                    OpenHeaderMenu(window, area);
                    break;
                case HeaderAction.Pin:
                    panel.Pinned = !panel.Pinned;
                    break;
                case HeaderAction.Maximize:
                    ToggleMaximized(window);
                    break;
                case HeaderAction.Undock:
                    if (Windows.DragTabs) Undock(Shown(window));
                    else DockAsTab(Shown(window).Id, null);
                    break;
                case HeaderAction.Tabs:
                    ShowMenu(TabEntries(window), area, panel.CurrentTheme);
                    break;
                case HeaderAction.Close:
                    CloseByPlayer(Shown(window));
                    break;
            }
        }

        private void Run(string label, Action action)
        {
            try { action(); }
            catch (Exception error) when (error is not ExitGUIException && Error != null) { Error(label, error); }
        }

        private void ToggleMaximized(PanelRegistration window) => MaximizePanel(IsMaximized(window) ? null : Shown(window).Id);

        private void PrepareHeaders(WindowGrid grid)
        {
            bool closed = (Windows.HeaderMenu || Windows.CloseButton) && AnyClosed();
            bool offered = closed && !Windows.HeaderMenu && !ListOpen();
            for (int i = 0; i < content.Length; i++)
                if (grid.IsVisible(i)) PrepareHeader(entries[i], closed, offered);
        }

        private void PrepareHeader(PanelRegistration window, bool closed, bool offered)
        {
            HeaderState state = window.Header;
            PanelWindow panel = window.Panel;
            state.Badge = window.Options.Badge;
            state.Maximize = Windows.MaximizeButton;
            state.Maximized = IsMaximized(window);
            state.Pin = Windows.PinButton;
            state.Pinned = panel.Pinned;
            state.Close = Windows.CloseButton && Shown(window).Options.CanClose;
            state.MayClose = (Windows.CloseButton || Windows.HeaderMenu) && MayClose(Shown(window));
            state.AlwaysMenu = Windows.HeaderMenu;
            state.OffersMenu = offered;
            panel.Features = state.Used ? state : null;
        }

        private bool AnyClosed()
        {
            foreach (var entry in entries)
                if (!entry.Removed && entry.Options.Listed && !IsOpen(entry)) return true;
            return false;
        }

        private bool ListOpen()
        {
            foreach (var entry in entries)
                if (entry.IsList && IsOpen(entry)) return true;
            return false;
        }

        private void OpenHeaderMenu(PanelRegistration window, Rect? area)
        {
            List<MenuEntry> menu = HeaderEntries(window, area);
            if (menu.Count > 0) ShowMenu(menu, area, window.Panel.CurrentTheme);
        }

        private List<MenuEntry> HeaderEntries(PanelRegistration window, Rect? area)
        {
            var menu = new List<MenuEntry>();
            bool all = Windows.HeaderMenu, divide = false;
            PanelWindow panel = window.Panel;
            HeaderState state = window.Header;
            HeaderFit fit = panel.HeaderButtons;
            PanelRegistration shown = Shown(window);
            if (all) Add(panel.Expanded ? "Collapse" : "Expand", panel.Toggle);
            if (all || state.Maximize && !fit.Maximize)
                Add(IsMaximized(window) ? "Restore" : "Maximise", () => ToggleMaximized(window));
            if (all || state.Pin && !fit.Pin)
                Add(panel.Pinned ? "Unpin" : "Pin", () => panel.Pinned = !panel.Pinned);
            if (all && !IsMaximized(window)) AddPlacement();
            if (all) AddTabs();
            Divide();
            if (all || Windows.CloseButton && !ListOpen())
                foreach (var entry in entries)
                    if (!entry.Removed && entry.Options.Listed && !IsOpen(entry))
                        Add("Open " + entry.Options.Title, () => OpenPanel(entry.Id));
            Divide();
            if (MayClose(shown) && (all || state.Close && !fit.Close)) Add("Close", () => CloseByPlayer(shown));
            return menu;

            void Divide() => divide = menu.Count > 0;

            void AddPlacement()
            {
                if (panel.Expanded && !Snapping && panel.HasOwnHeight) Add("Fit to content", () => panel.SetHeight(null, true));
                if (ColumnsResize && Live(window) is { } slot && workspace!.ColumnIsSet(slot))
                    Add("Reset column width", () => workspace?.ResetColumn(slot));
                Add("Move", () => BeginCarry(window));
            }

            void AddTabs()
            {
                if (Alone(window))
                {
                    if (AnyToJoin(window)) Add("Join window…", () => ShowMenu(JoinEntries(window), area, panel.CurrentTheme));
                    return;
                }
                if (MayLeave(shown)) Add("Undock tab", () => Undock(shown));
                List<PanelRegistration> tabs = Members(window);
                tabs.RemoveAll(tab => tab.Hidden);
                int at = tabs.IndexOf(shown);
                PanelRegistration? left = at > 0 ? tabs[at - 1] : null, right = at + 2 < tabs.Count ? tabs[at + 2] : null;
                if (left != null) Add("Move tab left", () => PlaceTab(window, shown, left));
                if (at + 1 < tabs.Count) Add("Move tab right", () => PlaceTab(window, shown, right));
            }

            void Add(string label, Action action)
            {
                if (divide) menu.Add(MenuEntry.Separator());
                divide = false;
                menu.Add(new MenuEntry(label, action));
            }
        }

        private bool AnyToJoin(PanelRegistration entry)
        {
            foreach (var window in entries)
                if (MayJoin(entry, window)) return true;
            return false;
        }

        private List<MenuEntry> JoinEntries(PanelRegistration entry)
        {
            var menu = new List<MenuEntry>();
            foreach (var window in entries)
                if (MayJoin(entry, window)) menu.Add(new MenuEntry(window.Options.Title, () => Join(entry, window, null)));
            return menu;
        }

    }
}
