// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Geometry;

namespace Zetori.GameCamera.Bookmarks
{
    internal sealed class CameraBookmark
    {
        internal CameraBookmark(string name, CameraShot shot)
        {
            Name = name;
            Shot = shot;
        }

        internal string Name { get; }

        internal CameraShot Shot { get; }
    }
}
