// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.UI;

namespace Zetori.Hud.Styles.Glass
{
    internal sealed class GlassPane : HudGraphic
    {
        private const int CornerSteps = 8;
        private const int CornerPoints = CornerSteps + 1;
        private const int OutlinePoints = CornerPoints * 4;
        private const int TintSteps = 8;
        private const float TintShare = 0.42f;
        private const float TintCurve = 1.3f;
        private const float Feather = 0.5f;

        private static readonly Vector2[] Directions = BuildDirections();

        private float radius;
        private float edgeWidth = 1f;
        private bool grained;
        private Color top, bottom, edgeTop, edgeBottom;
        private Color tint = Color.clear;

        internal Color Tint
        {
            set
            {
                if (tint == value) return;
                tint = value;
                SetVerticesDirty();
            }
        }

        public override Texture mainTexture => grained ? GlassGrain.Texture : s_WhiteTexture;

        internal static GlassPane AddBody(GameObject target, float radius)
        {
            GlassPane pane = Add(target, radius, GlassColors.BodyTop, GlassColors.BodyBottom, GlassColors.EdgeTop, GlassColors.EdgeBottom);
            pane.grained = true;
            return pane;
        }

        internal static GlassPane AddPlate(GameObject target, float radius) =>
            Add(target, radius, GlassColors.PlateTop, GlassColors.PlateBottom, GlassColors.PlateEdgeTop, GlassColors.PlateEdgeBottom);

        internal static GlassPane AddRing(GameObject target, float radius, float width, Color color)
        {
            GlassPane pane = Add(target, radius, Color.clear, Color.clear, color, color);
            pane.edgeWidth = width;
            return pane;
        }

        private static GlassPane Add(GameObject target, float radius, Color top, Color bottom, Color edgeTop, Color edgeBottom)
        {
            GlassPane pane = target.AddComponent<GlassPane>();
            pane.radius = radius;
            pane.top = top;
            pane.bottom = bottom;
            pane.edgeTop = edgeTop;
            pane.edgeBottom = edgeBottom;
            return pane;
        }

        protected override void BuildMesh(VertexHelper vh, Rect rect)
        {
            if (rect.width <= 1f || rect.height <= 1f) return;
            float corner = Mathf.Min(radius, Mathf.Min(rect.width, rect.height) / 2f);
            if (top.a > 0f || bottom.a > 0f)
            {
                AddBody(vh, rect, corner);
                AddBand(vh, rect, corner, Feather, 0f, -Feather, 1f, false);
            }
            AddBand(vh, rect, corner, Feather, 0f, -Feather, 1f, true);
            AddBand(vh, rect, corner, -Feather, 1f, Feather - edgeWidth, 1f, true);
            AddBand(vh, rect, corner, Feather - edgeWidth, 1f, -Feather - edgeWidth, 0f, true);
        }

        private void AddBody(VertexHelper vh, Rect rect, float corner)
        {
            int first = vh.currentVertCount;
            float left = rect.xMin + corner, right = rect.xMax - corner;
            for (int i = CornerPoints - 1; i >= 0; i--) AddColumn(vh, rect, corner, CornerPoints + i);
            float end = Mathf.Min(right, rect.xMin + rect.width * TintShare);
            if (tint.a > 0f && end > left)
                for (int i = 1; i <= TintSteps; i++)
                {
                    float x = Mathf.Lerp(left, end, i / (float)TintSteps);
                    AddBodyVertex(vh, rect, new Vector2(x, rect.yMax - Feather), 1f);
                    AddBodyVertex(vh, rect, new Vector2(x, rect.yMin + Feather), 1f);
                }
            for (int i = CornerPoints - 1; i >= 0; i--) AddColumn(vh, rect, corner, i);
            for (int i = first; i + 3 < vh.currentVertCount; i += 2)
            {
                vh.AddTriangle(i, i + 2, i + 3);
                vh.AddTriangle(i + 3, i + 1, i);
            }
        }

        private void AddColumn(VertexHelper vh, Rect rect, float corner, int upper)
        {
            Vector2 point = PointAt(rect, corner, upper, -Feather);
            AddBodyVertex(vh, rect, point, 1f);
            AddBodyVertex(vh, rect, new Vector2(point.x, rect.yMin + rect.yMax - point.y), 1f);
        }

        private void AddBand(VertexHelper vh, Rect rect, float corner, float outer, float outerAlpha, float inner, float innerAlpha, bool edge)
        {
            int first = vh.currentVertCount;
            for (int i = 0; i <= OutlinePoints; i++)
            {
                int point = i % OutlinePoints;
                AddBandVertex(vh, rect, PointAt(rect, corner, point, outer), outerAlpha, edge);
                AddBandVertex(vh, rect, PointAt(rect, corner, point, inner), innerAlpha, edge);
            }
            for (int i = first; i + 3 < vh.currentVertCount; i += 2)
            {
                vh.AddTriangle(i, i + 1, i + 3);
                vh.AddTriangle(i + 3, i + 2, i);
            }
        }

        private void AddBandVertex(VertexHelper vh, Rect rect, Vector2 point, float alpha, bool edge)
        {
            if (!edge)
            {
                AddBodyVertex(vh, rect, point, alpha);
                return;
            }
            AddVertex(vh, point, Color.Lerp(edgeBottom, edgeTop, Rise(rect, point)), alpha);
        }

        private void AddBodyVertex(VertexHelper vh, Rect rect, Vector2 point, float alpha)
        {
            Color body = Color.Lerp(bottom, top, Rise(rect, point));
            float along = Mathf.Clamp01((point.x - rect.xMin) / (rect.width * TintShare));
            float strength = tint.a * Mathf.Pow(1f - along, TintCurve);
            Color mixed = Color.Lerp(body, tint, strength);
            mixed.a = body.a + (1f - body.a) * strength;
            AddVertex(vh, point, mixed, alpha);
        }

        private void AddVertex(VertexHelper vh, Vector2 point, Color ink, float alpha)
        {
            ink.a *= alpha;
            vh.AddVert(point, ink * color, point / GlassGrain.Size);
        }

        private static float Rise(Rect rect, Vector2 point) => Mathf.Clamp01((point.y - rect.yMin) / rect.height);

        private static Vector2 PointAt(Rect rect, float corner, int index, float outward)
        {
            int quarter = index / CornerPoints;
            var center = new Vector2(quarter == 0 || quarter == 3 ? rect.xMax - corner : rect.xMin + corner, quarter < 2 ? rect.yMax - corner : rect.yMin + corner);
            return center + Directions[index] * (corner + outward);
        }

        private static Vector2[] BuildDirections()
        {
            var directions = new Vector2[OutlinePoints];
            for (int i = 0; i < directions.Length; i++)
            {
                float angle = (i / CornerPoints + i % CornerPoints / (float)CornerSteps) * Mathf.PI / 2f;
                directions[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            }
            return directions;
        }
    }
}
