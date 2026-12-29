// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Engine.Drawing
{
    internal static class EffectShapes
    {
        private const float SnowballRadius = 0.0555f;
        private const float SnowballDents = 0.09f;
        private const float ChunkDents = 1.5f;

        private static readonly Vector3[] ShardPoints =
        {
            new Vector3(0f, 0.62f, 0f), new Vector3(0f, -0.38f, 0f), new Vector3(0.16f, 0.05f, 0.04f),
            new Vector3(-0.03f, -0.02f, 0.18f), new Vector3(-0.15f, 0.08f, -0.02f), new Vector3(0.02f, 0f, -0.14f)
        };

        private static readonly int[] ShardFaces = { 0, 3, 2, 0, 4, 3, 0, 5, 4, 0, 2, 5, 1, 2, 3, 1, 3, 4, 1, 4, 5, 1, 5, 2 };

        private static Mesh? chunk;
        private static Mesh? shard;
        private static Mesh? box;
        private static Mesh? snowball;
        private static Mesh? tub;
        private static Mesh? pane;

        internal static Mesh Tub => Ready(ref tub, () => Box("Zetori Tub", 0f));

        internal static Mesh Pane => Ready(ref pane, MakePane);

        internal static Mesh Snowball => Ready(ref snowball, () => Lump("Zetori Snowball", 3, SnowballRadius, 2.6f, SnowballDents));

        internal static Mesh Of(EffectShape shape) => shape switch
        {
            EffectShape.Shard => Ready(ref shard, Shard),
            EffectShape.Box => Ready(ref box, () => Box("Zetori Box", 0.5f)),
            _ => Ready(ref chunk, () => Lump("Zetori Chunk", 1, 0.5f, 1.9f, ChunkDents))
        };

        private static Mesh Ready(ref Mesh? kept, Func<Mesh> make)
        {
            if (kept == null) kept = make();
            return kept;
        }

        private static Mesh Lump(string name, int splits, float radius, float detail, float dents)
        {
            float golden = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var points = new List<Vector3>
            {
                new Vector3(-1f, golden, 0f), new Vector3(1f, golden, 0f), new Vector3(-1f, -golden, 0f), new Vector3(1f, -golden, 0f),
                new Vector3(0f, -1f, golden), new Vector3(0f, 1f, golden), new Vector3(0f, -1f, -golden), new Vector3(0f, 1f, -golden),
                new Vector3(golden, 0f, -1f), new Vector3(golden, 0f, 1f), new Vector3(-golden, 0f, -1f), new Vector3(-golden, 0f, 1f)
            };
            var faces = new List<int>
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
            };
            for (int i = 0; i < splits; i++) faces = Split(points, faces);
            for (int i = 0; i < points.Count; i++)
            {
                Vector3 outward = points[i].normalized;
                points[i] = outward * radius * (1f + (Bumps(outward * detail) - 0.5f) * dents);
            }
            var mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(points);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static float Bumps(Vector3 at) =>
            (Mathf.PerlinNoise(at.x + 11.3f, at.y + 7.1f) + Mathf.PerlinNoise(at.y + 3.7f, at.z + 19.9f) + Mathf.PerlinNoise(at.z + 29.1f, at.x + 5.3f)) / 3f;

        private static List<int> Split(List<Vector3> points, List<int> faces)
        {
            var halves = new Dictionary<(int Low, int High), int>();
            var finer = new List<int>(faces.Count * 4);
            for (int i = 0; i < faces.Count; i += 3)
            {
                int a = faces[i];
                int b = faces[i + 1];
                int c = faces[i + 2];
                int ab = Half(points, halves, a, b);
                int bc = Half(points, halves, b, c);
                int ca = Half(points, halves, c, a);
                finer.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
            }
            return finer;
        }

        private static int Half(List<Vector3> points, Dictionary<(int Low, int High), int> halves, int a, int b)
        {
            (int, int) edge = (Math.Min(a, b), Math.Max(a, b));
            if (halves.TryGetValue(edge, out int made)) return made;
            points.Add((points[a].normalized + points[b].normalized) * 0.5f);
            halves[edge] = points.Count - 1;
            return points.Count - 1;
        }

        private static Mesh Shard()
        {
            var mesh = new Mesh { name = "Zetori Shard", hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(ShardFaces.Select(point => ShardPoints[point]).ToList());
            mesh.SetTriangles(Enumerable.Range(0, ShardFaces.Length).ToList(), 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh MakePane()
        {
            var mesh = new Mesh { name = "Zetori Pane", hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(new List<Vector3> { new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f), new Vector3(-0.5f, 1f, 0f), new Vector3(0.5f, 1f, 0f) });
            mesh.SetTriangles(new[] { 0, 2, 1, 1, 2, 3 }, 0);
            mesh.bounds = new Bounds(new Vector3(0f, 0.5f, 0f), new Vector3(2f, 1f, 2f));
            return mesh;
        }

        private static Mesh Box(string name, float sunk)
        {
            var mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(Enumerable.Range(0, 8).Select(corner => new Vector3((corner & 1) - 0.5f, (corner >> 1 & 1) - sunk, (corner >> 2 & 1) - 0.5f)).ToList());
            mesh.SetTriangles(new[] { 0, 2, 1, 1, 2, 3, 4, 5, 6, 5, 7, 6, 0, 1, 4, 1, 5, 4, 2, 6, 3, 3, 6, 7, 0, 4, 2, 2, 4, 6, 1, 3, 5, 3, 7, 5 }, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
