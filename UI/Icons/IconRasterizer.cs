// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Icons
{
    internal static class IconRasterizer
    {
        internal static float[] Coverage(IconGraphic icon, int size)
        {
            if (size < 1 || size > 2048) throw new ArgumentOutOfRangeException(nameof(size));
            var pixels = new float[size * size];
            const int samples = 4;
            var intervals = new List<(double left, double right)>();
            double row = 0;
            void Add(Edge a, Edge b) => intervals.Add((a.At(row), b.At(row)));
            for (int i = 0; i < size * samples; i++)
            {
                row = (i + 0.5) / (size * samples);
                intervals.Clear();
                foreach (var shape in icon.Layers) shape.Scan(row, Add);
                intervals.Sort();
                double covered = 0;
                foreach (var pair in intervals)
                {
                    double left = Math.Max(covered, pair.left * size);
                    double right = Math.Min(size, pair.right * size);
                    if (right <= left) continue;
                    for (int x = (int)left; x < right; x++)
                        pixels[i / samples * size + x] += (float)(Math.Min(right, x + 1) - Math.Max(left, x)) / samples;
                    covered = right;
                }
            }
            return pixels;
        }
    }
}
