// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.UI;

namespace Zetori.Hud.Overlays.League
{
    internal sealed class LeagueShade : MaskableGraphic
    {
        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = GetPixelAdjustedRect();
            Color32 dark = color;
            Color32 clear = new Color32(dark.r, dark.g, dark.b, 0);
            vh.AddVert(new Vector3(rect.xMin, rect.yMax), dark, Vector2.zero);
            vh.AddVert(new Vector3(rect.xMax, rect.yMax), dark, Vector2.zero);
            vh.AddVert(new Vector3(rect.xMax, rect.yMin), clear, Vector2.zero);
            vh.AddVert(new Vector3(rect.xMin, rect.yMin), clear, Vector2.zero);
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(2, 3, 0);
        }
    }
}
