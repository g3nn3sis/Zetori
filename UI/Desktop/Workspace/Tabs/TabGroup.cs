// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Workspace.Tabs
{
    internal sealed class TabGroup
    {
        internal readonly PanelRegistration Root;
        internal readonly List<PanelRegistration> Tabs = new();
        internal int Selected;
        internal bool Undock, Drags;
        internal TabStripLayout Fit;
        internal Rect Area;
        internal float Width;

        internal TabGroup(PanelRegistration root) => Root = root;

        internal PanelRegistration Shown => Selected < Tabs.Count ? Tabs[Selected] : Root;
    }
}
