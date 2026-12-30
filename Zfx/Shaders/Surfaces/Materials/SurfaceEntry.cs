// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Shaders.Surfaces.Materials
{
    internal sealed class SurfaceEntry
    {
        internal const int MaskSide = 64;

        internal SurfaceEntry(string name, SurfaceKind kind, float repeat, SlicePrint print, byte[]? mask)
        {
            Name = name;
            Kind = kind;
            Repeat = repeat;
            Print = print;
            Mask = mask;
        }

        internal string Name { get; }

        internal SurfaceKind Kind { get; }

        internal float Repeat { get; }

        internal SlicePrint Print { get; }

        internal byte[]? Mask { get; }
    }
}
