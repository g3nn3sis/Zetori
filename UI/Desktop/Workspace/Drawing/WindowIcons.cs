// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Icons;

namespace Zetori.UI.Desktop.Workspace.Drawing
{
    internal static class WindowIcons
    {
        private static readonly List<IconGraphic> graphics = new();
        private static readonly List<(byte, byte, byte, byte)[]> masks = new();
        private static int maskSize;

        internal static int Count => graphics.Count;

        internal static int Register(IconGraphic graphic)
        {
            int index = graphics.IndexOf(graphic);
            if (index >= 0) return index;
            graphics.Add(graphic);
            return graphics.Count - 1;
        }

        internal static IReadOnlyList<(byte, byte, byte, byte)[]> Masks(int pixels)
        {
            if (maskSize != pixels) masks.Clear();
            maskSize = pixels;
            while (masks.Count < graphics.Count) masks.Add(Mask(graphics[masks.Count], pixels));
            return masks;
        }

        private static (byte, byte, byte, byte)[] Mask(IconGraphic graphic, int size)
        {
            float[] coverage = graphic.Coverage(size);
            var pixels = new (byte, byte, byte, byte)[coverage.Length];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[(size - 1 - y) * size + x] = (255, 255, 255, (byte)Math.Round(255 * Math.Max(0, Math.Min(1, coverage[y * size + x]))));
            return pixels;
        }
    }
}
