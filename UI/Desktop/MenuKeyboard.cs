// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Command = Zetori.UI.Desktop.Workspace.Navigation.NavigationCommand;

namespace Zetori.UI.Desktop
{
    internal sealed class MenuKeyboard
    {
        private object? owner;
        private int lastFrame;

        internal bool Active(int frame) => owner != null && frame <= lastFrame + 1;

        internal bool Owns(object menu, int frame) => owner == menu && Active(frame);

        internal void Observe(object menu, int frame, bool active)
        {
            if (owner != menu) return;
            if (!active || !Active(frame)) owner = null;
            else lastFrame = frame;
        }

        internal bool Accept(object menu, int frame, Command command, bool typing)
        {
            if (command == Command.Cancel)
            {
                owner = null;
                return !typing;
            }
            if (command is Command.Next or Command.Previous)
            {
                owner = menu;
                lastFrame = frame;
            }
            return !typing && command != Command.None && Owns(menu, frame);
        }
    }
}
