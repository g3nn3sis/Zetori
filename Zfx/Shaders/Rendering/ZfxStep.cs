// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Shaders.Rendering
{
    internal enum ZfxStep
    {
        Geometry,
        Trace,
        Temporal,
        Denoise,
        Reflection,
        ReflectionResolve,
        Light,
        Shrink,
        BloomFilter,
        BloomDown,
        BloomUp,
        Rays,
        Focus,
        Motion,
        Finish,
        Smooth,
        Copy,
        Shafts,
        ShaftsResolve,
        Meter,
        Steady,
        Baked,
        Shade,
        Fuse,
        AirLight,
        ClarityRead,
        ClarityFit
    }
}
