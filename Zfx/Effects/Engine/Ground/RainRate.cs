// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Effects.Engine.Ground
{
    internal static class RainRate
    {
        private const float Heavy = 150f;
        private const float Most = 260f;

        internal static float PerSecond(float rain, float amount, float detail) => Math.Min(Most, Heavy * Math.Max(0f, rain) * Math.Max(0f, amount) * Math.Max(0f, detail));
    }
}
