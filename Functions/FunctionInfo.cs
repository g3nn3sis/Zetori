// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI;
using Zetori.UI.Icons;

namespace Zetori.Functions
{
    internal sealed class FunctionInfo
    {
        internal FunctionInfo(FunctionId id, string name, IconGlyph icon, FunctionReach reach, string description, params PanelId[] panels)
        {
            Id = id;
            Name = name;
            Icon = icon;
            Reach = reach;
            Description = description;
            Panels = panels;
        }

        internal FunctionId Id { get; }

        internal string Name { get; }

        internal IconGlyph Icon { get; }

        internal FunctionReach Reach { get; }

        internal string Description { get; }

        internal PanelId[] Panels { get; }
    }
}
