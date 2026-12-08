// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.UI;

namespace Zetori.Hud.Styles
{
    internal sealed class Slash : MaskableGraphic
    {
        private const float DefaultSkew = 6f;

        private float skew = DefaultSkew;

        internal float Skew
        {
            get => skew;
            set
            {
                if (skew == value) return;
                skew = value;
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
            float shift = Mathf.Min(skew, rect.width);
            Color32 tint = color;
            vh.AddVert(new Vector3(rect.xMin, rect.yMin), tint, Vector2.zero);
            vh.AddVert(new Vector3(rect.xMin + shift, rect.yMax), tint, Vector2.zero);
            vh.AddVert(new Vector3(rect.xMax, rect.yMax), tint, Vector2.zero);
            vh.AddVert(new Vector3(rect.xMax - shift, rect.yMin), tint, Vector2.zero);
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(2, 3, 0);
        }
    }
}
