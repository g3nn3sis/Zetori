// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.UI;

namespace Zetori.Hud.Overlays.League
{
    internal sealed class LeagueWedge : MaskableGraphic
    {
        private const float Feather = 14f;

        private bool deepOnRight;
        private Color tipColor = Color.clear;

        internal bool DeepOnRight
        {
            get => deepOnRight;
            set
            {
                if (deepOnRight == value) return;
                deepOnRight = value;
                SetVerticesDirty();
            }
        }

        internal Color TipColor
        {
            get => tipColor;
            set
            {
                if (tipColor == value) return;
                tipColor = value;
                SetVerticesDirty();
            }
        }

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = GetPixelAdjustedRect();
            float deepX = deepOnRight ? rect.xMax : rect.xMin;
            float tipX = deepOnRight ? rect.xMin : rect.xMax;
            float feather = deepOnRight ? -Feather : Feather;
            Color32 deep = color;
            Color32 tip = tipColor;
            vh.AddVert(new Vector3(tipX, rect.yMax), tip, Vector2.zero);
            vh.AddVert(new Vector3(deepX, rect.yMax), deep, Vector2.zero);
            vh.AddVert(new Vector3(deepX, rect.yMin), deep, Vector2.zero);
            vh.AddVert(new Vector3(tipX + feather, rect.yMax), Transparent(tip), Vector2.zero);
            vh.AddVert(new Vector3(deepX + feather, rect.yMin), Transparent(deep), Vector2.zero);
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(3, 0, 2);
            vh.AddTriangle(2, 4, 3);
        }

        private static Color32 Transparent(Color32 tint) => new Color32(tint.r, tint.g, tint.b, 0);
    }
}
