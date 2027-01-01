// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Icons;

namespace Zetori.UI.Sections
{
    internal sealed class SectionGroup
    {
        internal SectionGroup(string title, IconGlyph icon, params SectionId[] sections)
        {
            Title = title;
            Icon = icon;
            Sections = sections;
        }

        internal string Title { get; }
        internal IconGlyph Icon { get; }
        internal SectionId[] Sections { get; }
    }
}
