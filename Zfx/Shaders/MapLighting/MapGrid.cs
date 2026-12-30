// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Shaders.MapLighting
{
    internal sealed class MapGrid
    {
        internal const float BlockSize = 0.5f;
        internal const int BlocksWide = 160;
        internal const int BlocksHigh = 80;
        internal const int BlocksPerProbe = 4;
        internal const int ProbesWide = BlocksWide / BlocksPerProbe;
        internal const int ProbesHigh = BlocksHigh / BlocksPerProbe;
        internal const float ProbeSize = BlockSize * BlocksPerProbe;
        private const float Slack = 12f;

        private bool placed;
        private float lastX;
        private float lastY;
        private float lastZ;

        internal GridStep Origin { get; private set; }

        internal GridStep Shift { get; private set; }

        internal bool Jumped { get; private set; }

        internal void Forget() => placed = false;

        internal bool Follow(float x, float y, float z)
        {
            if (placed && Math.Abs(x - lastX) < Slack && Math.Abs(y - lastY) < Slack && Math.Abs(z - lastZ) < Slack) return false;
            var origin = new GridStep(Cell(x) - ProbesWide / 2, Cell(y) - ProbesHigh / 2, Cell(z) - ProbesWide / 2);
            Shift = placed ? new GridStep(origin.X - Origin.X, origin.Y - Origin.Y, origin.Z - Origin.Z) : default;
            Jumped = !placed || Math.Abs(Shift.X) >= ProbesWide || Math.Abs(Shift.Y) >= ProbesHigh || Math.Abs(Shift.Z) >= ProbesWide;
            Origin = origin;
            placed = true;
            lastX = x;
            lastY = y;
            lastZ = z;
            return true;
        }

        private static int Cell(float position) => (int)Math.Floor(position / ProbeSize);
    }
}
