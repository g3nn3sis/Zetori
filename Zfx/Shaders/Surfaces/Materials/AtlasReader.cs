// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace Zetori.Zfx.Shaders.Surfaces.Materials
{
    internal sealed class AtlasReader : IDisposable
    {
        private const string Prefix = "TexArrayAtlas_";
        private const int SmallestSide = 32;
        private const int TallestTarget = 16384;
        private const int SlicesPerFrame = 60;

        private static readonly int Source = Shader.PropertyToID("_ZfxPrintSource");
        private static readonly int Level = Shader.PropertyToID("_ZfxPrintLevel");

        private readonly SurfaceCatalogue catalogue;
        private readonly Material material;
        private readonly KindTable table = new KindTable();
        private readonly List<PrintedAtlas> atlases = new List<PrintedAtlas>();
        private readonly HashSet<AtlasShape> shared = new HashSet<AtlasShape>();
        private readonly Vector4[] shapes = new Vector4[KindTable.Rows];
        private Texture2D? kinds;
        private Texture2D? masks;
        private bool stale = true;

        internal AtlasReader(Shader print, SurfaceCatalogue catalogue)
        {
            this.catalogue = catalogue;
            material = new Material(print) { hideFlags = HideFlags.HideAndDontSave };
        }

        internal Texture? Table => kinds;

        internal Texture? Masks => masks;

        internal Vector4[] Shapes => shapes;

        internal int Count => kinds != null ? table.Shapes.Count : 0;

        internal void Refresh() => stale = true;

        internal void Tick()
        {
            if (stale)
            {
                stale = false;
                DropUnloaded();
                FindLoaded();
                BlockShared();
            }
            int left = SlicesPerFrame;
            foreach (PrintedAtlas atlas in atlases)
            {
                if (atlas.IsFinished) continue;
                left -= Advance(atlas, left);
                if (left <= 0) return;
            }
        }

        private int Advance(PrintedAtlas atlas, int most)
        {
            int read = atlas.Match(catalogue, most);
            if (!atlas.IsFinished || shared.Contains(atlas.Shape)) return read;
            table.Set(atlas.Shape, atlas.Slices);
            Upload();
            return read;
        }

        private void DropUnloaded()
        {
            for (int i = atlases.Count - 1; i >= 0; i--)
            {
                if (atlases[i].IsAlive) continue;
                table.Remove(atlases[i].Shape);
                atlases.RemoveAt(i);
            }
        }

        private void FindLoaded()
        {
            foreach (Texture2DArray texture in Resources.FindObjectsOfTypeAll<Texture2DArray>())
                if (CanPrint(texture) && !IsKnown(texture)) atlases.Add(Print(texture));
        }

        private static bool CanPrint(Texture2DArray texture) =>
            texture.name.StartsWith(Prefix, StringComparison.Ordinal) && texture.width == texture.height && texture.width >= SmallestSide
                && texture.mipmapCount > 1 && texture.depth * SlicePrint.Side <= TallestTarget;

        private bool IsKnown(Texture2DArray texture)
        {
            foreach (PrintedAtlas atlas in atlases)
                if (atlas.Is(texture)) return true;
            return false;
        }

        private void BlockShared()
        {
            foreach (AtlasShape shape in shared) table.Remove(shape);
            shared.Clear();
            for (int i = 0; i < atlases.Count; i++)
                for (int j = i + 1; j < atlases.Count; j++)
                    if (atlases[i].Shape.Equals(atlases[j].Shape) && atlases[i].Name != atlases[j].Name) shared.Add(atlases[i].Shape);
            foreach (AtlasShape shape in shared) table.Block(shape);
            foreach (PrintedAtlas atlas in atlases)
                if (atlas.IsFinished && !shared.Contains(atlas.Shape)) table.Set(atlas.Shape, atlas.Slices);
            Upload();
        }

        private PrintedAtlas Print(Texture2DArray texture)
        {
            RenderTexture target = RenderTexture.GetTemporary(new RenderTextureDescriptor(SlicePrint.Side, texture.depth * SlicePrint.Side, GraphicsFormat.R8G8B8A8_SRGB, 0));
            using var commands = new CommandBuffer { name = "ZFX Print" };
            material.SetTexture(Source, texture);
            material.SetInteger(Level, Mathf.RoundToInt(Mathf.Log((float)texture.width / SlicePrint.Side, 2f)));
            commands.SetRenderTarget(target);
            commands.DrawProcedural(Matrix4x4.identity, material, 0, MeshTopology.Triangles, 3);
            Graphics.ExecuteCommandBuffer(commands);
            AsyncGPUReadbackRequest request = AsyncGPUReadback.Request(target, 0, GraphicsFormat.R8G8B8A8_SRGB);
            RenderTexture.ReleaseTemporary(target);
            return new PrintedAtlas(texture, request);
        }

        private void Upload()
        {
            kinds ??= Create(KindTable.Columns, KindTable.Rows, TextureFormat.RGBA32);
            masks ??= Create(SurfaceEntry.MaskSide, SurfaceEntry.MaskSide * KindTable.Masks, TextureFormat.R8);
            kinds.LoadRawTextureData(table.Pixels);
            kinds.Apply(false);
            masks.LoadRawTextureData(table.MaskPixels);
            masks.Apply(false);
            for (int i = 0; i < shapes.Length; i++)
                shapes[i] = i < table.Shapes.Count ? new Vector4(table.Shapes[i].Width, table.Shapes[i].Slices, 0f, 0f) : Vector4.zero;
        }

        private static Texture2D Create(int width, int height, TextureFormat format) => new Texture2D(width, height, format, false, true)
        {
            name = "_Zetori Surface Kinds",
            hideFlags = HideFlags.HideAndDontSave,
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        public void Dispose()
        {
            CoreUtils.Destroy(material);
            CoreUtils.Destroy(kinds);
            CoreUtils.Destroy(masks);
        }
    }
}
