// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Shaders.Surfaces.Materials
{
    internal sealed class KindTable
    {
        internal const int Rows = 8;
        internal const int Columns = 1024;
        internal const int Masks = 8;
        private const int MaskBytes = SurfaceEntry.MaskSide * SurfaceEntry.MaskSide;
        private const float RepeatScale = 16f;

        private readonly List<AtlasShape> shapes = new List<AtlasShape>();
        private readonly Dictionary<AtlasShape, SurfaceEntry?[]> known = new Dictionary<AtlasShape, SurfaceEntry?[]>();
        private readonly HashSet<AtlasShape> blocked = new HashSet<AtlasShape>();
        private int masks;

        internal byte[] Pixels { get; } = new byte[Rows * Columns * 4];

        internal byte[] MaskPixels { get; } = new byte[Masks * MaskBytes];

        internal IReadOnlyList<AtlasShape> Shapes => shapes;

        internal void Set(AtlasShape shape, SurfaceEntry?[] slices)
        {
            if (blocked.Contains(shape) || Array.TrueForAll(slices, slice => slice == null)) return;
            if (!known.ContainsKey(shape))
            {
                if (shapes.Count == Rows) return;
                shapes.Add(shape);
            }
            known[shape] = slices;
            Rebuild();
        }

        internal void Block(AtlasShape shape)
        {
            blocked.Add(shape);
            Forget(shape);
        }

        internal void Remove(AtlasShape shape)
        {
            blocked.Remove(shape);
            Forget(shape);
        }

        private void Forget(AtlasShape shape)
        {
            if (!known.Remove(shape)) return;
            shapes.Remove(shape);
            Rebuild();
        }

        private void Rebuild()
        {
            Array.Clear(Pixels, 0, Pixels.Length);
            Array.Clear(MaskPixels, 0, MaskPixels.Length);
            masks = 0;
            for (int row = 0; row < shapes.Count; row++)
            {
                SurfaceEntry?[] slices = known[shapes[row]];
                for (int slice = 0; slice < Math.Min(slices.Length, Columns); slice++)
                    if (slices[slice] is { } entry) Write((row * Columns + slice) * 4, entry);
            }
        }

        private void Write(int at, SurfaceEntry entry)
        {
            if (entry.Mask != null && masks == Masks) return;
            Pixels[at] = (byte)entry.Kind;
            Pixels[at + 1] = (byte)Math.Min(byte.MaxValue, Math.Max(1, (int)Math.Round(Math.Abs(entry.Repeat) * RepeatScale)));
            Pixels[at + 3] = entry.Repeat < 0f ? byte.MaxValue : (byte)0;
            if (entry.Mask == null) return;
            entry.Mask.CopyTo(MaskPixels, masks * MaskBytes);
            masks++;
            Pixels[at + 2] = (byte)masks;
        }
    }
}
