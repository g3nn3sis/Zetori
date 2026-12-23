// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Shaders.Rendering
{
    internal static class ZfxJitter
    {
        private const int Cycle = 8;

        internal static Matrix4x4 Shift(Matrix4x4 projection, int frame, int width, int height)
        {
            int index = frame % Cycle + 1;
            projection.m02 += (Halton(index, 2) - 0.5f) * 2f / Mathf.Max(1, width);
            projection.m12 += (Halton(index, 3) - 0.5f) * 2f / Mathf.Max(1, height);
            return projection;
        }

        private static float Halton(int index, int radix)
        {
            float result = 0f;
            float share = 1f / radix;
            while (index > 0)
            {
                result += index % radix * share;
                index /= radix;
                share /= radix;
            }
            return result;
        }
    }
}
