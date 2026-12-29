// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Effects.Engine
{
    internal static class EffectGrowth
    {
        private const float Close = 3f;
        private const float Far = 22f;
        internal const float Most = 2.2f;

        internal static float At(float distance) => 1f + (Most - 1f) * Math.Min(1f, Math.Max(0f, (distance - Close) / (Far - Close)));
    }
}
