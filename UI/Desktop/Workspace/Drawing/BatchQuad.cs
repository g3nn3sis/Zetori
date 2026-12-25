// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Workspace.Drawing
{
    internal readonly struct BatchQuad
    {
        internal readonly float X, Y, Width, Height, Floor;
        internal readonly Rect Source;
        internal readonly Color32 From, To;

        internal BatchQuad(float x, float y, float width, float height, Rect source, Color32 from, Color32 to, float floor)
        {
            (X, Y, Width, Height, Floor) = (x, y, width, height, floor);
            Source = source;
            (From, To) = (from, to);
        }
    }
}
