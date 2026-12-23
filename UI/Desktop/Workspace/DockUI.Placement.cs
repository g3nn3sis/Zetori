// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Desktop.Workspace.Docking;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class DockUI
    {
        private readonly ColumnWidths columns = new();

        public void SetPanelWidth(string id, float value)
        {
            CheckAlive();
            WindowFor(id).FreeWidth = value;
        }

        private int? Live(PanelRegistration entry) =>
            workspace != null && indices[entry.Id] is int slot && slot < content.Length ? slot : null;
    }
}
