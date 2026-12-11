// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;

namespace Zetori.AutoRef.Rules.Zones
{
    internal readonly struct SquareZone
    {
        private readonly float centreX;
        private readonly float centreZ;
        private readonly float halfX;
        private readonly float halfZ;
        private readonly float bottom;
        private readonly float top;

        private SquareZone(float centreX, float centreZ, float halfX, float halfZ, float bottom, float top)
        {
            this.centreX = centreX;
            this.centreZ = centreZ;
            this.halfX = halfX;
            this.halfZ = halfZ;
            this.bottom = bottom;
            this.top = top;
        }

        public float Bottom => bottom;

        public float Top => top;

        public (float X, float Z)[] Corners => new[]
        {
            (centreX + halfX, centreZ + halfZ),
            (centreX - halfZ, centreZ + halfX),
            (centreX - halfX, centreZ - halfZ),
            (centreX + halfZ, centreZ - halfX)
        };

        public static SquareZone FromDiagonal((float X, float Y, float Z) first, (float X, float Y, float Z) opposite) => new SquareZone(
            (first.X + opposite.X) / 2f,
            (first.Z + opposite.Z) / 2f,
            (opposite.X - first.X) / 2f,
            (opposite.Z - first.Z) / 2f,
            Math.Min(first.Y, opposite.Y),
            Math.Max(first.Y, opposite.Y));

        public SquareZone Expanded(float margin)
        {
            var scale = 1f + margin * (float)Math.Sqrt(2f / (halfX * halfX + halfZ * halfZ));
            return new SquareZone(centreX, centreZ, halfX * scale, halfZ * scale, bottom, top);
        }

        public bool Contains(float x, float y, float z)
        {
            var dx = x - centreX;
            var dz = z - centreZ;
            var along = Math.Abs(dx * halfX + dz * halfZ);
            var across = Math.Abs(dz * halfX - dx * halfZ);
            return along + across <= halfX * halfX + halfZ * halfZ && y >= bottom && y <= top;
        }
    }
}
