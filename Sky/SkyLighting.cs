// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Sky
{
    internal readonly struct SkyLighting
    {
        internal readonly Texture? Map;
        internal readonly float Rotation;
        internal readonly float Brightness;
        internal readonly Vector3 SunDirection;
        internal readonly Vector3 LightDirection;
        internal readonly Color SunColor;
        internal readonly float SunLight;
        internal readonly Color Haze;
        internal readonly bool Endless;
        internal readonly float Night;

        internal SkyLighting(Texture? map, float rotation, float brightness, Vector3 sunDirection, Vector3 lightDirection, Color sunColor, float sunLight, Color haze, bool endless, float night = 0f)
        {
            Map = map;
            Rotation = rotation;
            Brightness = brightness;
            SunDirection = sunDirection;
            LightDirection = lightDirection;
            SunColor = sunColor;
            SunLight = sunLight;
            Haze = haze;
            Endless = endless;
            Night = night;
        }
    }
}
