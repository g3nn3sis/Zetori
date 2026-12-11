// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Gradients
{
    internal sealed class GradientPreset
    {
        internal GradientPreset(string name, string colors)
        {
            Name = name;
            Colors = colors;
        }

        internal string Name { get; }

        internal string Colors { get; }
    }
}
