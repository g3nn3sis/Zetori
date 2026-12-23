// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Shaders.Cover
{
    internal readonly struct CoverSpan
    {
        internal static readonly CoverSpan Near = new CoverSpan(40f, 160f);
        internal static readonly CoverSpan FarSun = new CoverSpan(170f, 560f);
        internal static readonly CoverSpan FarSky = new CoverSpan(170f, 160f);

        internal readonly float HalfSize;
        internal readonly float DepthRange;

        private CoverSpan(float halfSize, float depthRange)
        {
            HalfSize = halfSize;
            DepthRange = depthRange;
        }
    }
}
