// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace.Popups
{
    internal sealed class MenuEntry
    {
        internal MenuEntry(string label, Action action) => (Label, Action) = (label, action);

        private MenuEntry() => Label = "";

        internal static MenuEntry Separator() => new();

        internal string Label { get; }

        internal bool Checked { get; set; }

        internal Action? Action { get; }

        internal bool IsSeparator => Action == null;
    }
}
