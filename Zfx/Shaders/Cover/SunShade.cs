// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Shaders.Cover
{
    internal readonly struct SunShade
    {
        internal readonly Texture? Map;
        internal readonly Matrix4x4 WorldToMap;

        internal SunShade(Texture? map, Matrix4x4 worldToMap)
        {
            Map = map;
            WorldToMap = worldToMap;
        }
    }
}
