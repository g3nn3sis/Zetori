// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace.Drawing
{
    internal static class ShelfPacker
    {
        internal static (int X, int Y)[] Pack(IReadOnlyList<(int Width, int Height)> sizes, int gap, out int width, out int height)
        {
            int widest = 1;
            long area = 0;
            for (int i = 0; i < sizes.Count; i++)
            {
                widest = Math.Max(widest, sizes[i].Width + gap * 2);
                area += (long)(sizes[i].Width + gap * 2) * (sizes[i].Height + gap * 2);
            }
            width = 1;
            while (width < widest || (long)width * width < area) width *= 2;
            var order = new int[sizes.Count];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            Array.Sort(order, (a, b) => sizes[a].Height != sizes[b].Height ? sizes[b].Height.CompareTo(sizes[a].Height) : a.CompareTo(b));
            var places = new (int X, int Y)[sizes.Count];
            int x = 0, y = 0, shelf = 0;
            foreach (int index in order)
            {
                int across = sizes[index].Width + gap * 2, down = sizes[index].Height + gap * 2;
                if (x + across > width)
                {
                    y += shelf;
                    x = shelf = 0;
                }
                places[index] = (x + gap, y + gap);
                x += across;
                shelf = Math.Max(shelf, down);
            }
            height = 1;
            while (height < y + shelf) height *= 2;
            return places;
        }
    }
}
