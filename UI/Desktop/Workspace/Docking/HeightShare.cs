// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace.Docking
{
    internal static class HeightShare
    {
        internal const float LeastContent = 64;
        private const float Settled = 0.01f;

        internal static float Cap(IReadOnlyList<float> wanted, float gap, float room)
        {
            float total = gap * (wanted.Count - 1);
            for (int i = 0; i < wanted.Count; i++) total += wanted[i];
            if (total <= room) return float.PositiveInfinity;
            room -= gap * (wanted.Count - 1);
            float cap = 0;
            for (int pass = 0; pass < wanted.Count; pass++)
            {
                float next = ShareAbove(wanted, cap, room);
                if (next <= cap + Settled) break;
                cap = next;
            }
            return (float)Math.Floor(cap);
        }

        private static float ShareAbove(IReadOnlyList<float> wanted, float cap, float room)
        {
            int taller = 0;
            for (int i = 0; i < wanted.Count; i++)
            {
                if (wanted[i] <= cap) room -= wanted[i];
                else taller++;
            }
            return taller == 0 ? cap : room / taller;
        }
    }
}
