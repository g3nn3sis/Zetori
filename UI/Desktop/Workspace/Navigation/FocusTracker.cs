// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace.Navigation
{
    internal sealed class FocusTracker
    {
        private FocusedControl? next;

        internal FocusedControl? Current { get; private set; }

        internal void Record(FocusedControl control) => next = control;

        internal void Advance()
        {
            Current = next;
            next = null;
        }
    }
}
