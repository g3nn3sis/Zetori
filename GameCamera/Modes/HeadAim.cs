// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.GameCamera.Modes
{
    internal static class HeadAim
    {
        private const double DegreesPerRadian = 180.0 / Math.PI;

        internal static float Pitch(float forwardY) =>
            (float)(-Math.Asin(Math.Max(-1f, Math.Min(1f, forwardY))) * DegreesPerRadian);

        internal static float Yaw(float forwardX, float forwardY, float forwardZ, float upX, float upZ) =>
            (float)(Math.Atan2(forwardX - upX * forwardY, forwardZ - upZ * forwardY) * DegreesPerRadian);
    }
}
