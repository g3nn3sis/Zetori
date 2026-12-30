// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Shaders.MapLighting
{
    internal readonly struct GridStep : IEquatable<GridStep>
    {
        internal GridStep(int x, int y, int z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        internal int X { get; }

        internal int Y { get; }

        internal int Z { get; }

        public bool Equals(GridStep other) => X == other.X && Y == other.Y && Z == other.Z;

        public override bool Equals(object? obj) => obj is GridStep other && Equals(other);

        public override int GetHashCode() => (((X * 397) ^ Y) * 397) ^ Z;

        public override string ToString() => $"{X}, {Y}, {Z}";
    }
}
