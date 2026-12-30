// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.GameCamera.Cinema
{
    internal static class PictureRating
    {
        private const float LeastContrast = 0.012f;

        internal static bool IsFlat(IReadOnlyList<float> light)
        {
            if (light.Count == 0) return false;
            float sum = 0f, squares = 0f;
            for (int i = 0; i < light.Count; i++)
            {
                sum += light[i];
                squares += light[i] * light[i];
            }
            float mean = sum / light.Count;
            return squares / light.Count - mean * mean < LeastContrast * LeastContrast;
        }
    }
}
