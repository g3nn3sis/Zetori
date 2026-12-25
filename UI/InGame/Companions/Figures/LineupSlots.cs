// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.InGame.Companions.Figures
{
    internal readonly struct LineupSlots
    {
        private const float Spacing = 0.031f;
        private const float RowRise = 0.03f;
        private const float RowDepth = 0.034f;

        internal static readonly LineupSlots Left = new LineupSlots(-0.051f, 3);
        internal static readonly LineupSlots Right = new LineupSlots(0.051f, 3);
        internal static readonly LineupSlots Whole = new LineupSlots(0f, 5);

        private readonly float centre;
        private readonly int perRow;

        private LineupSlots(float centre, int perRow)
        {
            this.centre = centre;
            this.perRow = perRow;
        }

        internal (float Across, float Up, float Back) Of(int index, int count)
        {
            int row = index / perRow;
            int inRow = Math.Min(perRow, count - row * perRow);
            float across = centre + (index % perRow - (inRow - 1) * 0.5f) * Spacing;
            return (across, row * RowRise, row * RowDepth);
        }
    }
}
