// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.UI;

namespace Zetori.Hud.Styles.Glass
{
    internal sealed class GlassDisc : HudGraphic
    {
        private const int Segments = 40;
        private const float Feather = 1f;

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

        protected override void BuildMesh(VertexHelper vh, Rect rect)
        {
            float radius = Mathf.Min(rect.width, rect.height) / 2f;
            if (radius <= Feather) return;
            Color32 tint = color;
            Color32 clear = Transparent(tint);
            AddPoint(vh, rect.center, Vector2.zero, radius, tint);
            for (int i = 0; i <= Segments; i++)
            {
                float angle = i * 2f * Mathf.PI / Segments;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                AddPoint(vh, rect.center, direction * (radius - Feather), radius, tint);
                AddPoint(vh, rect.center, direction * radius, radius, clear);
                if (i == 0) continue;
                int inner = vh.currentVertCount - 2;
                vh.AddTriangle(0, inner, inner - 2);
                vh.AddTriangle(inner - 2, inner, inner + 1);
                vh.AddTriangle(inner + 1, inner - 1, inner - 2);
            }
        }

        private static void AddPoint(VertexHelper vh, Vector2 center, Vector2 offset, float radius, Color32 tint) =>
            vh.AddVert(center + offset, tint, offset / (2f * radius) + new Vector2(0.5f, 0.5f));
    }
}
