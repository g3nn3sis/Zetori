// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Icons
{
    internal static class SvgIcon
    {
        public static IconGraphic Parse(string svg) => SvgReader.Read(svg);

        public static Texture2D? CreateTexture(IconGraphic graphic, string name, int size, Func<float, float, Color>? tint = null)
        {
            if (graphic == null || size <= 0) return null;
            float[] coverage = IconRasterizer.Coverage(graphic, size);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                int sourceRow = (size - 1 - y) * size;
                float v = (size - 1 - y + 0.5f) / size;
                for (int x = 0; x < size; x++)
                {
                    Color32 color = tint == null ? new Color32(255, 255, 255, 255) : (Color32)tint((x + 0.5f) / size, v);
                    color.a = (byte)Mathf.RoundToInt(coverage[sourceRow + x] * 255f);
                    pixels[y * size + x] = color;
                }
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = $"_Zetori Icon {name} {size}",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        public static Mesh? CreateMesh(IconGraphic graphic, string name)
        {
            if (graphic == null) return null;
            IconGeometry geometry = IconTessellator.Tessellate(graphic);
            var vertices = new Vector3[geometry.VertexCount];
            var normals = new Vector3[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = new Vector3(geometry.Vertices[i * 2], geometry.Vertices[i * 2 + 1], 0f);
                normals[i] = Vector3.back;
            }
            var mesh = new Mesh
            {
                name = $"_Zetori Icon {name}",
                vertices = vertices,
                normals = normals,
                triangles = geometry.Triangles
            };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
