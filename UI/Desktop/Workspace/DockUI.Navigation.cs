// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace.Navigation;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class DockUI
    {
        private static readonly Predicate<PanelWindow> isActive = panel => panel.Navigation.Active;
        private readonly List<PanelWindow> stops = new();
        private NavigationCommand pending;

        public void Navigate(NavigationCommand command)
        {
            CheckAlive();
            pending = command;
        }

        private void PollNavigation()
        {
            NavigationCommand action = pending;
            pending = NavigationCommand.None;
            if (!Visible || !GUI.enabled) return;
            if (action == NavigationCommand.None) return;
            if (dialog != null)
            {
                dialogPanel?.MoveInDialog(action);
                return;
            }
            if (HasModal)
            {
                if (action == NavigationCommand.Cancel || action == NavigationCommand.Activate)
                    Resolve(action == NavigationCommand.Activate && focusAccept);
                else focusAccept = !focusAccept;
                return;
            }
            if (HasMenu)
            {
                popup?.MoveInMenu(action);
                return;
            }
            if (host.Carried != null)
            {
                Carry(action);
                return;
            }
            if (host.MovesTab)
            {
                if (action == NavigationCommand.Cancel) CancelTab();
                return;
            }
            if (host.Typing)
            {
                if (action == NavigationCommand.Cancel) host.CancelTyping = true;
                return;
            }
            Dispatch(action);
        }

        private void HandleKeyboard()
        {
            Event e = Event.current;
            if (HasMenu)
            {
                if (GUI.enabled) popup?.MenuKeys(e);
                return;
            }
            if (host.Carried != null)
            {
                CarryKeys(e);
                return;
            }
            if (host.MovesTab)
            {
                if (e.type != EventType.KeyDown) return;
                if (e.keyCode == KeyCode.Escape) CancelTab();
                e.Use();
                return;
            }
            if (!Keyboard || !GUI.enabled || host.Typing || e.type != EventType.KeyDown || e.alt) return;
            NavigationCommand action = e.keyCode switch
            {
                KeyCode.Tab when e.control => e.shift ? NavigationCommand.PreviousPanel : NavigationCommand.NextPanel,
                KeyCode.Tab => e.shift ? NavigationCommand.Previous : NavigationCommand.Next,
                _ when e.control || !HasActivePanel() => NavigationCommand.None,
                KeyCode.Home => NavigationCommand.First,
                KeyCode.End => NavigationCommand.Last,
                KeyCode.Escape => NavigationCommand.Cancel,
                KeyCode.DownArrow => NavigationCommand.Next,
                KeyCode.UpArrow => NavigationCommand.Previous,
                KeyCode.LeftArrow => NavigationCommand.Decrease,
                KeyCode.RightArrow => NavigationCommand.Increase,
                KeyCode.Return or KeyCode.KeypadEnter or KeyCode.Space => NavigationCommand.Activate,
                KeyCode.Menu => NavigationCommand.Context,
                KeyCode.F10 when e.shift => NavigationCommand.Context,
                KeyCode.Insert => NavigationCommand.Insert,
                KeyCode.Delete => NavigationCommand.Remove,
                _ => NavigationCommand.None
            };
            if (action != NavigationCommand.None && Dispatch(action)) e.Use();
        }

        private bool HasActivePanel()
        {
            CollectStops();
            foreach (var stop in stops)
                if (stop.Navigation.Active) return true;
            return false;
        }

        private void CollectStops()
        {
            stops.Clear();
            for (int i = 0; i < content.Length; i++)
                if (workspace?.IsVisible(i) == true) stops.Add(entries[i].Panel);
        }

        private bool Dispatch(NavigationCommand action)
        {
            CollectStops();
            int count = stops.Count;
            if (count == 0) return false;
            int active = stops.FindLastIndex(isActive);
            bool switching = action == NavigationCommand.NextPanel || action == NavigationCommand.PreviousPanel;
            int direction = action == NavigationCommand.PreviousPanel ? -1 : 1;
            int next = active >= 0 ? active : direction < 0 ? 0 : count - 1;
            if (active < 0 || switching) next = (next + direction + count) % count;
            PanelWindow target = stops[next];
            for (int i = 0; i < content.Length; i++)
            {
                if (entries[i].Panel == target) workspace!.Open(i);
                else entries[i].Panel.Navigation.Clear();
            }
            if (action == NavigationCommand.Cancel) target.CancelSelection();
            target.Navigation.Move(switching ? NavigationCommand.First : action);
            return true;
        }

    }
}
