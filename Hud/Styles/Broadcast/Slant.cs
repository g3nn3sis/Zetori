// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.UI;

namespace Zetori.Hud.Styles.Broadcast
{
    internal sealed class Slant : MaskableGraphic
    {
        private const float Lean = 0.52f;

        private Texture? texture;

        internal Texture? Texture
        {
            get => texture;
            set
            {
                if (texture == value) return;
                texture = value;
                SetMaterialDirty();
            }
        }

        public override Texture mainTexture => texture != null ? texture! : s_WhiteTexture;

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = GetPixelAdjustedRect();
            float shift = Mathf.Min(rect.height * Lean, rect.width);
            Color32 tint = color;
            AddCorner(vh, rect, rect.xMin, rect.yMin, tint);
            AddCorner(vh, rect, rect.xMin + shift, rect.yMax, tint);
            AddCorner(vh, rect, rect.xMax, rect.yMax, tint);
            AddCorner(vh, rect, rect.xMax - shift, rect.yMin, tint);
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(2, 3, 0);
        }

        private static void AddCorner(VertexHelper vh, Rect rect, float x, float y, Color32 tint)
        {
            float u = rect.width > 0f ? (x - rect.xMin) / rect.width : 0f;
            float v = rect.height > 0f ? (y - rect.yMin) / rect.height : 0f;
            vh.AddVert(new Vector3(x, y), tint, new Vector2(u, v));
        }
    }
}
