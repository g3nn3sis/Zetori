// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Effects
{
    internal readonly struct TouchSpark
    {
        internal readonly Vector3 Offset;
        internal readonly Vector2 Size;

        internal TouchSpark(TouchBurst burst, float now, int index)
        {
            bool cardinal = index % 2 == 0;
            float reach = burst.Strong ? 0.032f : 0.023f;
            float travel = burst.Radius(now);
            float radius = reach * travel * (cardinal ? 1f : 0.82f);
            float x = TouchBurst.X(index);
            float y = TouchBurst.Y(index);
            Offset = new Vector3(x * radius, y * radius, -0.006f * travel);
            float width = (burst.Strong ? 0.003f : 0.0022f) * burst.Energy(now);
            Size = cardinal ? new Vector2(1f + Mathf.Abs(x), 1f + Mathf.Abs(y)) * width : Vector2.one * width;
        }
    }
}
