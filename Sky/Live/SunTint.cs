// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Sky.Live
{
    internal static class SunTint
    {
        private const float ThickestAir = 11f;
        private const double Degrees = 180.0 / Math.PI;

        internal static (float R, float G, float B) At(float sineHeight)
        {
            float air = AirMass(sineHeight);
            float red = Through(0.064f, air);
            return (1f, Through(0.147f, air) / red, Through(0.276f, air) / red);
        }

        private static float Through(float depth, float air) => (float)Math.Exp(-depth * air);

        private static float AirMass(float sineHeight)
        {
            double sine = Math.Max(0.0, Math.Min(1.0, sineHeight));
            double height = Math.Asin(sine) * Degrees;
            return (float)Math.Min(ThickestAir, 1.0 / (sine + 0.50572 * Math.Pow(height + 6.07995, -1.6364)));
        }
    }
}
