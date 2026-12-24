// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.InGame.Visuals
{
    internal sealed class RoundedMesh
    {
        private const int CornerSteps = 4;
        private const int Points = 4 * (CornerSteps + 1);
        private const float Tolerance = 0.00001f;
        private const float WholeEdge = 0.4999f;

        private static readonly Vector2[] Corners = CreateCorners();
        private static readonly int[] Triangles = CreateTriangles();
        private static readonly Vector3[] Normals = CreateNormals();
        private static readonly Rect WholeUv = new Rect(0f, 0f, 1f, 1f);

        private readonly Vector3[] vertices = new Vector3[Points + 1];
        private readonly Vector2[] uvs = new Vector2[Points + 1];
        private readonly Color[] colors = new Color[Points + 1];
        private Vector2 shownSize = new Vector2(float.NaN, float.NaN);
        private float shownRadius;
        private float shownLower;
        private float shownUpper;
        private Rect shownUv;
        private Color left = Color.white;
        private Color right = Color.white;
        private bool tinted;

        public Mesh Mesh { get; }

        public RoundedMesh()
        {
            Mesh = new Mesh { name = "Zetori Panel Shape" };
            Mesh.MarkDynamic();
            Mesh.vertices = vertices;
            Mesh.normals = Normals;
            Mesh.triangles = Triangles;
        }

        public void Tint(Color leftEdge, Color rightEdge)
        {
            if (tinted && left == leftEdge && right == rightEdge) return;
            tinted = true;
            left = leftEdge;
            right = rightEdge;
            shownSize = new Vector2(float.NaN, float.NaN);
        }

        public void Shape(Vector2 size, float radius) => Shape(size, radius, -0.5f, 0.5f, WholeUv);

        public void Shape(Vector2 size, float radius, float lower, float upper, Rect uv)
        {
            if (Same(size.x, shownSize.x) && Same(size.y, shownSize.y) && Same(radius, shownRadius) && Same(lower, shownLower) && Same(upper, shownUpper) && uv == shownUv) return;
            shownSize = size;
            shownRadius = radius;
            shownLower = lower;
            shownUpper = upper;
            shownUv = uv;
            float bottom = lower * size.y;
            float top = upper * size.y;
            float half = size.x * 0.5f;
            float round = Mathf.Max(0f, Mathf.Min(radius, Mathf.Min(half, (top - bottom) * 0.5f)));
            float roundTop = upper >= WholeEdge ? round : 0f;
            float roundBottom = lower <= -WholeEdge ? round : 0f;
            for (int i = 0; i < Points; i++)
            {
                int corner = i / (CornerSteps + 1);
                bool right = corner is 0 or 3;
                bool upperCorner = corner < 2;
                float bend = upperCorner ? roundTop : roundBottom;
                Set(i, new Vector2((right ? half - bend : bend - half) + Corners[i].x * bend, (upperCorner ? top - bend : bottom + bend) + Corners[i].y * bend), size, uv);
            }
            Set(Points, new Vector2(0f, (bottom + top) * 0.5f), size, uv);
            Mesh.vertices = vertices;
            Mesh.uv = uvs;
            if (tinted) Mesh.colors = colors;
            Mesh.RecalculateBounds();
        }

        private void Set(int index, Vector2 point, Vector2 size, Rect uv)
        {
            vertices[index] = point;
            float across = point.x / Mathf.Max(size.x, Tolerance) + 0.5f;
            colors[index] = Color.Lerp(left, right, across);
            uvs[index] = new Vector2(uv.x + across * uv.width, uv.y + (point.y / Mathf.Max(size.y, Tolerance) + 0.5f) * uv.height);
        }

        private static bool Same(float a, float b) => Mathf.Abs(a - b) < Tolerance;

        private static Vector2[] CreateCorners()
        {
            var corners = new Vector2[Points];
            for (int i = 0; i < Points; i++)
            {
                float angle = (i / (CornerSteps + 1) + i % (CornerSteps + 1) / (float)CornerSteps) * Mathf.PI * 0.5f;
                corners[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            }
            return corners;
        }

        private static int[] CreateTriangles()
        {
            var triangles = new int[Points * 3];
            for (int i = 0; i < Points; i++)
            {
                triangles[i * 3] = Points;
                triangles[i * 3 + 1] = (i + 1) % Points;
                triangles[i * 3 + 2] = i;
            }
            return triangles;
        }

        private static Vector3[] CreateNormals()
        {
            var normals = new Vector3[Points + 1];
            for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.back;
            return normals;
        }
    }
}
