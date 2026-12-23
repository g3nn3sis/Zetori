// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace.Navigation;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class DockUI
    {
        private void BeginCarry(PanelRegistration window)
        {
            if (Live(window) is { } slot && workspace!.IsVisible(slot)) workspace.BeginCarry(slot);
        }

        private void TrackCarry()
        {
            if (host.Carried == null) return;
            Event input = Event.current;
            if (!Visible || HasModal || HasMenu) host.Carried = null;
            else if (input.type == EventType.MouseDown)
            {
                host.Carried = null;
                input.Use();
            }
            else if (input.type == EventType.Repaint && Pointer.Pressed) host.Carried = null;
        }

        private void CarryKeys(Event input)
        {
            if (input.type != EventType.KeyDown) return;
            Carry(input.keyCode switch
            {
                KeyCode.UpArrow => NavigationCommand.Previous,
                KeyCode.DownArrow => NavigationCommand.Next,
                KeyCode.LeftArrow => NavigationCommand.Decrease,
                KeyCode.RightArrow => NavigationCommand.Increase,
                KeyCode.Return or KeyCode.KeypadEnter or KeyCode.Space => NavigationCommand.Activate,
                KeyCode.Escape => NavigationCommand.Cancel,
                _ => NavigationCommand.None
            });
            input.Use();
        }

        private void Carry(NavigationCommand command)
        {
            switch (command)
            {
                case NavigationCommand.Previous:
                    workspace?.CarryBy(0, -1);
                    break;
                case NavigationCommand.Next:
                    workspace?.CarryBy(0, 1);
                    break;
                case NavigationCommand.Decrease:
                    workspace?.CarryBy(-1, 0);
                    break;
                case NavigationCommand.Increase:
                    workspace?.CarryBy(1, 0);
                    break;
                case NavigationCommand.Activate:
                    workspace?.EndCarry(true);
                    break;
                case NavigationCommand.Cancel:
                    workspace?.EndCarry(false);
                    break;
            }
        }
    }
}
