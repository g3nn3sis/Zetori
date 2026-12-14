// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Icons;

namespace Zetori.UI.InGame.Pages
{
    internal readonly struct InGameHomeTab
    {
        internal readonly string Title;
        internal readonly IconGlyph Icon;
        internal readonly int First;
        internal readonly int End;

        internal InGameHomeTab(string title, IconGlyph icon, int first, int end)
        {
            Title = title;
            Icon = icon;
            First = first;
            End = end;
        }
    }
}
