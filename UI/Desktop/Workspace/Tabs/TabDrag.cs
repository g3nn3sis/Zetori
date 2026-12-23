// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Workspace.Tabs
{
    internal sealed class TabDrag
    {
        internal readonly PanelWindow Window;
        internal readonly PanelRegistration Tab;
        internal readonly Vector2 Start;
        internal readonly List<(PanelRegistration Tab, int Order)> Before = new();
        internal bool Moving, Pulled, Released;

        internal TabDrag(PanelWindow window, PanelRegistration tab, Vector2 start) => (Window, Tab, Start) = (window, tab, start);
    }
}
