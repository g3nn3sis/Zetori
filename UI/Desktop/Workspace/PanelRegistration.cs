// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Desktop.Workspace.Headers;
using Zetori.UI.Desktop.Workspace.Layouts;
using Zetori.UI.Desktop.Workspace.Tabs;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed class PanelRegistration
    {
        internal readonly string Id;
        internal readonly int Column;
        internal readonly bool InitiallyExpanded;
        internal readonly PanelWindow Panel;
        internal readonly Action<IPanelSurface> Draw;
        internal readonly PanelOptions Options;
        internal readonly HeaderState Header = new();
        internal bool SavedExpanded, Hidden, Removed, ClosedAlone, IsList;
        internal string? TabParent, Selected, LostHost;
        internal int TabOrder;
        internal TabGroup? Group;
        internal PanelSnapshot? Defaults, Kept;

        internal PanelRegistration(string key, int lane, bool open, PanelWindow window, Action<IPanelSurface> render)
        {
            (Id, Column, InitiallyExpanded) = (key, lane, open);
            (Panel, Draw, SavedExpanded) = (window, render, window.Expanded);
            Options = new PanelOptions(this);
        }

        internal void ResetGroup()
        {
            TabParent = Selected = LostHost = null;
            TabOrder = 0;
            Panel.Pinned = false;
        }

        internal void ResetWindow(float size)
        {
            Hidden = false;
            Panel.ResetSize(size);
            Panel.Expanded = SavedExpanded = InitiallyExpanded;
        }
    }
}
