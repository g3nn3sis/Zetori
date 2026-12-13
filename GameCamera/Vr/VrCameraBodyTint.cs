// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Shared.Assets;
using Zetori.UI.Gradients;

namespace Zetori.GameCamera.Vr
{
    internal sealed class VrCameraBodyTint : IDisposable
    {
        private const float CoverageTolerance = -0.001f;
        private const float MinimumArea = 1e-9f;

        private static readonly Vector2 CenterPosition = new Vector2(0.5f, 0.5f);

        private readonly Texture2D texture;
        private readonly ModelPart body;
        private readonly VrCameraProjection projection;
        private readonly Color32[] bakedPixels;
        private readonly Color32[] tintedPixels;
        private readonly Color32[] ramp = new Color32[PanelGradient.RampLength];
        private int[]? accentPixels;
        private Vector2[]? accentPositions;
        private byte[] rampIndices = Array.Empty<byte>();
        private GradientDirection? indexedDirection;
        private VrCameraBodyUpload? gradientUpload;

        internal VrCameraBodyTint(Texture2D texture, ModelPart body, VrCameraProjection projection)
        {
            this.texture = texture;
            this.body = body;
            this.projection = projection;
            bakedPixels = texture.GetPixels32();
            tintedPixels = (Color32[])bakedPixels.Clone();
        }

        internal void Apply(Color32 accent)
        {
            for (int i = 0; i < bakedPixels.Length; i++) tintedPixels[i] = Recolor(bakedPixels[i], accent);
            texture.SetPixels32(tintedPixels);
            texture.Apply(true);
        }

        internal void ApplyGradient()
        {
            int[] pixels = accentPixels ??= FindAccentPixels();
            IndexRamp(pixels);
            PanelGradient.FillRamp(ramp);
            for (int i = 0; i < pixels.Length; i++)
            {
                int pixel = pixels[i];
                tintedPixels[pixel] = Recolor(bakedPixels[pixel], ramp[rampIndices[i]]);
            }
            gradientUpload ??= new VrCameraBodyUpload(texture, pixels);
            gradientUpload.Upload(tintedPixels);
        }

        private void IndexRamp(int[] pixels)
        {
            GradientDirection direction = PanelGradient.Direction;
            if (indexedDirection == direction) return;
            indexedDirection = direction;
            Vector2[] positions = accentPositions ??= AccentPositions(pixels);
            if (rampIndices.Length != pixels.Length) rampIndices = new byte[pixels.Length];
            for (int i = 0; i < pixels.Length; i++) rampIndices[i] = PanelGradient.RampIndex(positions[i].x, positions[i].y);
        }

        private int[] FindAccentPixels()
        {
            var found = new List<int>();
            for (int i = 0; i < bakedPixels.Length; i++)
            {
                Color32 baked = bakedPixels[i];
                if (baked.r > Mathf.Max(baked.g, baked.b)) found.Add(i);
            }
            return found.ToArray();
        }

        private Vector2[] AccentPositions(int[] pixels)
        {
            Vector2[] map = BakePositions();
            var positions = new Vector2[pixels.Length];
            for (int i = 0; i < pixels.Length; i++) positions[i] = map[pixels[i]];
            return positions;
        }

        private Vector2[] BakePositions()
        {
            var map = new Vector2[bakedPixels.Length];
            for (int i = 0; i < map.Length; i++) map[i] = CenterPosition;
            Mesh mesh = body.Mesh;
            Vector3[] vertices = mesh.vertices;
            Vector2[] uvs = mesh.uv;
            int[] triangles = mesh.triangles;
            for (int i = 0; i + 2 < triangles.Length; i += 3)
                RasterizeTriangle(map, vertices, uvs, triangles[i], triangles[i + 1], triangles[i + 2]);
            return map;
        }

        private void RasterizeTriangle(Vector2[] map, Vector3[] vertices, Vector2[] uvs, int ia, int ib, int ic)
        {
            int width = texture.width;
            int height = texture.height;
            Vector2 a = new Vector2(uvs[ia].x * width, uvs[ia].y * height);
            Vector2 b = new Vector2(uvs[ib].x * width, uvs[ib].y * height);
            Vector2 c = new Vector2(uvs[ic].x * width, uvs[ic].y * height);
            Vector2 ab = b - a;
            Vector2 ac = c - a;
            float area = Cross(ab, ac);
            if (Mathf.Abs(area) < MinimumArea) return;
            int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))));
            int maxX = Mathf.Min(width - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))));
            int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y))));
            int maxY = Mathf.Min(height - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))));
            Vector3 pivot = body.Pivot;
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Vector2 offset = new Vector2(x + 0.5f, y + 0.5f) - a;
                    float weightB = Cross(offset, ac) / area;
                    float weightC = Cross(ab, offset) / area;
                    float weightA = 1f - weightB - weightC;
                    if (weightA < CoverageTolerance || weightB < CoverageTolerance || weightC < CoverageTolerance) continue;
                    Vector3 local = pivot + vertices[ia] * weightA + vertices[ib] * weightB + vertices[ic] * weightC;
                    map[y * width + x] = projection.Position(local);
                }
            }
        }

        private static float Cross(Vector2 first, Vector2 second) => first.x * second.y - first.y * second.x;

        private static Color32 Recolor(Color32 baked, Color32 accent)
        {
            int rest = baked.g > baked.b ? baked.g : baked.b;
            int excess = baked.r - rest;
            if (excess <= 0) return baked;
            return new Color32(
                (byte)(rest + Scale(accent.r, excess, byte.MaxValue)),
                (byte)(Scale(baked.g, rest, baked.r) + Scale(accent.g, excess, byte.MaxValue)),
                (byte)(Scale(baked.b, rest, baked.r) + Scale(accent.b, excess, byte.MaxValue)),
                baked.a);
        }

        private static int Scale(int value, int numerator, int denominator) => (value * numerator + denominator / 2) / denominator;

        public void Dispose() => gradientUpload?.Dispose();
    }
}
