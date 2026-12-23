// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Icons
{
    internal static class SvgIcon
    {
        public static IconGraphic Parse(string svg) => SvgReader.Read(svg);

        public static Texture2D? CreateTexture(IconGraphic graphic, string name, int size,
            Func<float, float, Color>? tint = null)
        {
            if (graphic == null || size < 1) return null;
            float[] mask = IconRasterizer.Coverage(graphic, size);
            var pixels = new Color[mask.Length];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Color color = tint?.Invoke((x + 0.5f) / size, (y + 0.5f) / size) ?? Color.white;
                    color.a *= mask[y * size + x];
                    pixels[(size - 1 - y) * size + x] = color;
                }
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            try
            {
                texture.name = name;
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.SetPixels(pixels);
                texture.Apply(false, false);
                return texture;
            }
            catch
            {
                UnityEngine.Object.Destroy(texture);
                throw;
            }
        }

        public static Mesh? CreateMesh(IconGraphic graphic, string name)
        {
            if (graphic == null) return null;
            var data = IconTessellator.Tessellate(graphic);
            var vertices = new Vector3[data.VertexCount];
            var uv = new Vector2[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                Point point = data.MeshPoint(i);
                vertices[i] = new Vector3((float)point.X, (float)point.Y, 0);
                uv[i] = new Vector2((float)data[i].X, 1 - (float)data[i].Y);
            }
            var mesh = new Mesh();
            try
            {
                mesh.name = name;
                if (vertices.Length > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.vertices = vertices;
                mesh.uv = uv;
                mesh.triangles = data.Triangles;
                mesh.RecalculateNormals();
                return mesh;
            }
            catch
            {
                UnityEngine.Object.Destroy(mesh);
                throw;
            }
        }
    }
}
