// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Engine.Glows
{
    internal readonly struct EffectGlow
    {
        internal readonly Vector3 Place;
        internal readonly float Range;
        internal readonly Vector3 Color;
        internal readonly float Size;

        internal EffectGlow(Vector3 place, float range, Vector3 color, float size)
        {
            Place = place;
            Range = range;
            Color = color;
            Size = size;
        }

        internal EffectGlow Faded(float share) => new EffectGlow(Place, Range, Color * share, Size);
    }
}
