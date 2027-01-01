// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Discovery;
using Zetori.UI.Icons;
using Zetori.UI.Sections;

namespace Zetori.UI.InGame.Pages
{
    internal readonly struct InGameSection
    {
        internal readonly string Title;
        internal readonly IconGlyph Icon;
        internal readonly Action<IControlSurface> Draw;
        internal readonly string Tip;
        internal readonly Func<string>? Describe;
        internal readonly SectionId? Id;

        internal InGameSection(string title, IconGlyph icon, Action<IControlSurface> draw, string tip, Func<string>? describe = null, SectionId? section = null)
        {
            Title = title;
            Icon = icon;
            Draw = draw;
            Tip = tip;
            Describe = describe;
            Id = section;
        }

        internal bool Unexplored => Id is SectionId id && ExploredSections.ShowsMarker(id);
    }
}
