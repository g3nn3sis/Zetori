// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Sky.Live
{
    internal struct LiveSkyState
    {
        internal Vector3 Sun;
        internal Vector3 Moon;
        internal float Night;
        internal float MoonLight;
        internal Vector4 CloudLight;
        internal Vector4 CloudColor;
        internal Vector4 Weather;
        internal Vector3 LightDirection;
        internal Color LightColor;
        internal float LightStrength;
        internal Color Haze;
    }
}
