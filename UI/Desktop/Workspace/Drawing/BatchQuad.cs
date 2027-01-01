// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Workspace.Drawing
{
    internal readonly struct BatchQuad
    {
        internal readonly float X, Y, Width, Height;
        internal readonly Rect Source;
        internal readonly Color32 From, To;

        internal BatchQuad(float x, float y, float width, float height, Rect source, Color32 from, Color32 to)
        {
            (X, Y, Width, Height) = (x, y, width, height);
            Source = source;
            (From, To) = (from, to);
        }
    }
}
