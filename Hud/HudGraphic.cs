// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.UI;

namespace Zetori.Hud
{
    internal abstract class HudGraphic : MaskableGraphic
    {
        protected sealed override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        protected sealed override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            BuildMesh(vh, GetPixelAdjustedRect());
        }

        protected abstract void BuildMesh(VertexHelper vh, Rect rect);

        protected static Color32 Transparent(Color32 tint) => new Color32(tint.r, tint.g, tint.b, 0);

        protected static void AddQuadTriangles(VertexHelper vh)
        {
            int start = vh.currentVertCount - 4;
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start + 2, start + 3, start);
        }
    }
}
