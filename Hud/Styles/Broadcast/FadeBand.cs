// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.UI;

namespace Zetori.Hud.Styles.Broadcast
{
    internal sealed class FadeBand : MaskableGraphic
    {
        private BandFade fade = BandFade.OutBothWays;
        private float fadeLength;

        internal BandFade Fade
        {
            get => fade;
            set
            {
                if (fade == value) return;
                fade = value;
                SetVerticesDirty();
            }
        }

        internal float FadeLength
        {
            get => fadeLength;
            set
            {
                if (fadeLength == value) return;
                fadeLength = value;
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
            bool fadesLeft = fade != BandFade.TowardRight;
            bool fadesRight = fade != BandFade.TowardLeft;
            int fadingSides = (fadesLeft ? 1 : 0) + (fadesRight ? 1 : 0);
            float length = Mathf.Min(fadeLength, rect.width / fadingSides);
            float solidLeft = fadesLeft ? rect.xMin + length : rect.xMin;
            float solidRight = fadesRight ? rect.xMax - length : rect.xMax;
            Color32 solid = color;
            Color32 clear = new Color32(solid.r, solid.g, solid.b, 0);
            AddQuad(vh, solidLeft, solidRight, rect.yMin, rect.yMax, solid, solid);
            if (fadesLeft) AddQuad(vh, rect.xMin, solidLeft, rect.yMin, rect.yMax, clear, solid);
            if (fadesRight) AddQuad(vh, solidRight, rect.xMax, rect.yMin, rect.yMax, solid, clear);
        }

        private static void AddQuad(VertexHelper vh, float left, float right, float bottom, float top, Color32 leftColor, Color32 rightColor)
        {
            if (right <= left) return;
            int start = vh.currentVertCount;
            vh.AddVert(new Vector3(left, bottom), leftColor, Vector2.zero);
            vh.AddVert(new Vector3(left, top), leftColor, Vector2.zero);
            vh.AddVert(new Vector3(right, top), rightColor, Vector2.zero);
            vh.AddVert(new Vector3(right, bottom), rightColor, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start + 2, start + 3, start);
        }
    }
}
