// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.AutoRef.Rules
{
    internal readonly struct ZoneShape
    {
        private const float HeightBelow = 1f;
        private const float HeightAbove = 2.5f;

        public ZoneShape(float x, float y, float z, float radius)
        {
            X = x;
            Y = y;
            Z = z;
            Radius = radius;
        }

        public float X { get; }

        public float Y { get; }

        public float Z { get; }

        public float Radius { get; }

        public ZoneShape WithRadius(float radius) => new ZoneShape(X, Y, Z, radius);

        public bool Contains(float px, float py, float pz)
        {
            var dx = px - X;
            var dz = pz - Z;
            var dy = py - Y;
            return dx * dx + dz * dz <= Radius * Radius && dy >= -HeightBelow && dy <= HeightAbove;
        }
    }
}
