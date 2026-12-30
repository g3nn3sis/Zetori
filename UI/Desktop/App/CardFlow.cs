// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.App
{
    internal sealed class CardFlow
    {
        private float[] bottoms = Array.Empty<float>();

        internal int[] Columns { get; private set; } = Array.Empty<int>();

        internal float[] Tops { get; private set; } = Array.Empty<float>();

        internal static int Fitting(float width, float narrowest, float gap, int chosen, int cards)
        {
            int room = chosen > 0 ? chosen : Math.Max(1, (int)((width + gap) / (narrowest + gap)));
            return Math.Max(1, Math.Min(room, cards));
        }

        internal void Assign(IReadOnlyList<float> heights, int columns, float gap)
        {
            Columns = new int[heights.Count];
            Tops = new float[heights.Count];
            bottoms = new float[Math.Max(1, columns)];
            for (int i = 0; i < heights.Count; i++)
            {
                int shortest = 0;
                for (int column = 1; column < bottoms.Length; column++)
                    if (bottoms[column] < bottoms[shortest]) shortest = column;
                Columns[i] = shortest;
                bottoms[shortest] += heights[i] + gap;
            }
        }

        internal float Stack(IReadOnlyList<float> heights, float gap)
        {
            Array.Clear(bottoms, 0, bottoms.Length);
            float extent = 0;
            for (int i = 0; i < Columns.Length; i++)
            {
                int column = Columns[i];
                Tops[i] = bottoms[column];
                extent = Math.Max(extent, bottoms[column] + heights[i]);
                bottoms[column] += heights[i] + gap;
            }
            return extent;
        }
    }
}
