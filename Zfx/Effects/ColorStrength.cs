// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Effects
{
    internal static class ColorStrength
    {
        private const float LuminanceShare = 0.35f;

        internal static float Of(float red, float green, float blue)
        {
            float peak = Math.Max(red, Math.Max(green, blue));
            float luminance = 0.2126f * red + 0.7152f * green + 0.0722f * blue;
            return peak + (luminance - peak) * LuminanceShare;
        }
    }
}
