// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.InGame.Pages
{
    internal readonly struct InGameHomeTab
    {
        internal readonly string Title;
        internal readonly int First;
        internal readonly int End;

        internal InGameHomeTab(string title, int first, int end)
        {
            Title = title;
            First = first;
            End = end;
        }
    }
}
