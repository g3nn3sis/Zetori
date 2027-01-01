// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Shaders.Rendering
{
    internal static class OwnLightStrength
    {
        private const float DaySun = 3.5f;
        private const float NightMoon = 0.6f;
        private const float DaySky = 0.37f;
        private const float NightSky = 1.1f;
        private const float LowSunGain = 1.5f;
        private const float LowSkyGain = 2.1f;
        private const float HighSun = 0.55f;
        private const float SkyPerBoost = 0.6f;

        internal static float SunHeight(in ZfxEnvironment environment) => Mathf.InverseLerp(0f, HighSun, environment.SunDirection.y);

        internal static float Sun(in ZfxEnvironment environment) =>
            Mathf.Lerp(DaySun * Mathf.Lerp(LowSunGain, 1f, SunHeight(environment)), NightMoon, environment.Night) * environment.SunVisibility * (1f + environment.SunBoost);

        internal static float Sky(in ZfxEnvironment environment) =>
            Mathf.Lerp(DaySky * Mathf.Lerp(LowSkyGain, 1f, SunHeight(environment)), NightSky, environment.Night) * (1f + environment.SkyBoost * SkyPerBoost);
    }
}
