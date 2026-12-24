// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.InGame.Visuals;

namespace Zetori.UI.InGame.Companions
{
    internal sealed class CompanionPlate
    {
        private const int CornerSteps = 6;
        private const int Points = 4 * (CornerSteps + 1);
        private const float CornerRadius = 0.016f;
        private const float RimWidth = 0.0042f;
        private const float RimDepth = InGameMetrics.FaceDepth - 0.0004f;
        private const float BackDepth = 0.002f;
        private const float LeastChange = 0.0002f;

        private static readonly Color BodyColor = new Color(0.12f, 0.12f, 0.14f);

        private readonly Mesh face;
        private readonly Mesh rim;
        private readonly Mesh body;
        private readonly Renderer rimRenderer;
        private readonly Vector3[] faceVertices = new Vector3[Points + 1];
        private readonly Vector2[] faceUvs = new Vector2[Points + 1];
        private readonly Vector3[] rimVertices = new Vector3[Points * 2];
        private readonly Vector2[] rimUvs = new Vector2[Points * 2];
        private readonly Vector3[] bodyVertices = new Vector3[Points * 3 + 1];
        private Vector2 shape;

        internal CompanionPlate(InGameModel model)
        {
            face = Create(model, "Zetori Side Panel Face", faceVertices, Facing(faceVertices.Length), Fan(0, Points, false));
            rim = Create(model, "Zetori Side Panel Rim", rimVertices, Facing(rimVertices.Length), Ring(0, Points));
            body = Create(model, "Zetori Side Panel Body", bodyVertices, BodyNormals(), BodyTriangles());
            SurfaceDrawing.Place(model, "face", model.Content, Vector3.zero, face, model.CreateMaterial(InGameModel.FaceColor));
            SurfaceDrawing.Place(model, "body", model.Content, Vector3.zero, body, model.CreateMaterial(BodyColor));
            rimRenderer = SurfaceDrawing.Place(model, "rim", model.Content, Vector3.zero, rim, model.CreateMaterial(Color.white));
        }

        internal void Paint(Material? material)
        {
            if (material != null && rimRenderer.sharedMaterial != material) rimRenderer.sharedMaterial = material;
        }

        internal void Resize(Vector2 size)
        {
            if (Mathf.Abs(size.x - shape.x) < LeastChange && Mathf.Abs(size.y - shape.y) < LeastChange) return;
            shape = size;
            Vector2 half = size * 0.5f;
            faceVertices[Points] = new Vector3(0f, 0f, InGameMetrics.FaceDepth);
            faceUvs[Points] = Vector2.one * 0.5f;
            bodyVertices[Points * 3] = new Vector3(0f, 0f, BackDepth);
            for (int i = 0; i < Points; i++)
            {
                Vector2 outer = Outline(i, half, CornerRadius);
                Vector2 inner = Outline(i, half - Vector2.one * RimWidth, CornerRadius - RimWidth);
                faceVertices[i] = new Vector3(inner.x, inner.y, InGameMetrics.FaceDepth);
                faceUvs[i] = Within(inner, size);
                rimVertices[i] = new Vector3(outer.x, outer.y, RimDepth);
                rimVertices[Points + i] = new Vector3(inner.x, inner.y, RimDepth);
                rimUvs[i] = Within(outer, size);
                rimUvs[Points + i] = Within(inner, size);
                bodyVertices[i] = new Vector3(outer.x, outer.y, RimDepth);
                bodyVertices[Points + i] = bodyVertices[Points * 2 + i] = new Vector3(outer.x, outer.y, BackDepth);
            }
            Apply(face, faceVertices, faceUvs);
            Apply(rim, rimVertices, rimUvs);
            Apply(body, bodyVertices, null);
        }

        private static Vector2 Outline(int index, Vector2 half, float radius)
        {
            int corner = index / (CornerSteps + 1);
            float angle = (corner + index % (CornerSteps + 1) / (float)CornerSteps) * Mathf.PI * 0.5f;
            var center = new Vector2(corner is 0 or 3 ? half.x - radius : radius - half.x, corner < 2 ? half.y - radius : radius - half.y);
            return center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }

        private static Vector2 Within(Vector2 point, Vector2 size) => new Vector2(point.x / size.x + 0.5f, point.y / size.y + 0.5f);

        private static void Apply(Mesh mesh, Vector3[] vertices, Vector2[]? uvs)
        {
            mesh.vertices = vertices;
            if (uvs != null) mesh.uv = uvs;
            mesh.RecalculateBounds();
        }

        private static Mesh Create(InGameModel model, string name, Vector3[] vertices, Vector3[] normals, int[] triangles)
        {
            var mesh = new Mesh { name = name };
            mesh.MarkDynamic();
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.triangles = triangles;
            model.Adopt(mesh);
            return mesh;
        }

        private static Vector3[] Facing(int count)
        {
            var normals = new Vector3[count];
            for (int i = 0; i < count; i++) normals[i] = Vector3.back;
            return normals;
        }

        private static Vector3[] BodyNormals()
        {
            var normals = new Vector3[Points * 3 + 1];
            for (int i = 0; i < Points; i++)
            {
                Vector2 outward = (Outline(i, Vector2.one, 1f)).normalized;
                normals[i] = normals[Points + i] = outward;
                normals[Points * 2 + i] = Vector3.forward;
            }
            normals[Points * 3] = Vector3.forward;
            return normals;
        }

        private static int[] BodyTriangles()
        {
            var triangles = new List<int>();
            for (int i = 0; i < Points; i++)
            {
                int next = (i + 1) % Points;
                triangles.AddRange(new[] { i, next, Points + i, next, Points + next, Points + i });
            }
            triangles.AddRange(Fan(Points * 2, Points * 3, true));
            return triangles.ToArray();
        }

        private static int[] Fan(int first, int center, bool fromBehind)
        {
            var triangles = new int[Points * 3];
            for (int i = 0; i < Points; i++)
            {
                int next = first + (i + 1) % Points;
                triangles[i * 3] = center;
                triangles[i * 3 + 1] = fromBehind ? first + i : next;
                triangles[i * 3 + 2] = fromBehind ? next : first + i;
            }
            return triangles;
        }

        private static int[] Ring(int outer, int inner)
        {
            var triangles = new int[Points * 6];
            for (int i = 0; i < Points; i++)
            {
                int next = (i + 1) % Points;
                int start = i * 6;
                triangles[start] = inner + i;
                triangles[start + 1] = outer + next;
                triangles[start + 2] = outer + i;
                triangles[start + 3] = inner + i;
                triangles[start + 4] = inner + next;
                triangles[start + 5] = outer + next;
            }
            return triangles;
        }
    }
}
