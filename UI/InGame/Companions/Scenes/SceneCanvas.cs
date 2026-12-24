// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Rendering;
using Zetori.UI.InGame.Visuals;

namespace Zetori.UI.InGame.Companions.Scenes
{
    internal sealed class SceneCanvas : ISceneBrush
    {
        private const int PaletteWidth = 32;
        private const int PaletteHeight = 16;
        private const int PaletteSize = PaletteWidth * PaletteHeight;
        private const int DiscSides = 20;
        private const float PopOut = 0.034f;
        private const float BackdropDepth = 0.0002f;
        private const string TextureKeyword = "_USE_TEXTURE";

        private static readonly int BaseMapProperty = Shader.PropertyToID("_BaseMap");

        private readonly GameObject sceneObject;
        private readonly Mesh mesh;
        private readonly Texture2D palette;
        private readonly InGameImage backdrop;
        private readonly Transform parent;
        private readonly Color32[] colors = new Color32[PaletteSize];
        private readonly List<Vector3> vertices = new List<Vector3>(4096);
        private readonly List<Vector3> normals = new List<Vector3>(4096);
        private readonly List<Vector2> uvs = new List<Vector2>(4096);
        private readonly List<int> triangles = new List<int>(12288);
        private readonly Vector2[] circle = new Vector2[DiscSides];
        private int shapes;

        internal SceneCanvas(InGameModel model)
        {
            parent = model.Content;
            for (int i = 0; i < DiscSides; i++)
            {
                float angle = i * 2f * Mathf.PI / DiscSides;
                circle[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 0.5f;
            }
            mesh = new Mesh { name = "Zetori Side Panel Scene", indexFormat = IndexFormat.UInt32 };
            mesh.MarkDynamic();
            model.Adopt(mesh);
            palette = new Texture2D(PaletteWidth, PaletteHeight, TextureFormat.ARGB32, false) { name = "Zetori Side Panel Palette", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            Material material = model.CreateMaterial(Color.white);
            material.EnableKeyword(TextureKeyword);
            material.SetTexture(BaseMapProperty, palette);
            sceneObject = SurfaceDrawing.Place(model, "scene", parent, Vector3.zero, mesh, material).gameObject;
            sceneObject.SetActive(false);
            backdrop = new InGameImage(parent, model.CreateQuad(), model.CreateMaterial(Color.white));
            model.Register(backdrop.Renderer);
        }

        internal void Begin()
        {
            shapes = 0;
            vertices.Clear();
            normals.Clear();
            uvs.Clear();
            triangles.Clear();
        }

        internal void End()
        {
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            palette.SetPixels32(colors);
            palette.Apply(false);
        }

        internal void Place(Vector2 center, float width)
        {
            float half = width * 0.5f;
            Transform placed = sceneObject.transform;
            placed.localPosition = new Vector3(center.x, center.y, InGameMetrics.QuadDepth);
            placed.localScale = new Vector3(half, half, PopOut);
            if (!sceneObject.activeSelf) sceneObject.SetActive(true);
        }

        internal void ShowBackdrop(Texture picture, Rect uv, Vector2 center, Vector2 size)
        {
            backdrop.BeginFrame(parent, InGameClip.None, InGamePose.Identity);
            backdrop.Show(picture, center, size, InGameMetrics.QuadDepth + BackdropDepth, uv, size.x / size.y);
        }

        internal void HideBackdrop() => backdrop.Hide();

        internal void Hide()
        {
            if (sceneObject.activeSelf) sceneObject.SetActive(false);
            backdrop.Hide();
        }

        public void Disc(float x, float y, float depth, float width, float height, SceneColor color)
        {
            int center = Add(new Vector3(x, y, -depth), color);
            Vector2 uv = uvs[center];
            for (int i = 0; i < DiscSides; i++)
            {
                AddVertex(new Vector3(x + circle[i].x * width, y + circle[i].y * height, -depth), uv);
                triangles.Add(center);
                triangles.Add(center + 1 + (i + 1) % DiscSides);
                triangles.Add(center + 1 + i);
            }
        }

        public void Bar(float x, float y, float depth, float width, float height, float degrees, SceneColor color)
        {
            float angle = degrees * Mathf.Deg2Rad;
            var across = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * (width * 0.5f);
            var up = new Vector3(-Mathf.Sin(angle), Mathf.Cos(angle)) * (height * 0.5f);
            var center = new Vector3(x, y, -depth);
            int first = Add(center - across - up, color);
            Vector2 uv = uvs[first];
            AddVertex(center + across - up, uv);
            AddVertex(center + across + up, uv);
            AddVertex(center - across + up, uv);
            AddTriangle(first, first + 3, first + 2);
            AddTriangle(first, first + 2, first + 1);
        }

        public void Peak(float x, float y, float depth, float width, float height, SceneColor color)
        {
            int first = Add(new Vector3(x - width * 0.5f, y, -depth), color);
            Vector2 uv = uvs[first];
            AddVertex(new Vector3(x + width * 0.5f, y, -depth), uv);
            AddVertex(new Vector3(x + width * 0.12f, y + height * 0.86f, -depth), uv);
            AddVertex(new Vector3(x, y + height, -depth), uv);
            AddVertex(new Vector3(x - width * 0.16f, y + height * 0.72f, -depth), uv);
            AddTriangle(first, first + 2, first + 1);
            AddTriangle(first, first + 3, first + 2);
            AddTriangle(first, first + 4, first + 3);
        }

        private int Add(Vector3 position, SceneColor color)
        {
            int slot = Mathf.Min(shapes++, PaletteSize - 1);
            colors[slot] = new Color(color.R, color.G, color.B);
            return AddVertex(position, new Vector2((slot % PaletteWidth + 0.5f) / PaletteWidth, (slot / PaletteWidth + 0.5f) / PaletteHeight));
        }

        private int AddVertex(Vector3 position, Vector2 uv)
        {
            vertices.Add(position);
            normals.Add(Vector3.back);
            uvs.Add(uv);
            return vertices.Count - 1;
        }

        private void AddTriangle(int a, int b, int c)
        {
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
        }

        internal void Dispose()
        {
            if (palette != null) UnityEngine.Object.Destroy(palette);
        }
    }
}
