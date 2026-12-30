// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using Zetori.Base;

namespace Zetori.Zfx.Shaders.Surfaces.Materials
{
    internal sealed class AtlasReader : IDisposable
    {
        private const string Prefix = "TexArrayAtlas_";
        private const int SmallestSide = 32;
        private const int TallestTarget = 16384;
        private const int SlicesPerFrame = 60;
        private const int MostAttempts = 3;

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
        private int attempts;

        internal AtlasReader(Shader print, SurfaceCatalogue catalogue)
        {
            this.catalogue = catalogue;
            material = new Material(print) { hideFlags = HideFlags.HideAndDontSave };
        }

        internal Texture? Table => kinds;

        internal Texture? Masks => masks;

        internal Vector4[] Shapes => shapes;

        internal int Count => kinds != null ? table.Shapes.Count : 0;

        internal void Refresh()
        {
            stale = true;
            attempts = 0;
        }

        internal void Tick()
        {
            if (stale) FindAtlases();
            int left = SlicesPerFrame;
            foreach (PrintedAtlas atlas in atlases)
            {
                if (atlas.Matcher.HasFailed) RetryLater(atlas);
                else if (!atlas.Matcher.IsFinished) left -= Advance(atlas, left);
            }
        }

        private void RetryLater(PrintedAtlas atlas)
        {
            if (attempts < MostAttempts) stale = true;
            else Log.WarningOnce($"zfx-surfaces-{atlas.Name}", $"The surfaces in {atlas.Name} could not be read, so ZFX leaves them as they are.");
        }

        private int Advance(PrintedAtlas atlas, int most)
        {
            int read = atlas.Matcher.Match(catalogue, most);
            if (!atlas.Matcher.IsFinished || shared.Contains(atlas.Shape)) return read;
            table.Set(atlas.Shape, atlas.Matcher.Slices);
            Upload();
            return read;
        }

        private void FindAtlases()
        {
            stale = false;
            attempts++;
            Texture2DArray[] loaded = Resources.FindObjectsOfTypeAll<Texture2DArray>();
            DropGone(loaded);
            foreach (Texture2DArray texture in loaded)
                if (CanPrint(texture) && !atlases.Exists(atlas => atlas.Id == texture.GetInstanceID())) atlases.Add(Print(texture));
            BlockShared(loaded);
        }

        private void DropGone(Texture2DArray[] loaded)
        {
            var present = new HashSet<int>(loaded.Select(texture => texture.GetInstanceID()));
            for (int i = atlases.Count - 1; i >= 0; i--)
            {
                if (present.Contains(atlases[i].Id) && !atlases[i].Matcher.HasFailed) continue;
                table.Remove(atlases[i].Shape);
                atlases.RemoveAt(i);
            }
        }

        private static bool CanPrint(Texture2DArray texture) =>
            texture.name.StartsWith(Prefix, StringComparison.Ordinal) && texture.width == texture.height && texture.width >= SmallestSide
                && texture.mipmapCount > 1 && texture.depth * SlicePrint.Side <= TallestTarget;

        private void BlockShared(Texture2DArray[] loaded)
        {
            foreach (AtlasShape shape in shared) table.Remove(shape);
            shared.Clear();
            foreach (PrintedAtlas atlas in atlases)
                if (Array.Exists(loaded, texture => texture.name != atlas.Name && PrintedAtlas.ShapeOf(texture).Equals(atlas.Shape))) shared.Add(atlas.Shape);
            foreach (AtlasShape shape in shared) table.Block(shape);
            foreach (PrintedAtlas atlas in atlases)
                if (atlas.Matcher.IsFinished && !shared.Contains(atlas.Shape)) table.Set(atlas.Shape, atlas.Matcher.Slices);
            Upload();
        }

        private PrintedAtlas Print(Texture2DArray texture)
        {
            var atlas = new PrintedAtlas(texture);
            RenderTexture target = RenderTexture.GetTemporary(new RenderTextureDescriptor(SlicePrint.Side, texture.depth * SlicePrint.Side, GraphicsFormat.R8G8B8A8_SRGB, 0));
            using var commands = new CommandBuffer { name = "ZFX Print" };
            material.SetTexture(Source, texture);
            material.SetInteger(Level, Mathf.RoundToInt(Mathf.Log((float)texture.width / SlicePrint.Side, 2f)));
            commands.SetRenderTarget(target);
            commands.DrawProcedural(Matrix4x4.identity, material, 0, MeshTopology.Triangles, 3);
            Graphics.ExecuteCommandBuffer(commands);
            AsyncGPUReadback.Request(target, 0, GraphicsFormat.R8G8B8A8_SRGB, atlas.Receive);
            RenderTexture.ReleaseTemporary(target);
            material.SetTexture(Source, null);
            return atlas;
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
