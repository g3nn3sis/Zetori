// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.UI;

namespace Zetori.Hud.Overlays.League
{
    internal sealed class LeagueShade : HudGraphic
    {
        protected override void BuildMesh(VertexHelper vh, Rect rect)
        {
            Color32 dark = color;
            Color32 clear = Transparent(dark);
            vh.AddVert(new Vector3(rect.xMin, rect.yMax), dark, Vector2.zero);
            vh.AddVert(new Vector3(rect.xMax, rect.yMax), dark, Vector2.zero);
            vh.AddVert(new Vector3(rect.xMax, rect.yMin), clear, Vector2.zero);
            vh.AddVert(new Vector3(rect.xMin, rect.yMin), clear, Vector2.zero);
            AddQuadTriangles(vh);
        }
    }
}
