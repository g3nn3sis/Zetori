// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Icons;

namespace Zetori.UI
{
    internal sealed class PanelGroup
    {
        internal PanelGroup(string title, params PanelId[] panels) : this(title, IconGlyph.Zetori, panels)
        {
        }

        internal PanelGroup(string title, IconGlyph icon, params PanelId[] panels)
        {
            Title = title;
            Icon = icon;
            Panels = panels;
        }

        internal string Title { get; }
        internal IconGlyph Icon { get; }
        internal PanelId[] Panels { get; }
    }
}
