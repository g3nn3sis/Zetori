// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Effects.Engine.Fire
{
    internal static class FireSize
    {
        private const float FullerThanTheGames = 1.3f;
        private const float SameFireShare = 0.8f;

        internal static float Height(float bottomToMiddle, float middleToTop, float tongue) => (bottomToMiddle + middleToTop + tongue) * FullerThanTheGames;

        internal static bool IsSameFire(float distance, float height) => distance < height * SameFireShare;
    }
}
