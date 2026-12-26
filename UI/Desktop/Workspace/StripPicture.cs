// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Workspace
{
    internal readonly struct StripPicture
    {
        internal readonly Texture Image;
        internal readonly Rect Area;
        internal readonly Rect Source;
        internal readonly Color Tint;

        internal StripPicture(Texture image, Rect area, Rect source, Color tint)
        {
            Image = image;
            Area = area;
            Source = source;
            Tint = tint;
        }
    }
}
