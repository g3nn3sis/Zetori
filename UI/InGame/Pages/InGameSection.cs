// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.UI.Discovery;
using Zetori.UI.Icons;

namespace Zetori.UI.InGame.Pages
{
    internal readonly struct InGameSection
    {
        internal readonly string Title;
        internal readonly IconGlyph Icon;
        internal readonly Action<IPanelSurface> Draw;
        internal readonly string Tip;
        internal readonly Func<string>? Describe;
        internal readonly PanelId? Panel;

        internal InGameSection(string title, IconGlyph icon, Action<IPanelSurface> draw, string tip, Func<string>? describe = null, PanelId? panel = null)
        {
            Title = title;
            Icon = icon;
            Draw = draw;
            Tip = tip;
            Describe = describe;
            Panel = panel;
        }

        internal bool Offered => Panel is PanelId id
            ? PanelVisibility.InMode(id)
            : CasterConfig.AdvancedMode.Value || Title != InGamePages.HostTitle;

        internal bool Unexplored => Panel is PanelId id && ExploredPanels.ShowsMarker(id);
    }
}
