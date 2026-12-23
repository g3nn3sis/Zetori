// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Shaders.Lamps
{
    internal readonly struct Lamp
    {
        internal readonly Vector3 Position;
        internal readonly float Range;
        internal readonly Vector3 Color;
        internal readonly float Size;

        internal Lamp(Vector3 position, float range, Vector3 color, float size)
        {
            Position = position;
            Range = range;
            Color = color;
            Size = size;
        }
    }
}
