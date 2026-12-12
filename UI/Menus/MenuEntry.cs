// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Icons;

namespace Zetori.UI.Menus
{
    internal sealed class MenuEntry
    {
        internal MenuEntry(string label, Action onClick, string description = "", string shortcut = "", IconGlyph? icon = null, bool separatorBefore = false)
        {
            Label = label;
            OnClick = onClick;
            Description = description;
            Shortcut = shortcut;
            Icon = icon;
            SeparatorBefore = separatorBefore;
        }

        internal string Label { get; }
        internal Action OnClick { get; }
        internal string Description { get; }
        internal string Shortcut { get; }
        internal IconGlyph? Icon { get; }
        internal bool SeparatorBefore { get; }
        internal bool TwoLine => Description.Length > 0;
    }
}
