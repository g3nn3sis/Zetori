// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Effects.Engine.Glows
{
    internal static class GlowFade
    {
        internal static float At(float age, float life)
        {
            if (life <= 0f || age < 0f || age >= life) return 0f;
            float left = 1f - age / life;
            return left * left;
        }
    }
}
