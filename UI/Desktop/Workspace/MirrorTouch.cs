// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Workspace
{
    internal readonly struct MirrorTouch
    {
        internal readonly bool Held;
        internal readonly bool Faced;
        internal readonly Vector2 Moved;

        internal MirrorTouch(bool held, bool faced, Vector2 moved)
        {
            Held = held;
            Faced = faced;
            Moved = moved;
        }
    }
}
