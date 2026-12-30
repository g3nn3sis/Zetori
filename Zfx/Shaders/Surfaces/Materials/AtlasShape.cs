// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Shaders.Surfaces.Materials
{
    internal readonly struct AtlasShape : IEquatable<AtlasShape>
    {
        internal AtlasShape(int width, int slices)
        {
            Width = width;
            Slices = slices;
        }

        internal int Width { get; }

        internal int Slices { get; }

        public bool Equals(AtlasShape other) => Width == other.Width && Slices == other.Slices;

        public override bool Equals(object? obj) => obj is AtlasShape other && Equals(other);

        public override int GetHashCode() => (Width * 397) ^ Slices;
    }
}
