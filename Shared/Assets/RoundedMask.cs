// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Shared.Assets
{
    internal readonly struct RoundedMask
    {
        private readonly float inset;

        internal RoundedMask(int x, int y, int width, int height, int radius)
        {
            float horizontal = Math.Min(x, width - x - 1) + 0.5f;
            float vertical = Math.Min(y, height - y - 1) + 0.5f;
            if (horizontal >= radius || vertical >= radius)
            {
                inset = Math.Min(horizontal, vertical);
                return;
            }
            float dx = radius - horizontal;
            float dy = radius - vertical;
            inset = radius - (float)Math.Sqrt(dx * dx + dy * dy);
        }

        internal float Coverage => Clamp(inset + 0.5f);

        internal float Outline(int thickness) => Coverage - Clamp(inset - thickness + 0.5f);

        internal float Shadow(int blur)
        {
            if (blur <= 0) return Coverage;
            float t = Clamp((inset + blur) / (2f * blur));
            return t * t * (3f - 2f * t);
        }

        private static float Clamp(float value) => Math.Min(1f, Math.Max(0f, value));
    }
}
