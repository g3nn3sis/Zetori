// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Workspace
{
    internal readonly struct StripMark
    {
        internal readonly Rect Area;
        internal readonly Color Color;
        internal readonly Color Tint;

        internal StripMark(Rect area, Color color, Color tint)
        {
            Area = area;
            Color = color;
            Tint = tint;
        }
    }
}
