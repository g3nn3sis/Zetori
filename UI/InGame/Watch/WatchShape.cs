// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.InGame.Watch
{
    internal static class WatchShape
    {
        private const int Segments = 6;
        private const int Perimeter = 4 * (Segments + 1);

        internal static Mesh Case(float width, float height, float radius, float depth)
        {
            var points = new Vector3[2 * Perimeter + 2];
            var indices = new int[Perimeter * 12];
            points[1] = Vector3.forward * depth;
            for (int i = 0; i < Perimeter; i++)
            {
                int corner = i / (Segments + 1);
                float angle = (corner + i % (Segments + 1) / (float)Segments) * Mathf.PI * 0.5f;
                float x = (width * 0.5f - radius) * (corner == 0 || corner == 3 ? 1 : -1);
                float y = (height * 0.5f - radius) * (corner < 2 ? 1 : -1);
                int front = 2 + i * 2;
                int next = 2 + ((i + 1) % Perimeter) * 2;
                points[front] = new Vector3(x + radius * Mathf.Cos(angle), y + radius * Mathf.Sin(angle), 0f);
                points[front + 1] = points[front] + points[1];
                int index = i * 12;
                Triangle(indices, index, 0, next, front);
                Triangle(indices, index + 3, 1, front + 1, next + 1);
                Triangle(indices, index + 6, front, next, next + 1);
                Triangle(indices, index + 9, front, next + 1, front + 1);
            }
            var mesh = new Mesh { name = "Watch case", vertices = points, triangles = indices };
            mesh.RecalculateNormals();
            return mesh;
        }

        private static void Triangle(int[] indices, int offset, int a, int b, int c)
        {
            indices[offset] = a;
            indices[offset + 1] = b;
            indices[offset + 2] = c;
        }
    }
}
