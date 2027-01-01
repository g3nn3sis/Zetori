// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace.Navigation;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class DesktopWindow
    {
        private NavigationCommand pending;

        internal void Navigate(NavigationCommand command) => pending = command;

        internal void FocusFirstField(bool wanted) => host.FieldWanted = wanted;

        private void PollNavigation()
        {
            NavigationCommand action = pending;
            pending = NavigationCommand.None;
            if (!Visible || !GUI.enabled || action == NavigationCommand.None) return;
            if (dialog != null) dialogSurface?.MoveInDialog(action);
            else if (HasMenu) popup?.MoveInMenu(action);
            else if (!host.Typing) Dispatch(action);
            else if (action == NavigationCommand.Cancel) host.CancelTyping = true;
        }

        private void HandleKeyboard()
        {
            Event e = Event.current;
            if (HasMenu)
            {
                if (GUI.enabled) popup?.MenuKeys(e);
                return;
            }
            if (!Keyboard || !GUI.enabled || host.Typing || e.type != EventType.KeyDown || e.alt) return;
            NavigationCommand action = e.keyCode switch
            {
                KeyCode.Tab when e.control => NavigationCommand.First,
                KeyCode.Tab => e.shift ? NavigationCommand.Previous : NavigationCommand.Next,
                _ when e.control || !surface.Navigation.Active => NavigationCommand.None,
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
                _ => NavigationCommand.None
            };
            if (action == NavigationCommand.None) return;
            Dispatch(action);
            e.Use();
        }

        private void Dispatch(NavigationCommand action)
        {
            raise = true;
            if (action == NavigationCommand.Cancel) surface.CancelSelection();
            surface.Navigation.Move(action);
        }
    }
}
