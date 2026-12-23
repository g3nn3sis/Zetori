// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Functions;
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
        internal readonly FunctionId? Function;

        internal InGameSection(string title, IconGlyph icon, Action<IPanelSurface> draw, string tip, Func<string>? describe = null, PanelId? panel = null, FunctionId? function = null)
        {
            Title = title;
            Icon = icon;
            Draw = draw;
            Tip = tip;
            Describe = describe;
            Panel = panel;
            Function = function;
        }

        internal bool Available =>
            (Function is not FunctionId function || FunctionLoader.IsLoaded(function)) && (Panel is not PanelId panel || FunctionLoader.Shows(panel));

        internal bool Unexplored => Panel is PanelId id && ExploredPanels.ShowsMarker(id);
    }
}
