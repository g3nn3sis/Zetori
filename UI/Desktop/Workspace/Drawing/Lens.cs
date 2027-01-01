// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Workspace.Drawing
{
    internal sealed class Lens : IDisposable
    {
        private const int EdgeSteps = 9;
        private const int Lines = (EdgeSteps + 1) * 2;
        private readonly Vector3[] vertices = new Vector3[Lines * Lines];
        private readonly Vector2[] coordinates = new Vector2[Lines * Lines];
        private readonly float[] columns = new float[Lines], rows = new float[Lines];
        private Mesh? mesh;
        private (int, int, float, float, float) shape;

        internal Mesh Shape(int width, int height, float radius, float band, float strength)
        {
            var next = (width, height, radius, band, strength);
            if (mesh != null && shape == next) return mesh;
            shape = next;
            Spread(columns, width, Mathf.Max(radius, band));
            Spread(rows, height, Mathf.Max(radius, band));
            int index = 0;
            for (int row = 0; row < Lines; row++)
            {
                for (int column = 0; column < Lines; column++, index++)
                {
                    float x = columns[column], y = rows[row];
                    var (u, v) = EffectMath.Bend(x, y, width, height, radius, band, strength);
                    vertices[index] = new Vector3(x / width, y / height, 0);
                    coordinates[index] = new Vector2(u / width, v / height);
                }
            }
            bool created = mesh == null;
            if (created)
            {
                mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };
                mesh.MarkDynamic();
            }
            mesh!.vertices = vertices;
            mesh.uv = coordinates;
            if (created) Connect(mesh);
            return mesh;
        }

        private static void Spread(float[] lines, float length, float edge)
        {
            edge = Mathf.Min(edge, length * 0.5f);
            for (int i = 0; i <= EdgeSteps; i++)
            {
                float offset = edge * i / EdgeSteps;
                lines[i] = offset;
                lines[lines.Length - 1 - i] = length - offset;
            }
        }

        private static void Connect(Mesh mesh)
        {
            var colors = new Color32[mesh.vertexCount];
            for (int i = 0; i < colors.Length; i++) colors[i] = new Color32(255, 255, 255, 255);
            mesh.colors32 = colors;
            const int cells = Lines - 1;
            var triangles = new int[cells * cells * 6];
            int next = 0;
            for (int row = 0; row < cells; row++)
            {
                for (int column = 0; column < cells; column++)
                {
                    int corner = row * Lines + column;
                    triangles[next++] = corner;
                    triangles[next++] = corner + Lines;
                    triangles[next++] = corner + 1;
                    triangles[next++] = corner + 1;
                    triangles[next++] = corner + Lines;
                    triangles[next++] = corner + Lines + 1;
                }
            }
            mesh.SetTriangles(triangles, 0, false);
        }

        public void Dispose()
        {
            if (mesh is not null && mesh != null) UnityEngine.Object.Destroy(mesh);
            mesh = null;
        }
    }
}
