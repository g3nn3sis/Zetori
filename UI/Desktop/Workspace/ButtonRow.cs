// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed class ButtonRow
    {
        private readonly List<float> wanted = new(), widths = new();
        private bool mixed;
        private float taken;

        internal void Begin()
        {
            wanted.Clear();
            mixed = false;
            taken = 0;
        }

        internal float? Next(float natural)
        {
            wanted.Add(natural);
            return wanted.Count <= widths.Count ? widths[wanted.Count - 1] : null;
        }

        internal void Mix() => mixed = true;

        internal void Take(float width) => taken += width;

        internal void End(float available)
        {
            widths.Clear();
            if (mixed) return;
            available -= taken;
            float total = 0, widest = 0;
            foreach (float width in wanted)
            {
                total += width;
                widest = Math.Max(widest, width);
            }
            if (widest * wanted.Count <= available) return;
            float scale = Math.Min(1, available / total);
            float spare = Math.Max(0, available - total) / wanted.Count;
            foreach (float width in wanted) widths.Add(width * scale + spare);
        }
    }
}
